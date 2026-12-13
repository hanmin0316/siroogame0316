using System.Collections;
using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 소환 창.
    ///   위쪽 탭 1줄: 장비 소환 / 스킬 소환
    ///   위쪽 탭 2줄: 소환 / 도감 / 확률표
    ///   소환: 배너, 소환 레벨(1~10)과 게이지, 지금 레벨의 등급 확률, 1회·10회 소환 → 결과 화면(카드가 하나씩 튀어나와요)
    ///   도감: 가진 아이템은 별(★)과 보유 효과
    ///   확률표: 레벨 1~10 등급 확률 표 (GachaTable 숫자 그대로) + 천장 규칙
    /// </summary>
    public class GachaPopup : MonoBehaviour
    {
        enum Page { Summon, Collection, Odds }

        GameManager game;
        GachaManager gacha;
        RectTransform dim, box, content;
        Text titleText, infoText, levelText, pityText;
        RectTransform gaugeFill;
        readonly List<Text> rateTexts = new List<Text>();
        Text singleLabel, tenLabel;
        Image singleImage, tenImage;
        Page page = Page.Summon;
        int bannerIndex;
        int heroIndex; // 도감에서 보고 있는 직업
        readonly List<(int banner, Image image)> bannerTabs = new List<(int, Image)>();
        readonly List<(Page page, Image image)> pageTabs = new List<(Page, Image)>();
        RectTransform resultLayer;

        static readonly Color BoxColor = Theme.Purple;
        static readonly Color Ready = Theme.Orange;
        static readonly Color Locked = Theme.Locked;

        GachaTable Table
        {
            get
            {
                var banners = gacha.Banners;
                return banners[Mathf.Clamp(bannerIndex, 0, banners.Count - 1)];
            }
        }

        public static GachaPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("GachaPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<GachaPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dimRect)
        {
            game = owner;
            gacha = game.Gacha;
            dim = dimRect;

            box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -720), new Vector2(480, 720));
            UIFactory.RoundPanel(box, BoxColor);
            UIFactory.ComicDecor(box);

            titleText = UIFactory.TitleLabel(Area(box, 0.935f, 1f), "소환", 64, TextAnchor.MiddleCenter, Color.white);
            infoText = UIFactory.Label(Area(box, 0.89f, 0.935f), "", 30, TextAnchor.MiddleCenter, Color.white);
            infoText.supportRichText = true;

            var bannerRow = Area(box, 0.83f, 0.89f);
            var banners = gacha.Banners;
            for (int i = 0; i < banners.Count; i++)
            {
                int index = i;
                var rt = UIFactory.Rect("Banner" + i, bannerRow, new Vector2(i / (float)banners.Count, 0), new Vector2((i + 1) / (float)banners.Count, 1),
                    new Vector2(6, 0), new Vector2(-6, 0));
                var button = UIFactory.CreateButton(rt, banners[i].bannerName, 38, Theme.Mint, () => { bannerIndex = index; ShowPage(page); }, out _);
                bannerTabs.Add((index, button.GetComponent<Image>()));
            }

            var pageRow = Area(box, 0.775f, 0.827f);
            AddPageTab(pageRow, 0, "소환", Page.Summon);
            AddPageTab(pageRow, 1, "도감", Page.Collection);
            AddPageTab(pageRow, 2, "확률표", Page.Odds);

            content = Area(box, 0.125f, 0.768f);

            var close = UIFactory.Rect("Close", box, new Vector2(0.3f, 0.025f), new Vector2(0.7f, 0.11f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(close, "닫기", 46, Locked, Close, out _);

            gacha.Changed += OnGachaChanged;
            game.Changed += RefreshTexts;
            ShowPage(Page.Summon);
        }

        void OnDestroy()
        {
            if (gacha != null) gacha.Changed -= OnGachaChanged;
            if (game != null) game.Changed -= RefreshTexts;
        }

        static RectTransform Area(RectTransform parent, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", parent, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void AddPageTab(RectTransform parent, int index, string label, Page target)
        {
            var rt = UIFactory.Rect("Page" + index, parent, new Vector2(index / 3f, 0), new Vector2((index + 1) / 3f, 1), new Vector2(10, 0), new Vector2(-10, 0));
            var button = UIFactory.CreateButton(rt, label, 30, Theme.Blue, () => ShowPage(target), out _);
            pageTabs.Add((target, button.GetComponent<Image>()));
        }

        void Close() => Destroy(gameObject);

        void OnGachaChanged()
        {
            // 레벨·별이 바뀌면 도감과 확률표(지금 레벨 표시)를 다시 그려요
            if (page != Page.Summon) ShowPage(page);
            RefreshTexts();
        }

        // ---------- 페이지 ----------

        void ShowPage(Page target)
        {
            page = target;
            foreach (Transform child in content) Destroy(child.gameObject);
            levelText = pityText = null;
            gaugeFill = null;
            rateTexts.Clear();
            singleLabel = tenLabel = null;

            switch (target)
            {
                case Page.Summon: BuildSummonPage(); break;
                case Page.Collection: BuildCollectionPage(); break;
                case Page.Odds: BuildOddsPage(); break;
            }
            foreach (var tab in bannerTabs) tab.image.color = tab.banner == bannerIndex ? Theme.Yellow : Theme.Mint;
            foreach (var tab in pageTabs) tab.image.color = tab.page == page ? Theme.Yellow : Theme.Blue;
            RefreshTexts();
        }

        void BuildSummonPage()
        {
            var t = Table;

            // 배너: 노란 코믹 카드 + 신화 아이템 진열
            var banner = UIFactory.Rect("Banner", content, new Vector2(0, 0.6f), Vector2.one, Vector2.zero, new Vector2(0, -4));
            UIFactory.RoundPanel(banner, Theme.StarYellow);
            banner.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            UIFactory.ComicDecor(banner);
            UIFactory.TitleLabel(UIFactory.Rect("Text", banner, new Vector2(0, 0.62f), Vector2.one, new Vector2(30, 0), new Vector2(-30, -12)),
                t.bannerText, 32, TextAnchor.MiddleCenter, Theme.Outline);

            // 직업마다 신화 하나씩 진열
            var myth = new List<GachaItem>();
            foreach (var hid in HeroIds)
            {
                var list = t.ItemsOf(hid, GachaGrade.Myth);
                if (list.Count > 0) myth.Add(list[0]);
            }
            int shown = Mathf.Min(4, myth.Count);
            if (shown > 0)
            {
                // 카드 폭을 일정하게 두고 가운데 정렬
                float w = 0.22f, total = w * shown + 0.03f * (shown - 1), x0 = 0.5f - total / 2f;
                var shelf = UIFactory.Rect("Shelf", banner, Vector2.zero, new Vector2(1, 0.62f), new Vector2(24, 16), new Vector2(-24, 0));
                for (int i = 0; i < shown; i++)
                {
                    float x = x0 + i * (w + 0.03f);
                    var cell = UIFactory.Rect("Myth" + i, shelf, new Vector2(x, 0), new Vector2(x + w, 1), Vector2.zero, Vector2.zero);
                    BuildCard(cell, t, myth[i], true, myth[i].displayName, 22);
                }
            }

            // 소환 레벨 + 게이지 + 신화 천장
            var levelBox = UIFactory.Rect("Level", content, new Vector2(0, 0.4f), new Vector2(1, 0.58f), Vector2.zero, Vector2.zero);
            levelText = UIFactory.TitleLabel(UIFactory.Rect("Text", levelBox, new Vector2(0, 0.55f), Vector2.one, Vector2.zero, Vector2.zero),
                "", 40, TextAnchor.MiddleLeft, Color.white);
            levelText.supportRichText = true;
            var gauge = UIFactory.Rect("Gauge", levelBox, new Vector2(0, 0.32f), new Vector2(1, 0.55f), new Vector2(0, 2), new Vector2(0, -2));
            UIFactory.Panel(gauge, Theme.Outline);
            var gaugeBack = UIFactory.Rect("Back", gauge, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            UIFactory.Panel(gaugeBack, Theme.CreamDeep);
            gaugeFill = UIFactory.Rect("Fill", gaugeBack, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            UIFactory.Panel(gaugeFill, Theme.StarYellow);
            pityText = UIFactory.Label(UIFactory.Rect("Pity", levelBox, Vector2.zero, new Vector2(1, 0.32f), Vector2.zero, Vector2.zero),
                "", 28, TextAnchor.MiddleLeft, Color.white);
            pityText.supportRichText = true;

            // 지금 레벨의 등급 확률 5칸
            var rates = UIFactory.Rect("Rates", content, new Vector2(0, 0.25f), new Vector2(1, 0.39f), Vector2.zero, Vector2.zero);
            for (int g = 0; g < GachaRules.GradeCount; g++)
            {
                var cell = UIFactory.Rect("Grade" + g, rates, new Vector2(g / 5f, 0), new Vector2((g + 1) / 5f, 1), new Vector2(4, 0), new Vector2(-4, 0));
                UIFactory.RoundPanel(cell, t.Info((GachaGrade)g).color).raycastTarget = false;
                var label = UIFactory.TitleLabel(UIFactory.Rect("Text", cell, Vector2.zero, Vector2.one, new Vector2(4, 10), new Vector2(-10, -4)),
                    "", 26, TextAnchor.MiddleCenter, Color.white);
                label.supportRichText = true;
                rateTexts.Add(label);
            }

            var single = UIFactory.Rect("Single", content, new Vector2(0, 0.01f), new Vector2(0.48f, 0.23f), Vector2.zero, Vector2.zero);
            singleImage = UIFactory.CreateButton(single, "", 38, Ready, () => DoSummon(1), out singleLabel).GetComponent<Image>();
            singleLabel.supportRichText = true;
            var ten = UIFactory.Rect("Ten", content, new Vector2(0.52f, 0.01f), new Vector2(1, 0.23f), Vector2.zero, Vector2.zero);
            tenImage = UIFactory.CreateButton(ten, "", 38, Theme.ComicRed, () => DoSummon(10), out tenLabel).GetComponent<Image>();
            tenLabel.supportRichText = true;
            ten.localRotation = Quaternion.Euler(0f, 0f, 2f);
        }

        // ---------- 도감 (직업별 장비 & 스킬 시트 모양) ----------

        static readonly string[] HeroIds = { "knight", "mage", "archer", "priest" };
        static readonly string[] HeroNames = { "기사", "마법사", "궁수", "성직자" };
        static readonly string[] HeroEnglish = { "KNIGHT", "MAGE", "ARCHER", "CLERIC" };
        static readonly Color[] HeroColors = { Theme.Hex(0xB8862E), Theme.Hex(0x7B4FC9), Theme.Hex(0x3E8E4E), Theme.Hex(0xB89A62) };
        static readonly Color[] HeroPanels = { Theme.Hex(0x1E2A3A), Theme.Hex(0x2A2240), Theme.Hex(0x1B3026), Theme.Hex(0x30291E) };

        void BuildCollectionPage()
        {
            var equipT = game.Config.gachaEquipment;
            var skillT = game.Config.gachaSkill;
            string hid = HeroIds[heroIndex];

            // 직업 고르기
            var heroRow = UIFactory.Rect("Heroes", content, new Vector2(0, 0.91f), Vector2.one, Vector2.zero, Vector2.zero);
            for (int i = 0; i < HeroIds.Length; i++)
            {
                int index = i;
                var rt = UIFactory.Rect("Hero" + i, heroRow, new Vector2(i / 4f, 0), new Vector2((i + 1) / 4f, 1), new Vector2(5, 0), new Vector2(-5, 0));
                UIFactory.CreateButton(rt, HeroNames[i], 30, i == heroIndex ? Theme.Yellow : HeroColors[i], () => { heroIndex = index; ShowPage(Page.Collection); }, out _);
            }

            // 시트 판: 진한 바탕 + 직업 색 테두리 리본
            var panel = UIFactory.Rect("Sheet", content, new Vector2(0, 0.09f), new Vector2(1, 0.895f), Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(panel, HeroPanels[heroIndex]);
            var ribbon = UIFactory.Rect("Ribbon", panel, new Vector2(0.18f, 0.885f), new Vector2(0.82f, 0.985f), Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(ribbon, HeroColors[heroIndex]).raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Text", ribbon, Vector2.zero, Vector2.one, new Vector2(8, 6), new Vector2(-14, 0)),
                HeroNames[heroIndex] + " (" + HeroEnglish[heroIndex] + ")", 34, TextAnchor.MiddleCenter, Color.white);

            // 열: 등급 이름 | 장비 5칸 | 스킬 3칸
            const float labelEnd = 0.2f, equipEnd = 0.665f, skillStart = 0.69f;
            var body = UIFactory.Rect("Body", panel, Vector2.zero, new Vector2(1, 0.87f), new Vector2(14, 16), new Vector2(-22, 0));
            SectionHeader(body, labelEnd, equipEnd, "장비");
            SectionHeader(body, skillStart, 1f, "스킬");
            var divider = UIFactory.Rect("Divider", body, new Vector2((equipEnd + skillStart) / 2f, 0.02f), new Vector2((equipEnd + skillStart) / 2f, 0.9f), new Vector2(-2, 0), new Vector2(2, 0));
            UIFactory.Panel(divider, new Color(1f, 1f, 1f, 0.15f)).raycastTarget = false;

            float rowH = 0.9f / 5f;
            for (int g = 0; g < GachaRules.GradeCount; g++)
            {
                var grade = (GachaGrade)g;
                float yMax = 0.9f - g * rowH, yMin = yMax - rowH;
                var equips = equipT != null ? equipT.ItemsOf(hid, grade) : new List<GachaItem>();
                var skills = skillT != null ? skillT.ItemsOf(hid, grade) : new List<GachaItem>();

                var info = (equipT ?? skillT).Info(grade);
                var set = equipT != null && equips.Count > 0 ? equipT.SetOf(equips[0]) : null;
                var label = UIFactory.Label(UIFactory.Rect("Grade" + g, body, new Vector2(0, yMin), new Vector2(labelEnd, yMax), Vector2.zero, Vector2.zero),
                    "<color=#" + ColorUtility.ToHtmlStringRGB(info.color) + ">●</color> " + info.label
                    + "\n<size=20>" + (set != null ? set.displayName + " 세트" : "장비 " + equips.Count + " · 스킬 " + skills.Count) + "</size>", 24, TextAnchor.MiddleLeft, Color.white);
                label.supportRichText = true;

                SheetRow(body, equipT, equips, 5, labelEnd, equipEnd, yMin, yMax);
                SheetRow(body, skillT, skills, 3, skillStart, 1f, yMin, yMax);
            }

            // 아래: 이 직업이 받는 보유 효과
            gacha.OwnedBonus(hid, out double atk, out double hp);
            int owned = 0, total = 0;
            foreach (var t in gacha.Banners)
                foreach (var w in t.items)
                    if (w != null && w.heroId == hid) { total++; if (gacha.Stars(w) > 0) owned++; }
            var summary = UIFactory.Label(UIFactory.Rect("Summary", content, Vector2.zero, new Vector2(1, 0.085f), Vector2.zero, Vector2.zero),
                "모은 " + owned + " / " + total + "   ·   보유 효과 <color=#ffe04a>공격력 +" + atk.ToString("0.#") + "%  체력 +" + hp.ToString("0.#")
                + "%</color>\n<size=22>장착은 장비 창에서 칸을 눌러 골라요</size>", 26, TextAnchor.MiddleCenter, Color.white);
            summary.supportRichText = true;
        }

        static void SectionHeader(RectTransform body, float xMin, float xMax, string text)
        {
            var rt = UIFactory.Rect(text, body, new Vector2(xMin, 0.91f), new Vector2(xMax, 1f), new Vector2(4, 0), new Vector2(-4, 0));
            UIFactory.Panel(rt, new Color(1f, 1f, 1f, 0.08f)).raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Text", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), text, 28, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>시트 한 줄: 아이콘 칸을 왼쪽부터 (칸 수 = columns, 모자라면 빈자리).</summary>
        void SheetRow(RectTransform body, GachaTable t, List<GachaItem> items, int columns, float xMin, float xMax, float yMin, float yMax)
        {
            float w = (xMax - xMin) / columns;
            for (int i = 0; i < items.Count && i < columns; i++)
            {
                var item = items[i];
                // 칸(자리) 안에 정사각형 아이콘. AspectRatioFitter 의 FitInParent 는 '부모' 크기에 맞추기 때문에
                // 자리용 RectTransform 을 따로 두고 그 안에 넣어야 해요 (안 그러면 아이콘이 표 전체를 덮어요)
                var place = UIFactory.Rect(item.id, body, new Vector2(xMin + i * w, yMin), new Vector2(xMin + (i + 1) * w, yMax), new Vector2(3, 3), new Vector2(-3, -3));
                var cell = UIFactory.Stretch("Icon", place);
                var fitter = cell.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1f;
                SheetCell(cell, t, item);
            }
        }

        void SheetCell(RectTransform cell, GachaTable t, GachaItem item)
        {
            int stars = gacha.Stars(item);
            bool owned = stars > 0;
            var sprite = ItemSprite(item);
            Image img;
            if (sprite != null)
            {
                img = cell.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
            }
            else img = UIFactory.Panel(cell, t.Info(item.grade).color);
            if (!owned) img.color = new Color(0.28f, 0.28f, 0.3f, 1f); // 아직 없으면 어둡게

            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(() => ShowItemInfo(t, item));

            if (owned)
            {
                var starRect = UIFactory.Rect("Stars", cell, new Vector2(0, -0.06f), new Vector2(1, 0.24f), Vector2.zero, Vector2.zero);
                UIFactory.Label(starRect, new string('★', stars), 15, TextAnchor.MiddleCenter, Theme.StarYellow);
                if (gacha.SlotOf(item) != null)
                {
                    var badge = UIFactory.Rect("E", cell, new Vector2(0.62f, 0.66f), new Vector2(1.06f, 1.06f), Vector2.zero, Vector2.zero);
                    UIFactory.Panel(badge, Theme.ComicRed).raycastTarget = false;
                    UIFactory.TitleLabel(UIFactory.Rect("T", badge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "E", 20, TextAnchor.MiddleCenter, Color.white);
                }
            }
        }

        static Sprite ItemSprite(GachaItem w)
        {
            var sprite = ArtLibrary.Icon(w.id);
            if (sprite == null && !string.IsNullOrEmpty(w.iconId)) sprite = ArtLibrary.Icon(w.iconId);
            return sprite;
        }

        void BuildOddsPage()
        {
            var t = Table;
            int levels = t.rules.MaxLevel;
            int current = gacha.Level(t);

            var panel = UIFactory.Rect("Odds", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(panel, Theme.Cream);

            // 표: 레벨 | 하급 | 중급 | 상급 | 최상급 | 신화
            var table = UIFactory.Rect("Table", panel, new Vector2(0, 0.38f), Vector2.one, new Vector2(20, 0), new Vector2(-26, -18));
            int rowsTotal = levels + 1;
            float rowH = 1f / rowsTotal;
            float[] colX = { 0f, 0.16f, 0.32f, 0.48f, 0.66f, 0.84f, 1f };
            for (int row = 0; row < rowsTotal; row++)
            {
                int level = row; // 0 = 머리줄
                var rowRect = UIFactory.Rect("Row" + row, table, new Vector2(0, 1f - rowH * (row + 1)), new Vector2(1, 1f - rowH * row), Vector2.zero, Vector2.zero);
                if (row > 0 && level == current) UIFactory.Panel(rowRect, new Color(1f, 0.88f, 0.29f, 0.65f)).raycastTarget = false; // 지금 레벨 강조
                for (int col = 0; col < 6; col++)
                {
                    string text;
                    Color color = Theme.Outline;
                    if (row == 0)
                    {
                        text = col == 0 ? "레벨" : t.Info((GachaGrade)(col - 1)).label;
                        if (col > 0) color = t.Info((GachaGrade)(col - 1)).color * 0.8f;
                    }
                    else
                    {
                        text = col == 0 ? "Lv." + level : GachaManager.Pct(t.rules.Rate(level, (GachaGrade)(col - 1)));
                    }
                    var cell = UIFactory.Rect("C" + col, rowRect, new Vector2(colX[col], 0), new Vector2(colX[col + 1], 1), Vector2.zero, Vector2.zero);
                    if (row == 0 && col > 0)
                    {
                        // 등급 이름: 등급 색 알약 위에 흰 글자 (점무늬 바탕에서도 또렷하게)
                        var pill = UIFactory.Rect("Pill", cell, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
                        UIFactory.RoundPanel(pill, t.Info((GachaGrade)(col - 1)).color).raycastTarget = false;
                        // 글자는 자식에 (한 오브젝트에는 Image 와 Text 를 같이 못 붙여요)
                        UIFactory.TitleLabel(UIFactory.Stretch("Text", pill), text, 24, TextAnchor.MiddleCenter, Color.white);
                        continue;
                    }
                    bool zero = row > 0 && col > 0 && t.rules.Rate(level, (GachaGrade)(col - 1)) <= 0f;
                    if (zero) { text = "-"; color = new Color(0.55f, 0.5f, 0.5f); } // 아직 안 나오는 등급
                    var label = row == 0 || col == 0
                        ? UIFactory.TitleLabel(cell, text, 26, TextAnchor.MiddleCenter, color)
                        : UIFactory.Label(cell, text, 26, TextAnchor.MiddleCenter, color);
                    if (!zero && col > 0) label.fontStyle = FontStyle.Bold;
                }
            }

            var rules = UIFactory.Label(UIFactory.Rect("Rules", panel, Vector2.zero, new Vector2(1, 0.37f), new Vector2(24, 14), new Vector2(-30, -6)),
                gacha.RulesText(t), 23, TextAnchor.UpperLeft, Theme.Outline);
            rules.supportRichText = true;
        }

        void ShowItemInfo(GachaTable t, GachaItem w)
        {
            int stars = gacha.Stars(w);
            int shown = Mathf.Max(1, stars);
            string owned = StatText(gacha.OwnedAttackPercent(t, w, shown), gacha.OwnedHpPercent(t, w, shown));
            string equip = StatText(gacha.EquipAttackPercent(t, w, shown), gacha.EquipHpPercent(t, w, shown));
            string type = w.equipType != GachaEquipType.Any ? " · " + GachaEquipTypes.Name(w.equipType) : "";
            string head = "[" + t.Info(w.grade).label + type + "] " + w.displayName + (stars > 0 ? "  " + StarText(t, stars) : "  (미보유)");
            string where = gacha.SlotOf(w) != null ? "  · 장착 중" : "";
            int level = gacha.ItemLevel(w);
            if (level > 0) head += "  Lv." + level;
            var set = t.SetOf(w);
            string setLine = "";
            if (set != null)
            {
                var lines = GachaManager.SetTierLines(t, set, gacha.SetPiecesEquipped(t, set));
                setLine = "\n" + set.displayName + " 세트: " + string.Join("  ", lines.ConvertAll(x => x.Substring(2)));
            }
            game.UI.Toast(head + "\n보유 " + owned + "  ·  장착 " + equip + where + setLine, Color.white);
        }

        static string StatText(double atk, double hp)
        {
            string s = "공격력 +" + atk.ToString("0.#") + "%";
            if (hp > 0) s += " 체력 +" + hp.ToString("0.#") + "%";
            return s;
        }

        // ---------- 글자 갱신 ----------

        void RefreshTexts()
        {
            var t = Table;
            titleText.text = t.bannerName;
            infoText.text = "보유 다이아 <color=#7fd6ff>" + NumberFormat.Short(game.Save.diamonds) + "</color>"
                            + "   ·   " + t.bannerName + " Lv." + gacha.Level(t);

            if (levelText != null)
            {
                int level = gacha.Level(t);
                levelText.text = "소환 레벨 <color=#ffe04a>" + level + "</color> / " + t.rules.MaxLevel
                                 + "<size=28>   " + (gacha.IsMaxLevel(t) ? "최고 레벨!" : "다음 레벨까지 " + gacha.PullsToNextLevel(t) + "회") + "</size>";
                gaugeFill.anchorMax = new Vector2(gacha.LevelProgress(t), 1f);
                int untilMyth = gacha.PullsUntilMyth(t);
                pityText.text = (untilMyth > 0 ? "신화 확정까지 <color=#ffe04a>" + untilMyth + "회</color>   ·   " : "")
                                + "지금까지 " + gacha.TotalPulls(t) + "회 소환";
                for (int g = 0; g < rateTexts.Count; g++)
                    rateTexts[g].text = t.Info((GachaGrade)g).label + "\n<size=30>" + GachaManager.Pct(t.rules.Rate(level, (GachaGrade)g)) + "</size>";
            }
            if (singleLabel != null)
            {
                singleLabel.text = "1회 소환\n<size=30>다이아 " + NumberFormat.Short(gacha.Cost(t, 1)) + "</size>";
                singleImage.color = gacha.CheckSummon(t, 1) == null ? Ready : Locked;
                tenLabel.text = "10회 소환\n<size=30>다이아 " + NumberFormat.Short(gacha.Cost(t, 10)) + "</size>"
                                + (t.rules.tenPullGuaranteeHigh ? "\n<size=22>상급 이상 1개 확정</size>" : "");
                tenImage.color = gacha.CheckSummon(t, 10) == null ? Theme.ComicRed : Locked;
            }
        }

        // ---------- 소환 ----------

        void DoSummon(int count)
        {
            if (resultLayer != null) return; // 결과 화면이 떠 있는 동안은 무시
            if (gacha.IsSummoning) return; // 서버 응답을 기다리는 중
            var t = Table;
            gacha.Summon(t, count, results =>
            {
                if (this == null) return;              // 기다리는 사이 창을 닫았어요 (결과는 도감에 들어갔어요)
                if (results == null) return;           // 다이아 부족, 서버 실패 등 (토스트로 알려 줘요)
                if (resultLayer != null) return;
                ShowResults(t, results, count);
            });
        }

        void ShowResults(GachaTable t, List<GachaPull> results, int count)
        {
            resultLayer = UIFactory.Stretch("Result", dim);
            UIFactory.Panel(resultLayer, new Color(0.08f, 0.05f, 0.12f, 0.92f));

            var best = GachaGrade.Low;
            foreach (var p in results) if (p.grade > best) best = p.grade;
            bool great = best >= GachaGrade.Top;

            UIFactory.TitleLabel(UIFactory.Rect("Title", resultLayer, new Vector2(0, 0.8f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero),
                great ? t.Info(best).label + " 획득!" : t.bannerName + " 결과", 72, TextAnchor.MiddleCenter, great ? Theme.StarYellow : Color.white);

            var cards = new List<RectTransform>();
            if (results.Count == 1)
            {
                var cell = UIFactory.Rect("Card0", resultLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, -230), new Vector2(170, 230));
                cards.Add(cell);
                BuildResultCard(cell, t, results[0], 32);
            }
            else
            {
                const int cols = 5;
                int rows = Mathf.CeilToInt(results.Count / (float)cols);
                var grid = UIFactory.Rect("Grid", resultLayer, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(30, -300 * rows / 2f), new Vector2(-30, 300 * rows / 2f));
                for (int i = 0; i < results.Count; i++)
                {
                    int c = i % cols, r = i / cols;
                    var cell = UIFactory.Rect("Card" + i, grid,
                        new Vector2(c / (float)cols, 1f - (r + 1) / (float)rows), new Vector2((c + 1) / (float)cols, 1f - r / (float)rows),
                        new Vector2(6, 8), new Vector2(-6, -8));
                    cards.Add(cell);
                    BuildResultCard(cell, t, results[i], 22);
                }
            }

            var ok = UIFactory.Rect("Ok", resultLayer, new Vector2(0.08f, 0.08f), new Vector2(0.46f, 0.16f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(ok, "확인", 44, Theme.Green, CloseResults, out _);
            var again = UIFactory.Rect("Again", resultLayer, new Vector2(0.54f, 0.08f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(again, "한 번 더 (" + count + "회)", 40, Ready, () => { CloseResults(); DoSummon(count); }, out _);

            StartCoroutine(PopIn(t, cards, results));
        }

        void CloseResults()
        {
            if (resultLayer != null) Destroy(resultLayer.gameObject);
            resultLayer = null;
        }

        /// <summary>카드가 하나씩 튀어나와요. 배속·히트스톱 영향을 안 받게 실제 시간으로 움직여요.</summary>
        IEnumerator PopIn(GachaTable t, List<RectTransform> cards, List<GachaPull> results)
        {
            foreach (var card in cards) card.localScale = Vector3.zero;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                bool great = results[i].grade >= GachaGrade.Top;
                float duration = results[i].grade == GachaGrade.Myth ? 0.45f : great ? 0.3f : 0.16f;
                for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
                {
                    if (card == null) yield break;
                    float k = time / duration;
                    float s = k < 0.7f ? Mathf.Lerp(0f, 1.18f, k / 0.7f) : Mathf.Lerp(1.18f, 1f, (k - 0.7f) / 0.3f);
                    card.localScale = Vector3.one * s;
                    if (great) card.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 25f);
                    yield return null;
                }
                if (card == null) yield break;
                card.localScale = Vector3.one;
                card.localRotation = Quaternion.identity;
                if (results[i].grade == GachaGrade.Myth)
                    game.UI.Toast("신화 " + results[i].item.displayName + "!", Theme.StarYellow);
            }
        }

        // ---------- 카드 ----------

        void BuildResultCard(RectTransform cell, GachaTable t, GachaPull pull, int fontSize)
        {
            string bottom = pull.overflow > 0
                ? "재료 +" + pull.overflow
                : (pull.isNew ? "NEW!" : StarText(t, pull.stars));
            BuildCard(cell, t, pull.item, true, bottom, fontSize);
            if (pull.grade >= GachaGrade.Top)
            {
                // 최상급·신화는 뒤에 빛을 깔아요 (신화는 더 크게)
                float pad = pull.grade == GachaGrade.Myth ? 26f : 12f;
                var glow = UIFactory.Rect("Glow", cell, Vector2.zero, Vector2.one, new Vector2(-pad, -pad), new Vector2(pad, pad));
                var c = t.Info(pull.grade).color;
                var img = UIFactory.Panel(glow, new Color(c.r, c.g, c.b, 0.6f));
                img.sprite = SpriteFactory.Star;
                img.raycastTarget = false;
                glow.SetAsFirstSibling();
            }
        }

        /// <summary>아이템 카드: 등급 색 바탕, 왼쪽 위 등급 글자, 가운데 그림, 아래 이름과 한 줄.</summary>
        void BuildCard(RectTransform cell, GachaTable t, GachaItem w, bool owned, string bottomLine, int fontSize)
        {
            var info = t.Info(w.grade);
            var frame = UIFactory.Rect("Frame", cell, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(frame, owned ? info.color : Locked);

            var iconRect = UIFactory.Rect("Icon", frame, new Vector2(0.14f, 0.38f), new Vector2(0.86f, 0.86f), Vector2.zero, Vector2.zero);
            var sprite = ItemSprite(w);
            if (sprite != null)
            {
                var img = iconRect.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (!owned) img.color = new Color(0.3f, 0.3f, 0.3f, 0.8f); // 아직 없으면 실루엣
            }
            else
            {
                UIFactory.Icon(iconRect, owned ? w.iconColor : new Color(0.4f, 0.4f, 0.4f));
            }

            var badge = UIFactory.Rect("Grade", frame, new Vector2(0, 0.84f), new Vector2(1f, 1f), new Vector2(8, -2), new Vector2(-8, -4));
            UIFactory.TitleLabel(badge, info.label + "  <size=" + (fontSize - 4) + ">" + HeroName(w.heroId) + "</size>", fontSize, TextAnchor.UpperLeft, Color.white).supportRichText = true;

            UIFactory.TitleLabel(UIFactory.Rect("Name", frame, new Vector2(0, 0.17f), new Vector2(1, 0.38f), new Vector2(6, 0), new Vector2(-6, 0)),
                w.displayName, fontSize, TextAnchor.MiddleCenter, Color.white);
            var line = UIFactory.Label(UIFactory.Rect("Line", frame, new Vector2(0, 0.02f), new Vector2(1, 0.18f), new Vector2(6, 4), new Vector2(-6, 0)),
                bottomLine, fontSize - 2, TextAnchor.MiddleCenter, Theme.StarYellow);
            line.supportRichText = true;
        }

        static string HeroName(string heroId)
        {
            int i = System.Array.IndexOf(HeroIds, heroId);
            return i >= 0 ? HeroNames[i] : "";
        }

        static string StarText(GachaTable t, int stars)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < t.maxStars; i++) sb.Append(i < stars ? '★' : '☆');
            return sb.ToString();
        }
    }
}
