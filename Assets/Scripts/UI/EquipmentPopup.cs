using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 장비 창. 사용자가 보내 준 "캐릭터 디자인 시트" 모양을 따라요.
    ///   위: 영웅 고르기 (기사 · 성직자 · 마법사 · 궁수)
    ///   가운데 카드: 리본 제목 + 역할, 왼쪽 무기 2칸, 가운데 캐릭터, 오른쪽 장비 2칸 + 스킬 2개
    ///   아래: 커스텀 / 장비 / 스킬 / 성장 탭과 내용 (성장: 영웅 레벨업 · 성급 · 파티 무기 돌파)
    /// 내용은 모두 EquipmentTable 데이터에서 읽어요.
    /// </summary>
    public class EquipmentPopup : MonoBehaviour
    {
        enum Page { Custom, Gear, Skill, Growth }

        GameManager game;
        EquipmentManager eq;

        readonly List<HeroData> heroes = new List<HeroData>();
        int heroIndex;
        Page page = Page.Custom;
        LookSlot lookSlot = LookSlot.Costume;
        int lookPage;
        string pendingBuyId; // 한 번 누르면 확인, 두 번 누르면 다이아로 구매

        RectTransform sheet, content;
        RectTransform root, picker; // 소환 아이템 고르기 창
        Text statsText, walletText;
        readonly List<Image> heroTabs = new List<Image>();
        readonly List<Image> pageTabs = new List<Image>();
        bool contentDirty;
        float dirtyTimer;

        const int LookColumns = 6;
        const int LookRows = 2;
        static readonly Color Ink = Theme.Outline;
        static readonly Color InkSoft = Theme.InkSoft;
        static readonly Color Ready = Theme.Orange;
        static readonly Color Locked = Theme.Locked;

        HeroData Hero => heroes[heroIndex];

        public static EquipmentPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("EquipmentPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<EquipmentPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim)
        {
            root = dim;
            game = owner;
            eq = game.Equipment;
            CollectHeroes();

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490, -760), new Vector2(490, 760));
            UIFactory.RoundPanel(box, Theme.Parchment);

            // 제목 리본
            Ribbon(UIFactory.Rect("Title", box, new Vector2(0.25f, 0.935f), new Vector2(0.75f, 0.99f), Vector2.zero, Vector2.zero), "장비", 56);

            // 영웅 고르기
            var heroRow = Area(box, 0.872f, 0.928f);
            float w = 1f / heroes.Count;
            for (int i = 0; i < heroes.Count; i++)
            {
                int index = i;
                var rt = UIFactory.Rect("Hero" + i, heroRow, new Vector2(i * w, 0), new Vector2((i + 1) * w, 1), new Vector2(6, 0), new Vector2(-6, 0));
                var button = UIFactory.CreateButton(rt, heroes[i].displayName, 38, Theme.Mint, () => SelectHero(index), out _);
                heroTabs.Add(button.GetComponent<Image>());
            }

            // 디자인 시트 카드 (내용은 SelectHero 때마다 다시 그려요)
            sheet = Area(box, 0.5f, 0.865f);

            statsText = UIFactory.Label(Area(box, 0.462f, 0.497f), "", 32, TextAnchor.MiddleCenter, Ink);
            statsText.supportRichText = true;
            // 재화 줄: 진한 띠 위에 흰 글자 + 색 숫자 (밝은 바탕에서도 또렷하게)
            var walletBar = Area(box, 0.428f, 0.464f);
            UIFactory.RoundPanel(walletBar, new Color(0.17f, 0.11f, 0.18f, 0.92f)).raycastTarget = false;
            walletText = UIFactory.TitleLabel(UIFactory.Rect("Text", walletBar, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2)),
                "", 28, TextAnchor.MiddleCenter, Color.white);
            walletText.supportRichText = true;

            // 커스텀 / 장비 / 스킬 / 성장 탭
            var tabRow = Area(box, 0.37f, 0.425f);
            string[] names = { "커스텀", "장비", "스킬", "성장" };
            float tabW = 1f / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var p = (Page)i;
                var rt = UIFactory.Rect("Page" + i, tabRow, new Vector2(i * tabW, 0), new Vector2((i + 1) * tabW, 1), new Vector2(6, 0), new Vector2(-6, 0));
                var button = UIFactory.CreateButton(rt, names[i], 38, Theme.Mint, () => ShowPage(p), out _);
                pageTabs.Add(button.GetComponent<Image>());
            }

            content = Area(box, 0.088f, 0.362f);

            var close = UIFactory.Rect("Close", box, new Vector2(0.3f, 0.018f), new Vector2(0.7f, 0.078f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(close, "닫기", 44, Locked, () => Destroy(gameObject), out _);

            eq.Changed += RebuildAll;
            game.Growth.Changed += RebuildAll;
            game.Gacha.Changed += OnGachaChanged;
            game.Changed += OnGameChanged;
            SelectHero(0);
        }

        void OnDestroy()
        {
            if (eq != null) eq.Changed -= RebuildAll;
            if (game != null && game.Growth != null) game.Growth.Changed -= RebuildAll;
            if (game != null && game.Gacha != null) game.Gacha.Changed -= OnGachaChanged;
            if (game != null) game.Changed -= OnGameChanged;
        }

        void Update()
        {
            // 골드가 바뀔 때마다(몬스터 처치) 다시 그리지 않고, 1초에 한 번만 버튼 색을 갱신해요
            if (!contentDirty) return;
            dirtyTimer -= Time.unscaledDeltaTime;
            if (dirtyTimer > 0f) return;
            contentDirty = false;
            BuildContent();
        }

        void OnGameChanged()
        {
            RefreshTexts();
            if (!contentDirty)
            {
                contentDirty = true;
                dirtyTimer = 1f;
            }
        }

        void CollectHeroes()
        {
            // 장비 데이터의 영웅 소개 순서대로 (기사, 성직자, 마법사, 궁수), 나머지는 뒤에
            var party = game.Config.party;
            foreach (var profile in eq.Table.profiles)
                foreach (var h in party)
                    if (h != null && profile != null && h.id == profile.heroId && !heroes.Contains(h)) heroes.Add(h);
            foreach (var h in party)
                if (h != null && !heroes.Contains(h)) heroes.Add(h);
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        static void Clear(RectTransform rt)
        {
            foreach (Transform child in rt) Destroy(child.gameObject);
        }

        // ---------- 선택 ----------

        void SelectHero(int index)
        {
            scrollY = 0f;
            heroIndex = Mathf.Clamp(index, 0, heroes.Count - 1);
            lookPage = 0;
            pendingBuyId = null;
            RebuildAll();
        }

        void ShowPage(Page p)
        {
            if (p != page) scrollY = 0f;
            page = p;
            pendingBuyId = null;
            RebuildAll();
        }

        void RebuildAll()
        {
            for (int i = 0; i < heroTabs.Count; i++) heroTabs[i].color = i == heroIndex ? Theme.Yellow : Theme.Mint;
            for (int i = 0; i < pageTabs.Count; i++) pageTabs[i].color = i == (int)page ? Theme.Yellow : Theme.Mint;
            BuildSheet();
            BuildContent();
            RefreshTexts();
        }

        void RefreshTexts()
        {
            var h = Hero;
            statsText.text = "전투력 <color=#d2552a>" + NumberFormat.Short(eq.Power(h)) + "</color>"
                             + "   ·   공격력 " + NumberFormat.Short(eq.Attack(h))
                             + "   ·   체력 " + NumberFormat.Short(eq.MaxHp(h))
                             + "\n<size=28><b>파티 전투력 <color=#d2552a>" + NumberFormat.Short(eq.PartyPower())
                             + "</color></b>  (파티 무기 +" + game.Save.weaponLevel + " 포함)</size>";
            walletText.text = "골드 <color=#ffd84a>" + NumberFormat.Short(game.Save.gold) + "</color>"
                              + "   다이아 <color=#7fd6ff>" + NumberFormat.Short(game.Save.diamonds) + "</color>";
            if (page == Page.Growth)
                walletText.text += "   물약 <color=#8fe0ff>" + NumberFormat.Short(game.GetMaterial(HeroGrowthTable.ExpPotionId)) + "</color>"
                                   + "   성급 <color=#9dff8f>" + NumberFormat.Short(game.GetMaterial(HeroGrowthTable.StarShardId)) + "</color>"
                                   + "   돌파 <color=#ffa66b>" + NumberFormat.Short(game.GetMaterial(HeroGrowthTable.BreakthroughOreId)) + "</color>";
            else
                walletText.text += "   강화석 <color=#ffb27a>" + NumberFormat.Short(game.GetMaterial(EquipmentTable.EnhanceStoneId)) + "</color>"
                                   + "   스킬북 <color=#c9a4ff>" + NumberFormat.Short(game.GetMaterial(EquipmentTable.SkillBookId)) + "</color>";
        }

        // ---------- 디자인 시트 카드 ----------

        void BuildSheet()
        {
            Clear(sheet);
            var h = Hero;
            var card = UIFactory.Stretch("Card", sheet);
            UIFactory.RoundPanel(card, Theme.ParchmentDeep);

            var profile = eq.Table.Profile(h.id);
            Ribbon(UIFactory.Rect("Ribbon", card, new Vector2(0.2f, 0.86f), new Vector2(0.8f, 0.98f), Vector2.zero, Vector2.zero), h.displayName, 44);
            // 역할 + 영웅 레벨·별 (누르면 성장 탭)
            string growth = "Lv." + game.Growth.Level(h) + " " + HeroGrowthManager.StarText(game.Growth.Stars(h), game.Growth.Table.MaxStars);
            string roleLine = profile != null && !string.IsNullOrEmpty(profile.roleText) ? "역할: " + profile.roleText + "  ·  " + growth : growth;
            var roleLabel = UIFactory.TitleLabel(UIFactory.Rect("Role", card, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.86f), Vector2.zero, Vector2.zero),
                roleLine, 30, TextAnchor.MiddleCenter, Ink);
            var roleTap = roleLabel.gameObject.AddComponent<Button>();
            roleTap.transition = Selectable.Transition.None;
            roleTap.onClick.AddListener(() => ShowPage(Page.Growth));

            // 장비 칸: 종류 순서(무기, 보조, 투구, 갑옷, 장갑, 신발, 장신구)로 왼쪽 4칸 + 오른쪽 위 나머지
            var slots = eq.Table.AllItemsFor(h.id);
            var left = UIFactory.Rect("Gear", card, new Vector2(0.02f, 0.03f), new Vector2(0.25f, 0.84f), Vector2.zero, Vector2.zero);
            Header(left, 0.9f, 1f, "장비");
            int leftCount = Mathf.Min(4, slots.Count);
            for (int i = 0; i < leftCount; i++)
            {
                float yMax = 0.9f - i * 0.225f;
                var slot = UIFactory.Rect("L" + i, left, new Vector2(0.05f, yMax - 0.225f), new Vector2(0.95f, yMax), Vector2.zero, Vector2.zero);
                GearSlot(slot, slots[i]);
            }

            // 가운데: 캐릭터 (초상화 일러스트가 있으면 그걸, 없으면 고른 의상)
            var center = UIFactory.Rect("Hero", card, new Vector2(0.27f, 0.03f), new Vector2(0.62f, 0.8f), Vector2.zero, Vector2.zero);
            var portrait = ArtLibrary.Portrait(h.id);
            var art = UIFactory.Rect("Art", center, new Vector2(0, 0.12f), Vector2.one, Vector2.zero, Vector2.zero);
            var img = art.gameObject.AddComponent<Image>();
            img.sprite = portrait != null ? portrait : ArtLibrary.Thumbnail(eq.HeroArt(h));
            img.color = portrait != null ? Color.white : eq.HeroTint(h);
            img.preserveAspect = true;
            img.raycastTarget = false;
            var costume = eq.SelectedLook(h, LookSlot.Costume);
            UIFactory.TitleLabel(UIFactory.Rect("Costume", center, Vector2.zero, new Vector2(1, 0.12f), Vector2.zero, Vector2.zero),
                costume != null ? costume.displayName : "", 28, TextAnchor.MiddleCenter, Ink);
            var tap = art.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            img.raycastTarget = true;
            tap.onClick.AddListener(() => ShowPage(Page.Custom));

            // 오른쪽 위: 나머지 장비 칸 (가로로 최대 3칸)
            var right = UIFactory.Rect("Right", card, new Vector2(0.63f, 0.03f), new Vector2(0.98f, 0.84f), Vector2.zero, Vector2.zero);
            int rest = slots.Count - leftCount;
            if (rest > 0)
            {
                Header(right, 0.9f, 1f, "장비");
                int per = Mathf.Max(3, rest);
                for (int i = 0; i < rest; i++)
                {
                    var slot = UIFactory.Rect("R" + i, right, new Vector2(i / (float)per + 0.01f, 0.5f), new Vector2((i + 1) / (float)per - 0.01f, 0.9f), Vector2.zero, Vector2.zero);
                    GearSlot(slot, slots[leftCount + i]);
                }
            }

            // 오른쪽 아래: 스킬 2개
            Header(right, 0.4f, 0.5f, "스킬");
            var skills = eq.Skills(h);
            for (int i = 0; i < 2; i++)
            {
                var slot = UIFactory.Rect("S" + i, right, new Vector2(i * 0.5f + 0.02f, 0f), new Vector2(i * 0.5f + 0.48f, 0.4f), Vector2.zero, Vector2.zero);
                SkillSlot(slot, i < skills.Count ? skills[i] : null);
            }
        }

        static void Header(RectTransform parent, float yMin, float yMax, string text)
        {
            UIFactory.TitleLabel(UIFactory.Rect("Header", parent, new Vector2(0, yMin), new Vector2(1, yMax), Vector2.zero, Vector2.zero),
                text, 30, TextAnchor.MiddleCenter, Ink);
        }

        /// <summary>
        /// 카드 위 장비 칸: 아이콘 + 이름 + 강화 단계. 누르면 소환 장비 고르기 창.
        /// 소환 장비를 끼웠으면 그 그림과 이름이 보여요 (칸의 강화 단계는 그대로).
        /// </summary>
        void GearSlot(RectTransform slot, EquipmentItem item)
        {
            var frame = UIFactory.Rect("Frame", slot, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            SquareInside(frame);
            SlotFrame(frame, () => { ShowPage(Page.Gear); if (item != null) OpenPicker(item.id, item.displayName, false, item.acceptType); });
            var gachaItem = item != null ? game.Gacha.Equipped(item.id) : null;
            if (item != null)
            {
                if (gachaItem != null) GachaIcon(frame, gachaItem);
                else IconImage(frame, item.id, item.iconColor);
                int level = eq.GearLevel(item);
                if (level > 0) Badge(frame, "+" + level);
            }
            UIFactory.Label(UIFactory.Rect("Name", slot, Vector2.zero, new Vector2(1, 0.3f), new Vector2(-10, 0), new Vector2(10, 0)),
                gachaItem != null ? gachaItem.displayName : item != null ? item.displayName : "빈 칸", 22, TextAnchor.UpperCenter, Ink);
        }

        /// <summary>카드 위 스킬 칸: 아이콘 + 이름 + 레벨. 누르면 스킬 탭.</summary>
        void SkillSlot(RectTransform slot, SkillData skill)
        {
            var frame = UIFactory.Rect("Frame", slot, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            SquareInside(frame);
            SlotFrame(frame, () => { ShowPage(Page.Skill); if (skill != null) OpenPicker(skill.id, skill.displayName, true, GachaEquipType.Any); });
            var gachaSkill = skill != null ? game.Gacha.Equipped(skill.id) : null;
            if (skill != null)
            {
                int level = eq.SkillLevel(skill);
                if (gachaSkill != null) GachaIcon(frame, gachaSkill);
                else
                {
                    var icon = IconImage(frame, skill.id, skill.iconColor);
                    if (level == 0) icon.color = new Color(1f, 1f, 1f, 0.45f); // 안 배운 스킬은 흐리게
                }
                // 뽑은 스킬을 끼웠으면 그 스킬의 레벨 (뽑으면 바로 Lv.1)
                if (gachaSkill != null) Badge(frame, "Lv." + game.Gacha.ItemLevel(gachaSkill));
                else Badge(frame, level > 0 ? "Lv." + level : "미습득");
            }
            UIFactory.Label(UIFactory.Rect("Name", slot, Vector2.zero, new Vector2(1, 0.34f), new Vector2(-10, 0), new Vector2(10, 0)),
                gachaSkill != null ? gachaSkill.displayName : skill != null ? skill.displayName : "", 22, TextAnchor.UpperCenter, Ink);
        }

        /// <summary>칸 높이에 맞춰 가로를 같게 (정사각형 아이콘 칸).</summary>
        static void SquareInside(RectTransform frame)
        {
            var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fitter.aspectRatio = 1f;
        }

        static Button SlotFrame(RectTransform frame, UnityEngine.Events.UnityAction onClick)
        {
            var img = UIFactory.RoundPanel(frame, Theme.Parchment);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>아이콘 그림 (Art/Icons/{id}.png). 없으면 색 동그라미.</summary>
        static Image IconImage(RectTransform frame, string id, Color fallback)
        {
            var rt = UIFactory.Rect("Icon", frame, Vector2.zero, Vector2.one, new Vector2(10, 12), new Vector2(-10, -10));
            var sprite = ArtLibrary.Icon(id);
            if (sprite == null) return UIFactory.Icon(rt, fallback);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static void Badge(RectTransform frame, string text)
        {
            var rt = UIFactory.Rect("Badge", frame, new Vector2(0.35f, 0f), new Vector2(1.08f, 0.3f), new Vector2(0, -8), new Vector2(0, 0));
            UIFactory.RoundPanel(rt, Theme.Orange).raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(4, 2), new Vector2(-4, 0)),
                text, 22, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>리본 모양 제목 (양쪽에 진한 꼬리).</summary>
        static void Ribbon(RectTransform rt, string text, int fontSize)
        {
            var tailL = UIFactory.Rect("TailL", rt, new Vector2(-0.06f, 0.1f), new Vector2(0.12f, 0.8f), Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(tailL, Theme.RibbonDark).raycastTarget = false;
            var tailR = UIFactory.Rect("TailR", rt, new Vector2(0.88f, 0.1f), new Vector2(1.06f, 0.8f), Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(tailR, Theme.RibbonDark).raycastTarget = false;
            var body = UIFactory.Rect("Body", rt, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(body, Theme.Ribbon).raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Text", body, Vector2.zero, Vector2.one, new Vector2(10, 4), new Vector2(-10, 0)),
                text, fontSize, TextAnchor.MiddleCenter, Theme.Outline);
        }

        // ---------- 아래 내용 (탭) ----------

        void BuildContent()
        {
            contentDirty = false;
            // 1초마다 다시 그려도 목록을 밀어 둔 위치가 그대로 있게
            var oldScroll = content.GetComponentInChildren<ScrollRect>();
            if (oldScroll != null && oldScroll.content != null) scrollY = oldScroll.content.anchoredPosition.y;
            Clear(content);
            switch (page)
            {
                case Page.Custom: BuildCustom(); break;
                case Page.Gear: BuildGear(); break;
                case Page.Skill: BuildSkills(); break;
                case Page.Growth: BuildGrowth(); break;
            }
        }

        // 커스텀: 의상 / 색감 고르기
        void BuildCustom()
        {
            var h = Hero;
            var top = UIFactory.Rect("Top", content, new Vector2(0, 0.82f), Vector2.one, Vector2.zero, Vector2.zero);
            SmallButton(top, 0f, 0.22f, "의상", lookSlot == LookSlot.Costume ? Theme.Yellow : Theme.Mint, () => SetLookSlot(LookSlot.Costume));
            SmallButton(top, 0.23f, 0.45f, "색감", lookSlot == LookSlot.Color ? Theme.Yellow : Theme.Mint, () => SetLookSlot(LookSlot.Color));

            var options = eq.Looks(h, lookSlot);
            int perPage = LookColumns * LookRows;
            int pages = Mathf.Max(1, (options.Count + perPage - 1) / perPage);
            lookPage = Mathf.Clamp(lookPage, 0, pages - 1);
            if (pages > 1)
            {
                SmallButton(top, 0.6f, 0.72f, "<", lookPage > 0 ? Theme.Blue : Locked, () => TurnLookPage(-1));
                UIFactory.TitleLabel(UIFactory.Rect("PageNo", top, new Vector2(0.72f, 0), new Vector2(0.86f, 1), Vector2.zero, Vector2.zero),
                    (lookPage + 1) + " / " + pages, 30, TextAnchor.MiddleCenter, Ink);
                SmallButton(top, 0.86f, 1f, ">", lookPage < pages - 1 ? Theme.Blue : Locked, () => TurnLookPage(1));
            }

            var grid = UIFactory.Rect("Grid", content, Vector2.zero, new Vector2(1, 0.8f), Vector2.zero, Vector2.zero);
            var selected = eq.SelectedLook(h, lookSlot);
            float cw = 1f / LookColumns, ch = 1f / LookRows;
            for (int i = 0; i < perPage; i++)
            {
                int n = lookPage * perPage + i;
                if (n >= options.Count) break;
                var option = options[n];
                int col = i % LookColumns, row = i / LookColumns;
                var cell = UIFactory.Rect("Look" + n, grid, new Vector2(col * cw, 1f - (row + 1) * ch), new Vector2((col + 1) * cw, 1f - row * ch),
                    new Vector2(5, 5), new Vector2(-5, -5));
                LookCell(cell, h, option, option == selected);
            }
        }

        void LookCell(RectTransform cell, HeroData h, LookOption option, bool isSelected)
        {
            bool unlocked = eq.IsUnlocked(option);
            bool pending = pendingBuyId == option.id;
            Color bg = isSelected ? Theme.Yellow : pending ? Theme.Orange : unlocked ? Theme.ParchmentDeep : Theme.Locked;
            var img = UIFactory.RoundPanel(cell, bg);
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(() => OnLookClicked(h, option));

            var pic = UIFactory.Rect("Pic", cell, new Vector2(0, 0.3f), Vector2.one, new Vector2(8, 0), new Vector2(-8, -8));
            if (option.slot == LookSlot.Costume)
            {
                Sprite art = string.IsNullOrEmpty(option.artPath) ? ArtLibrary.Hero(h.id) : ArtLibrary.Costume(option.artPath);
                var image = pic.gameObject.AddComponent<Image>();
                image.sprite = ArtLibrary.Thumbnail(art != null ? art : ArtLibrary.Hero(h.id));
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (!unlocked) image.color = new Color(1f, 1f, 1f, 0.6f);
            }
            else
            {
                // 색감: 지금 의상 그림에 그 색을 입혀서 미리 보여 줘요
                var image = pic.gameObject.AddComponent<Image>();
                image.sprite = ArtLibrary.Thumbnail(eq.HeroArt(h));
                image.color = option.color;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            string label = option.displayName;
            if (pending) label = "한 번 더 누르면\n구매";
            else if (!unlocked) label = "다이아 " + option.diamondPrice;
            UIFactory.Label(UIFactory.Rect("Name", cell, Vector2.zero, new Vector2(1, 0.3f), new Vector2(4, 4), new Vector2(-4, 0)),
                label, 20, TextAnchor.MiddleCenter, Ink);
        }

        void OnLookClicked(HeroData h, LookOption option)
        {
            if (!eq.IsUnlocked(option) && pendingBuyId != option.id)
            {
                pendingBuyId = option.id;
                game.UI.Toast("한 번 더 누르면 다이아 " + option.diamondPrice + "개로 열어요", Theme.Diamond);
                BuildContent();
                return;
            }
            pendingBuyId = null;
            eq.SelectLook(h, option, reason =>
            {
                if (this == null) return; // 기다리는 사이 창을 닫았어요
                if (reason != null) game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                BuildContent();
            });
        }

        void SetLookSlot(LookSlot slot)
        {
            lookSlot = slot;
            lookPage = 0;
            pendingBuyId = null;
            BuildContent();
        }

        void TurnLookPage(int delta)
        {
            lookPage += delta;
            pendingBuyId = null;
            BuildContent();
        }

        // 장비: 칸마다 강화 + 소환 장비 장착 (칸이 많아서 위아래로 밀어 봐요)
        void BuildGear()
        {
            var h = Hero;
            var list = eq.Table.AllItemsFor(h.id);
            var setLines = SetSummary(h.id);
            int top = setLines != null ? 1 : 0; // 맨 위 한 줄은 세트 효과 요약
            var scroll = ScrollList(content, list.Count + top, GearRowHeight);
            if (setLines != null)
            {
                var setRow = UIFactory.Rect("Sets", scroll, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(0, -GearRowHeight + 4), new Vector2(0, -4));
                UIFactory.RoundPanel(setRow, Theme.Parchment);
                var setText = UIFactory.Label(UIFactory.Rect("Text", setRow, Vector2.zero, Vector2.one, new Vector2(20, 4), new Vector2(-20, -4)),
                    setLines, 22, TextAnchor.MiddleLeft, Ink);
                setText.supportRichText = true;
            }
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                int y = i + top;
                var row = UIFactory.Rect("Row" + i, scroll, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(0, -(y + 1) * GearRowHeight + 4), new Vector2(0, -y * GearRowHeight - 4));
                UIFactory.RoundPanel(row, Theme.ParchmentDeep);
                RowIcon(row, item.id, item.iconColor);

                int level = eq.GearLevel(item);
                string slotName = item.acceptType != GachaEquipType.Any ? GachaEquipTypes.Name(item.acceptType)
                    : item.slot == EquipSlot.Weapon ? "무기" : "장비";
                var gachaItem = game.Gacha.Equipped(item.id);
                if (gachaItem != null) ReplaceRowIcon(row, gachaItem);
                UIFactory.TitleLabel(UIFactory.Rect("Name", row, new Vector2(0, 0.5f), new Vector2(0.47f, 1), new Vector2(110, 0), new Vector2(0, -4)),
                    "[" + slotName + "] " + (gachaItem != null ? gachaItem.displayName : item.displayName) + "  +" + level, 28, TextAnchor.MiddleLeft, Ink);
                EquipButton(row, item.id, item.displayName, false, item.acceptType, gachaItem);
                string statText = "강화 " + StatLine(level * item.attackPercentPerLevel, level * item.hpPercentPerLevel);
                statText += gachaItem != null
                    ? "\n<color=#7a4fb0>장착 " + GachaEffectLine(gachaItem) + SetTag(gachaItem) + "</color>"
                    : "\n<color=#8a7a6a>강화할 때마다 " + StatLine(item.attackPercentPerLevel, item.hpPercentPerLevel) + "</color>";
                var stat = UIFactory.Label(UIFactory.Rect("Stat", row, new Vector2(0, 0.04f), new Vector2(0.47f, 0.52f), new Vector2(110, 0), Vector2.zero),
                    statText, 20, TextAnchor.MiddleLeft, InkSoft);
                stat.supportRichText = true;

                var btnRect = UIFactory.Rect("Upgrade", row, new Vector2(0.64f, 0.08f), new Vector2(1, 0.92f), Vector2.zero, new Vector2(-10, 0));
                string label;
                if (eq.IsGearMax(item)) label = "최대 강화";
                else
                {
                    label = "강화\n<size=22>" + NumberFormat.Short(item.GoldCost(level)) + " 골드";
                    int mat = item.MaterialCost(level);
                    if (mat > 0) label += " · 강화석 " + mat;
                    label += "</size>";
                }
                var button = UIFactory.CreateButton(btnRect, label, 30, eq.CheckGearUpgrade(item) == null ? Ready : Locked,
                    () => eq.UpgradeGear(item), out var text);
                text.supportRichText = true;
                if (eq.IsGearMax(item)) button.interactable = false;
            }
        }

        // 스킬: 스킬북으로 배우기 / 레벨업
        void BuildSkills()
        {
            var h = Hero;
            var skills = eq.Skills(h);
            int rows = Mathf.Max(2, skills.Count);
            float rh = 1f / rows;
            for (int i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                var row = UIFactory.Rect("Skill" + i, content, new Vector2(0, 1f - (i + 1) * rh), new Vector2(1, 1f - i * rh), new Vector2(0, 6), new Vector2(0, -6));
                UIFactory.RoundPanel(row, Theme.ParchmentDeep);
                var icon = RowIcon(row, skill.id, skill.iconColor, 140);
                int level = eq.SkillLevel(skill);
                if (level == 0) icon.color = new Color(1f, 1f, 1f, 0.5f);

                var gachaSkill = game.Gacha.Equipped(skill.id);
                if (gachaSkill != null)
                {
                    ReplaceRowIcon(row, gachaSkill);
                    GachaSkillRow(row, skill, gachaSkill);
                    continue;
                }
                UIFactory.TitleLabel(UIFactory.Rect("Name", row, new Vector2(0, 0.62f), new Vector2(0.47f, 1), new Vector2(170, 0), new Vector2(0, -8)),
                    skill.displayName + "  " + (level > 0 ? "Lv." + level + " / " + skill.maxLevel : "(미습득)"), 30, TextAnchor.MiddleLeft, Ink);
                UIFactory.Label(UIFactory.Rect("Desc", row, new Vector2(0, 0.34f), new Vector2(0.47f, 0.62f), new Vector2(170, 0), Vector2.zero),
                    level > 0 ? BattleSkill.Create(skill.id, skill.displayName, h.id, i, GachaGrade.Low, level, false).Describe() : skill.description,
                    20, TextAnchor.MiddleLeft, InkSoft);
                EquipButton(row, skill.id, skill.displayName, true, GachaEquipType.Any, gachaSkill);
                string what = skill.effect == SkillEffect.AttackPercent ? (h.role == HeroRole.Healer ? "회복량" : "공격력") : "체력";
                string effect = what + " +" + (level * skill.percentPerLevel).ToString("0.#") + "%";
                if (level < skill.maxLevel) effect += "  →  +" + ((level + 1) * skill.percentPerLevel).ToString("0.#") + "%";
                var effectText = UIFactory.Label(UIFactory.Rect("Effect", row, new Vector2(0, 0.06f), new Vector2(0.47f, 0.34f), new Vector2(170, 0), Vector2.zero),
                    "<color=#d2552a>" + effect + "</color>", 26, TextAnchor.MiddleLeft, Ink);
                effectText.supportRichText = true;

                var btnRect = UIFactory.Rect("Upgrade", row, new Vector2(0.64f, 0.2f), new Vector2(1, 0.8f), Vector2.zero, new Vector2(-12, 0));
                string label = level >= skill.maxLevel
                    ? "최대 레벨"
                    : (level == 0 ? "배우기" : "레벨업") + "\n<size=22>스킬북 " + skill.BookCost(level) + " · " + NumberFormat.Short(skill.GoldCost(level)) + " 골드</size>";
                var button = UIFactory.CreateButton(btnRect, label, 32, eq.CheckSkillUpgrade(skill) == null ? Ready : Locked,
                    () => eq.UpgradeSkill(skill), out var text);
                text.supportRichText = true;
                if (level >= skill.maxLevel) button.interactable = false;
            }
        }

        /// <summary>뽑은 스킬을 낀 스킬 줄: 그 스킬의 레벨·장착 효과, 골드 + 스킬북으로 레벨업.</summary>
        void GachaSkillRow(RectTransform row, SkillData slot, GachaItem item)
        {
            var gacha = game.Gacha;
            var t = gacha.TableOf(item);
            int level = gacha.ItemLevel(item);
            int max = t != null ? t.maxItemLevel : 1;
            string grade = t != null ? t.Info(item.grade).label : "";
            UIFactory.TitleLabel(UIFactory.Rect("Name", row, new Vector2(0, 0.62f), new Vector2(0.47f, 1), new Vector2(170, 0), new Vector2(0, -8)),
                item.displayName + "  Lv." + level + " / " + max, 30, TextAnchor.MiddleLeft, Ink);
            UIFactory.Label(UIFactory.Rect("Desc", row, new Vector2(0, 0.34f), new Vector2(0.47f, 0.62f), new Vector2(170, 0), Vector2.zero),
                grade + " " + new string('★', gacha.Stars(item)) + "  " + BattleSkill.Create(item.id, item.displayName, Hero.id, 0, item.grade, Mathf.Max(1, level), true).Describe(),
                20, TextAnchor.MiddleLeft, InkSoft);
            EquipButton(row, slot.id, slot.displayName, true, GachaEquipType.Any, item);

            string effect = GachaEffectLine(item);
            if (level < max)
            {
                int stars = gacha.Stars(item);
                double factorNow = gacha.LevelFactor(t, item);
                double factorNext = 1.0 + level * t.bonusPerItemLevel;
                double scale = factorNow > 0 ? factorNext / factorNow : 1.0;
                effect += "  →  " + StatLine(gacha.EquipAttackPercent(t, item, stars) * scale, gacha.EquipHpPercent(t, item, stars) * scale);
            }
            var effectText = UIFactory.Label(UIFactory.Rect("Effect", row, new Vector2(0, 0.06f), new Vector2(0.47f, 0.34f), new Vector2(170, 0), Vector2.zero),
                "<color=#d2552a>" + effect + "</color>", 22, TextAnchor.MiddleLeft, Ink);
            effectText.supportRichText = true;

            var btnRect = UIFactory.Rect("Upgrade", row, new Vector2(0.64f, 0.2f), new Vector2(1, 0.8f), Vector2.zero, new Vector2(-12, 0));
            string label = level >= max
                ? "최대 레벨"
                : "레벨업\n<size=22>스킬북 " + gacha.LevelUpBooks(item) + " · " + NumberFormat.Short(gacha.LevelUpGold(item)) + " 골드</size>";
            var button = UIFactory.CreateButton(btnRect, label, 32, gacha.CheckLevelUp(item) == null ? Ready : Locked,
                () => gacha.LevelUp(item), out var text);
            text.supportRichText = true;
            if (level >= max) button.interactable = false;
        }

        /// <summary>소환 아이템의 지금 장착 효과 (별·레벨 반영).</summary>
        string GachaEffectLine(GachaItem item)
        {
            var t = game.Gacha.TableOf(item);
            if (t == null) return "효과 없음";
            int stars = game.Gacha.Stars(item);
            return StatLine(game.Gacha.EquipAttackPercent(t, item, stars), game.Gacha.EquipHpPercent(t, item, stars));
        }

        /// <summary>장비 줄 뒤에 붙는 세트 표시. 예: " · 화룡 세트 2/5".</summary>
        string SetTag(GachaItem item)
        {
            var t = game.Gacha.TableOf(item);
            var set = t != null ? t.SetOf(item) : null;
            if (set == null) return "";
            return " · " + set.displayName + " 세트 " + game.Gacha.SetPiecesEquipped(t, set) + "/" + GachaManager.SetSize(t, set);
        }

        /// <summary>장비 탭 맨 위 세트 효과 요약. 소환 장비를 하나도 안 꼈으면 null.</summary>
        string SetSummary(string heroId)
        {
            var t = game.Gacha.TableForSlot(false);
            if (t == null || t.sets == null || t.sets.Count == 0) return null;
            var parts = new List<string>();
            foreach (var set in t.sets)
            {
                if (set == null || set.heroId != heroId) continue;
                int pieces = game.Gacha.SetPiecesEquipped(t, set);
                if (pieces <= 0) continue;
                GachaManager.SetBonus(t, set, pieces, out double atk, out double hp);
                parts.Add("<b>" + set.displayName + " 세트 " + pieces + "/" + GachaManager.SetSize(t, set) + "</b>  "
                    + (atk > 0 || hp > 0 ? "<color=#d2552a>" + StatLine(atk, hp) + "</color>" : "<color=#8a7a6a>2개부터 효과</color>"));
            }
            if (parts.Count == 0)
            {
                string example = "";
                foreach (var set in t.sets)
                    if (set != null && set.heroId == heroId && set.grade == GachaGrade.Top) example = " (예: 최상급 = " + set.displayName + " 세트)";
                return "<b>세트 효과</b>  같은 등급 장비" + example + "를 2개 이상 끼우면\n공격력·체력이 올라요. 등급이 높을수록 효과가 커요";
            }
            if (parts.Count > 2) parts.RemoveRange(2, parts.Count - 2); // 두 줄까지만
            return string.Join("\n", parts);
        }

        // ---------- 소환 장비·스킬 장착 ----------

        void OnGachaChanged()
        {
            RebuildAll();
            if (picker != null) OpenPicker(pickerSlot, pickerSlotName, pickerSkill, pickerType); // 고르기 창도 새로 그려요
        }

        /// <summary>줄 가운데의 "장착/교체" 버튼. 누르면 고르기 창.</summary>
        void EquipButton(RectTransform row, string slotId, string slotName, bool skillSlot, GachaEquipType type, GachaItem current)
        {
            var rt = UIFactory.Rect("Equip", row, new Vector2(0.47f, 0.14f), new Vector2(0.63f, 0.86f), new Vector2(4, 0), new Vector2(-6, 0));
            UIFactory.CreateButton(rt, current != null ? "교체" : "장착", 28, Theme.Purple, () => OpenPicker(slotId, slotName, skillSlot, type), out _);
        }

        /// <summary>목록 줄 왼쪽 아이콘을 장착한 소환 아이템 그림으로 바꿔요.</summary>
        static void ReplaceRowIcon(RectTransform row, GachaItem item)
        {
            var frame = row.Find("IconFrame") as RectTransform;
            if (frame == null) return;
            var old = frame.Find("Icon");
            if (old != null) Destroy(old.gameObject);
            GachaIcon(frame, item);
        }

        /// <summary>소환 아이템 그림 (Art/Icons/Gacha/…).</summary>
        static Image GachaIcon(RectTransform frame, GachaItem item)
        {
            var rt = UIFactory.Rect("Icon", frame, Vector2.zero, Vector2.one, new Vector2(8, 10), new Vector2(-10, -8));
            var sprite = ArtLibrary.Icon(item.id);
            if (sprite == null && !string.IsNullOrEmpty(item.iconId)) sprite = ArtLibrary.Icon(item.iconId);
            if (sprite == null) return UIFactory.Icon(rt, item.iconColor);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        string pickerSlot, pickerSlotName;
        bool pickerSkill;
        GachaEquipType pickerType;

        /// <summary>
        /// 고르기 창: 이 영웅이 뽑은 장비(또는 스킬)를 등급 높은 순서로 보여 줘요. 누르면 그 칸에 장착.
        /// 뽑아도 자동으로 끼지 않아요. 여기서 직접 골라야 장착 효과가 붙어요.
        /// </summary>
        void OpenPicker(string slotId, string slotName, bool skillSlot, GachaEquipType slotType)
        {
            ClosePicker();
            pickerSlot = slotId; pickerSlotName = slotName; pickerSkill = skillSlot; pickerType = slotType;
            var gacha = game.Gacha;
            var table = gacha.TableForSlot(skillSlot);
            var h = Hero;
            var items = gacha.OwnedItems(table, h.id, skillSlot ? GachaEquipType.Any : slotType); // 투구 칸이면 투구만
            var current = gacha.Equipped(slotId);

            picker = UIFactory.Stretch("Picker", root);
            UIFactory.Panel(picker, Theme.Dim);
            var box = UIFactory.Rect("Box", picker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-470, -620), new Vector2(470, 620));
            UIFactory.RoundPanel(box, Theme.Parchment);
            Ribbon(UIFactory.Rect("Title", box, new Vector2(0.12f, 0.91f), new Vector2(0.88f, 0.985f), Vector2.zero, Vector2.zero),
                h.displayName + " · " + (!skillSlot && slotType != GachaEquipType.Any ? GachaEquipTypes.Name(slotType) : slotName) + " 칸", 40);
            string word = !skillSlot && slotType != GachaEquipType.Any ? GachaEquipTypes.Name(slotType)
                : table != null ? table.itemWord : (skillSlot ? "스킬" : "장비");
            UIFactory.Label(Area(box, 0.85f, 0.905f),
                current != null ? "지금 장착: " + current.displayName : "뽑은 " + word + " 중에서 골라 장착해요", 28, TextAnchor.MiddleCenter, InkSoft);

            var grid = Area(box, 0.13f, 0.845f);
            const int cols = 5;
            int cells = items.Count + 1; // 첫 칸은 "해제"
            int rows = Mathf.Max(4, Mathf.CeilToInt(cells / (float)cols));
            for (int n = 0; n < cells; n++)
            {
                int c = n % cols, r = n / cols;
                var cell = UIFactory.Rect("Cell" + n, grid, new Vector2(c / (float)cols, 1f - (r + 1) / (float)rows), new Vector2((c + 1) / (float)cols, 1f - r / (float)rows),
                    new Vector2(5, 5), new Vector2(-5, -5));
                if (n == 0) { PickerCell(cell, null, current == null, false, table); continue; }
                var item = items[n - 1];
                string at = gacha.SlotOf(item);
                PickerCell(cell, item, item == current, at != null && at != slotId, table);
            }
            if (items.Count == 0)
                UIFactory.Label(UIFactory.Rect("Empty", grid, new Vector2(0, 0.3f), new Vector2(1, 0.7f), Vector2.zero, Vector2.zero),
                    "아직 뽑은 " + h.displayName + " " + GachaManager.Josa(word, "이", "가") + " 없어요\n아래 소환 탭에서 뽑아 보세요", 30, TextAnchor.MiddleCenter, InkSoft);

            var close = UIFactory.Rect("Close", box, new Vector2(0.3f, 0.025f), new Vector2(0.7f, 0.1f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(close, "닫기", 40, Locked, ClosePicker, out _);
        }

        void PickerCell(RectTransform cell, GachaItem item, bool selected, bool elsewhere, GachaTable table)
        {
            var bg = UIFactory.RoundPanel(cell, selected ? Theme.Yellow : Theme.ParchmentDeep);
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => OnPick(item));

            var pic = UIFactory.Rect("Pic", cell, new Vector2(0.1f, 0.34f), new Vector2(0.9f, 0.95f), Vector2.zero, Vector2.zero);
            if (item == null)
            {
                UIFactory.TitleLabel(pic, "해제", 32, TextAnchor.MiddleCenter, Ink);
                UIFactory.Label(UIFactory.Rect("Name", cell, Vector2.zero, new Vector2(1, 0.34f), new Vector2(4, 4), new Vector2(-4, 0)),
                    "빈 칸으로", 20, TextAnchor.MiddleCenter, InkSoft);
                return;
            }
            GachaIcon(pic, item);
            int stars = game.Gacha.Stars(item);
            string grade = table != null ? table.Info(item.grade).label : "";
            int itemLevel = game.Gacha.ItemLevel(item);
            string tag = selected ? "장착 중" : elsewhere ? "다른 칸" : itemLevel > 0 ? "Lv." + itemLevel + " ★" + stars : new string('★', stars);
            var label = UIFactory.Label(UIFactory.Rect("Name", cell, Vector2.zero, new Vector2(1, 0.34f), new Vector2(4, 4), new Vector2(-4, 0)),
                "<size=18>" + grade + " " + tag + "</size>\n" + item.displayName, 19, TextAnchor.MiddleCenter, Ink);
            label.supportRichText = true;
        }

        void OnPick(GachaItem item)
        {
            string reason = game.Gacha.Equip(pickerSlot, Hero.id, pickerSkill, pickerType, item);
            if (reason != null) { game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f)); return; }
            game.UI.Toast(item != null ? item.displayName + " 장착!" : pickerSlotName + " 칸을 비웠어요", Theme.Gold);
            ClosePicker();
        }

        void ClosePicker()
        {
            if (picker != null) Destroy(picker.gameObject);
            picker = null;
        }

        // 성장: 영웅 레벨업 / 성급 / 파티 무기 돌파 (월·수·목 요일 던전 재료를 써요)
        void BuildGrowth()
        {
            var h = Hero;
            var growth = game.Growth;
            var t = growth.Table;
            var scroll = ScrollList(content, 3, GrowthRowHeight);

            // 1) 영웅 레벨
            int level = growth.Level(h), cap = growth.LevelCap(h);
            var row = GrowthRow(scroll, 0, HeroGrowthTable.ExpPotionId, new Color(0.45f, 0.85f, 1f));
            GrowthTitle(row, "레벨  Lv." + level + " <size=24>/ " + cap + "</size>");
            GrowthStat(row, "공격력·체력 +" + Pct((t.LevelMultiplier(level) - 1) * 100)
                            + (level < cap ? "\n<color=#8a7a6a>레벨마다 +" + Pct(t.percentPerLevel) + "</color>"
                               : level < t.maxLevel ? "\n<color=#b0563a>별을 올리면 Lv." + t.LevelCap(growth.Stars(h) + 1) + " 까지</color>" : ""));
            if (growth.IsMaxLevel(h)) GrowthButton(row, 0.6f, 1f, "최고 레벨", false, null);
            else
            {
                bool ok = growth.CheckLevelUp(h) == null;
                GrowthButton(row, 0.47f, 0.8f, "레벨업\n<size=22>물약 " + t.PotionCost(level) + " · " + NumberFormat.Short(t.GoldCost(level)) + " 골드</size>",
                    ok, () => growth.LevelUp(h, 1));
                GrowthButton(row, 0.81f, 1f, "x10", ok, () => growth.LevelUp(h, 10));
            }

            // 2) 성급 (별)
            int stars = growth.Stars(h);
            row = GrowthRow(scroll, 1, HeroGrowthTable.StarShardId, new Color(0.55f, 1f, 0.55f));
            GrowthTitle(row, "성급  <color=#e0a020>" + HeroGrowthManager.StarText(stars, t.MaxStars) + "</color>");
            GrowthStat(row, "공격력·체력 +" + Pct(stars * t.percentPerStar) + " · 최고 Lv." + cap
                            + (stars < t.MaxStars ? "\n<color=#8a7a6a>별마다 +" + Pct(t.percentPerStar) + " · 최고 레벨 +" + t.levelCapPerStar + "</color>" : ""));
            if (growth.IsMaxStars(h)) GrowthButton(row, 0.6f, 1f, "최고 성급", false, null);
            else GrowthButton(row, 0.6f, 1f, "승급\n<size=22>성급 재료 " + t.StarCost(stars) + "</size>",
                growth.CheckStarUp(h) == null, () => growth.StarUp(h));

            // 3) 파티 무기 돌파 (모든 영웅 공용)
            int bt = growth.Breakthrough;
            row = GrowthRow(scroll, 2, HeroGrowthTable.BreakthroughOreId, new Color(1f, 0.55f, 0.25f));
            GrowthTitle(row, "무기 돌파  " + bt + "단계 <size=22>(파티 공용)</size>");
            GrowthStat(row, "파티 공격력·체력 +" + Pct((t.BreakthroughMultiplier(bt) - 1) * 100) + " · 무기 최대 +" + game.WeaponMaxLevel
                            + (growth.IsMaxBreakthrough ? "" : "\n<color=#8a7a6a>돌파마다 +" + Pct(t.percentPerStep) + " · 최대 강화 +" + t.weaponCapPerStep + "</color>"));
            if (growth.IsMaxBreakthrough) GrowthButton(row, 0.6f, 1f, "최고 돌파", false, null);
            else
            {
                int next = bt + 1;
                GrowthButton(row, 0.6f, 1f, "돌파\n<size=22>무기 +" + t.BreakthroughWeaponLevel(next) + " · 돌파 재료 " + t.BreakthroughOreCost(next) + "</size>",
                    growth.CheckBreakthrough() == null, () => growth.DoBreakthrough());
            }
        }

        const float GrowthRowHeight = 128f;

        static RectTransform GrowthRow(RectTransform scroll, int index, string iconId, Color color)
        {
            var row = UIFactory.Rect("Growth" + index, scroll, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(index + 1) * GrowthRowHeight + 4), new Vector2(0, -index * GrowthRowHeight - 4));
            UIFactory.RoundPanel(row, Theme.ParchmentDeep);
            RowIcon(row, iconId, color);
            return row;
        }

        static void GrowthTitle(RectTransform row, string text)
        {
            var label = UIFactory.TitleLabel(UIFactory.Rect("Name", row, new Vector2(0, 0.52f), new Vector2(0.47f, 1), new Vector2(110, 0), new Vector2(0, -4)),
                text, 28, TextAnchor.MiddleLeft, Ink);
            label.supportRichText = true;
        }

        static void GrowthStat(RectTransform row, string text)
        {
            var stat = UIFactory.Label(UIFactory.Rect("Stat", row, new Vector2(0, 0.04f), new Vector2(0.47f, 0.54f), new Vector2(110, 0), Vector2.zero),
                text, 20, TextAnchor.MiddleLeft, InkSoft);
            stat.supportRichText = true;
        }

        static void GrowthButton(RectTransform row, float xMin, float xMax, string label, bool ready, UnityEngine.Events.UnityAction onClick)
        {
            var rt = UIFactory.Rect("Button", row, new Vector2(xMin, 0.08f), new Vector2(xMax, 0.92f), new Vector2(4, 0), new Vector2(-10, 0));
            var button = UIFactory.CreateButton(rt, label, 30, ready ? Ready : Locked, onClick ?? (() => { }), out var text);
            text.supportRichText = true;
            if (onClick == null) button.interactable = false;
        }

        static string Pct(double v) => v.ToString("0.#") + "%";

        const float GearRowHeight = 104f;


        /// <summary>위아래로 미는 목록. 돌려준 RectTransform 안에 줄을 위에서부터 놓아요.</summary>
        float scrollY;

        RectTransform ScrollList(RectTransform parent, int rows, float rowHeight)
        {
            var viewport = UIFactory.Stretch("Viewport", parent);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // 빈 곳을 잡아도 밀리도록
            var inner = UIFactory.Rect("List", viewport, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            inner.pivot = new Vector2(0.5f, 1f);
            inner.sizeDelta = new Vector2(0, rows * rowHeight);
            float maxY = Mathf.Max(0f, rows * rowHeight - (parent.rect.height > 0 ? parent.rect.height : 0f));
            inner.anchoredPosition = new Vector2(0, Mathf.Clamp(scrollY, 0f, maxY));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = inner;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return inner;
        }

        static string StatLine(double atk, double hp)
        {
            var parts = new List<string>();
            if (atk > 0) parts.Add("공격력 +" + atk.ToString("0.#") + "%");
            if (hp > 0) parts.Add("체력 +" + hp.ToString("0.#") + "%");
            return parts.Count == 0 ? "효과 없음" : string.Join(" · ", parts);
        }

        static Image RowIcon(RectTransform row, string id, Color fallback, float size = 90)
        {
            var frame = UIFactory.Rect("IconFrame", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -size / 2), new Vector2(12 + size, size / 2));
            UIFactory.RoundPanel(frame, Theme.Parchment).raycastTarget = false;
            return IconImage(frame, id, fallback);
        }

        static void SmallButton(RectTransform parent, float xMin, float xMax, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var rt = UIFactory.Rect(label, parent, new Vector2(xMin, 0), new Vector2(xMax, 1), new Vector2(4, 0), new Vector2(-4, 0));
            UIFactory.CreateButton(rt, label, 32, color, onClick, out _);
        }
    }
}
