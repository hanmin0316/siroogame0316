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

            var myth = t.ItemsOf(GachaGrade.Myth);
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

        void BuildCollectionPage()
        {
            var t = Table;
            const int cols = 5;
            int rows = Mathf.Max(1, Mathf.CeilToInt(t.items.Count / (float)cols));
            rows = Mathf.Max(rows, 4); // 아이템이 적어도 카드가 너무 커지지 않게

            gacha.BannerBonus(t, out double atk, out double hp);
            var summary = UIFactory.Label(UIFactory.Rect("Summary", content, new Vector2(0, 0.92f), Vector2.one, Vector2.zero, Vector2.zero),
                "", 30, TextAnchor.MiddleCenter, Color.white);
            summary.supportRichText = true;
            summary.text = "모은 " + t.itemWord + " " + gacha.OwnedCount(t) + " / " + t.items.Count
                           + "   ·   <color=#ffe04a>공격력 +" + atk.ToString("0.#") + "%  체력 +" + hp.ToString("0.#") + "%</color>";

            var grid = UIFactory.Rect("Grid", content, Vector2.zero, new Vector2(1, 0.91f), Vector2.zero, Vector2.zero);
            // 등급 높은 순서로 보여 줘요
            var sorted = new List<GachaItem>(t.items);
            sorted.Sort((a, b) => b.grade.CompareTo(a.grade));
            for (int i = 0; i < sorted.Count; i++)
            {
                var w = sorted[i];
                int c = i % cols, r = i / cols;
                var cell = UIFactory.Rect("I" + i, grid,
                    new Vector2(c / (float)cols, 1f - (r + 1) / (float)rows), new Vector2((c + 1) / (float)cols, 1f - r / (float)rows),
                    new Vector2(5, 5), new Vector2(-5, -5));
                int stars = gacha.Stars(w);
                BuildCard(cell, t, w, stars > 0, stars > 0 ? StarText(t, stars) : "미보유", 20);

                var button = cell.gameObject.AddComponent<Button>();
                var item = w;
                button.onClick.AddListener(() => ShowItemInfo(t, item));
            }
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
                    var label = row == 0 || col == 0
                        ? UIFactory.TitleLabel(cell, text, 26, TextAnchor.MiddleCenter, color)
                        : UIFactory.Label(cell, text, 25, TextAnchor.MiddleCenter, color);
                    if (row == 0) label.color = new Color(color.r, color.g, color.b, 1f);
                }
            }

            var rules = UIFactory.Label(UIFactory.Rect("Rules", panel, Vector2.zero, new Vector2(1, 0.37f), new Vector2(24, 14), new Vector2(-30, -6)),
                gacha.RulesText(t), 23, TextAnchor.UpperLeft, Theme.Outline);
            rules.supportRichText = true;
        }

        void ShowItemInfo(GachaTable t, GachaItem w)
        {
            int stars = gacha.Stars(w);
            int shownStars = Mathf.Max(1, stars);
            string effect = "공격력 +" + gacha.ItemAttackPercent(t, w, shownStars).ToString("0.#") + "%";
            double hp = gacha.ItemHpPercent(t, w, shownStars);
            if (hp > 0) effect += ", 체력 +" + hp.ToString("0.#") + "%";
            string msg = "[" + t.Info(w.grade).label + "] " + w.displayName + "\n"
                         + (stars > 0 ? StarText(t, stars) + "  보유 효과: " + effect : "얻으면 보유 효과: " + effect);
            game.UI.Toast(msg, Color.white);
        }

        // ---------- 글자 갱신 ----------

        void RefreshTexts()
        {
            var t = Table;
            titleText.text = t.bannerName;
            infoText.text = "보유 다이아 <color=#7fd6ff>" + NumberFormat.Short(game.Save.diamonds) + "</color>"
                            + "   ·   소환 보유 효과 <color=#ffe04a>공격력 +" + gacha.AttackPercent.ToString("0.#") + "%</color>";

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
            var t = Table;
            var results = gacha.Summon(t, count);
            if (results == null) return; // 다이아 부족 등 (토스트로 알려 줘요)
            ShowResults(t, results, count);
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
            var sprite = ArtLibrary.Icon(w.id);
            if (sprite == null && !string.IsNullOrEmpty(w.iconId)) sprite = ArtLibrary.Icon(w.iconId);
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
            UIFactory.TitleLabel(badge, info.label, fontSize, TextAnchor.UpperLeft, Color.white);

            UIFactory.TitleLabel(UIFactory.Rect("Name", frame, new Vector2(0, 0.17f), new Vector2(1, 0.38f), new Vector2(6, 0), new Vector2(-6, 0)),
                w.displayName, fontSize, TextAnchor.MiddleCenter, Color.white);
            var line = UIFactory.Label(UIFactory.Rect("Line", frame, new Vector2(0, 0.02f), new Vector2(1, 0.18f), new Vector2(6, 4), new Vector2(-6, 0)),
                bottomLine, fontSize - 2, TextAnchor.MiddleCenter, Theme.StarYellow);
            line.supportRichText = true;
        }

        static string StarText(GachaTable t, int stars)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < t.maxStars; i++) sb.Append(i < stars ? '★' : '☆');
            return sb.ToString();
        }
    }
}
