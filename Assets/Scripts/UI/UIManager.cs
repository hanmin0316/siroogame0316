using System;
using IdleGacha.Content;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 화면 UI 전체. 위: 재화/스테이지, 가운데: 전투, 아래: 무기 강화 + 컨텐츠 탭.
    /// 기준 해상도 1080x1920 (세로).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        GameManager game;

        Text goldText, diamondText, stageText, waveText;
        Text devNameText; // 개발용 빌드에서만: 개발자용 챕터·스테이지 이름
        // 왼쪽 위 프로필 칸
        Text nicknameText, levelText, expText, powerText;
        RectTransform expFill;
        Image avatarImage;
        Sprite avatarSprite;
        NicknamePopup nicknamePopup;
        Text weaponTitle, weaponStats, upgradeLabel, idleText;
        Button upgradeButton;
        Image upgradeImage;
        Text toastText;
        float toastTimer;
        RectTransform canvasRoot;
        DailyDungeonPopup dailyPopup;
        WeekendDungeonPopup weekendPopup;
        RaidPopup raidPopup;
        ShopPopup shopPopup;
        EquipmentPopup equipmentPopup;
        GachaPopup gachaPopup;
        Text speedLabel;
        Image speedImage;
        SettingsPopup settingsPopup;
        QuestPopup questPopup;
        GameObject attendanceDot, questDot;
        float questDotTimer;
        bool raidHudActive;

        static readonly Color Gold = Theme.Gold;
        static readonly Color UpgradeReady = Theme.ComicRed;
        static readonly Color UpgradeLocked = Theme.Locked;

        public void Init(GameManager owner)
        {
            game = owner;
            BuildCanvas();
            BuildTopBar();
            BuildBottomPanel();
            BuildSettingsButton();
            BuildSpeedButton();
            BuildQuestButtons();
            BuildToast();

            game.Changed += Refresh;
            game.Battle.WaveStarted += OnWaveStarted;
            game.Battle.BattleEnded += OnBattleEnded;
            Refresh();
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.Changed -= Refresh;
            if (game.Battle != null)
            {
                game.Battle.WaveStarted -= OnWaveStarted;
                game.Battle.BattleEnded -= OnBattleEnded;
            }
        }

        void Update()
        {
            UpdateRaidHud();
            UpdateQuestDots();
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                var c = toastText.color;
                c.a = Mathf.Clamp01(toastTimer / 0.4f);
                toastText.color = c;
            }
        }

        /// <summary>레이드 중에는 위쪽 글자에 남은 시간과 지금까지 준 피해량을 보여 줘요.</summary>
        void UpdateRaidHud()
        {
            if (game == null || waveText == null) return;
            if (game.Raid.IsInRaid && game.Battle.HasTimeLimit)
            {
                raidHudActive = true;
                double damage = game.Battle.DamageDealt;
                int tier = game.Raid.Raid.TierFor(damage);
                waveText.supportRichText = true;
                waveText.text = "레이드  남은 <color=#ffd84d>" + Mathf.CeilToInt(game.Battle.TimeLeft) + "초</color>"
                                + "  ·  피해량 " + NumberFormat.Short(damage) + " (" + (tier > 0 ? tier + "단계" : "단계 전") + ")";
            }
            else if (raidHudActive)
            {
                raidHudActive = false;
                waveText.text = "";
            }
        }

        // ---------- 만들기 ----------

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot = (RectTransform)go.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(transform, false);
                // 새 Input System 패키지를 쓰는 프로젝트면 그 모듈을, 아니면 기본 모듈을 붙입니다.
                var inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSystemModule != null) es.AddComponent(inputSystemModule);
                else es.AddComponent<StandaloneInputModule>();
            }
        }

        const float TopBarHeight = 260f;

        /// <summary>
        /// 위쪽 바. 왼쪽: 프로필 칸 (프로필 그림 + 레벨, 닉네임, 경험치 바, 전투력).
        /// 오른쪽: 골드, 다이아. 바 아래: 스테이지, 웨이브.
        /// </summary>
        void BuildTopBar()
        {
            var bar = UIFactory.Rect("TopBar", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -TopBarHeight), Vector2.zero);
            UIFactory.Panel(bar, Theme.Mint);
            UIFactory.Halftone(bar, 0.1f);
            UIFactory.Panel(UIFactory.Rect("Line", bar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 8)), Theme.Outline);

            BuildProfile(bar);
            goldText = CurrencyPill(bar, "Gold", new Vector2(0.57f, 0.5f), new Vector2(1f, 1f), new Vector2(6, 6), new Vector2(-24, -18), Theme.Gold, false);
            diamondText = CurrencyPill(bar, "Diamond", new Vector2(0.57f, 0f), new Vector2(1f, 0.5f), new Vector2(6, 24), new Vector2(-24, -6), Theme.Diamond, true);

            stageText = UIFactory.TitleLabel(UIFactory.Rect("Stage", canvasRoot, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(30, -TopBarHeight - 62), new Vector2(-30, -TopBarHeight - 6)),
                "", 38, TextAnchor.MiddleCenter, Color.white);
            waveText = UIFactory.TitleLabel(UIFactory.Rect("Wave", canvasRoot, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(0, -TopBarHeight - 140), new Vector2(0, -TopBarHeight - 62)),
                "", 46, TextAnchor.MiddleCenter, Color.white);

            // 개발자용 챕터·스테이지 이름 (정식 빌드에서는 만들지 않아요)
            if (Debug.isDebugBuild)
            {
                devNameText = UIFactory.Label(UIFactory.Rect("DevStageName", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -TopBarHeight - 188), new Vector2(0, -TopBarHeight - 140)),
                    "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));
            }
        }

        /// <summary>왼쪽 위 프로필 칸. 누르면 자세한 숫자가 나와요.</summary>
        void BuildProfile(RectTransform bar)
        {
            var card = UIFactory.Rect("Profile", bar, Vector2.zero, new Vector2(0.57f, 1f), new Vector2(20, 22), new Vector2(-8, -16));
            var cardImage = UIFactory.RoundPanel(card, Theme.Cream);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = cardImage;
            button.onClick.AddListener(OnProfileClicked);

            // 프로필 그림: 동그란 틀 안에 주인공 (고른 의상이 바로 보여요)
            var frame = UIFactory.Rect("Avatar", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, -96), new Vector2(206, 96));
            var frameImage = UIFactory.Panel(frame, Theme.Sky);
            frameImage.sprite = SpriteFactory.OutlinedCircle;
            frameImage.preserveAspect = true;
            frameImage.raycastTarget = false;
            var mask = UIFactory.Rect("Mask", frame, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            var maskImage = UIFactory.Panel(mask, Color.white);
            maskImage.sprite = SpriteFactory.Circle;
            maskImage.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            maskImage.color = Theme.MintLight;
            // 머리와 윗몸이 동그라미 안에 크게 보이도록 그림을 키우고 아래로 내려요
            var art = UIFactory.Rect("Art", mask, new Vector2(-0.3f, -0.55f), new Vector2(1.3f, 1.08f), Vector2.zero, Vector2.zero);
            avatarImage = art.gameObject.AddComponent<Image>();
            avatarImage.preserveAspect = true;
            avatarImage.raycastTarget = false;

            // 레벨 배지 (그림 아래)
            var badge = UIFactory.Rect("Level", frame, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-78, -16), new Vector2(78, 38));
            var badgeImage = UIFactory.Panel(badge, Theme.ComicRed);
            badgeImage.sprite = SpriteFactory.ComicButton;
            badgeImage.type = Image.Type.Sliced;
            badgeImage.raycastTarget = false;
            levelText = UIFactory.TitleLabel(UIFactory.Rect("Text", badge, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-6, 0)),
                "", 30, TextAnchor.MiddleCenter, Color.white);

            // 오른쪽: 닉네임 / 경험치 바 / 전투력
            const float left = 222f;
            nicknameText = UIFactory.TitleLabel(UIFactory.Rect("Nickname", card, new Vector2(0, 0.64f), new Vector2(1, 1), new Vector2(left, 0), new Vector2(-16, -8)),
                "", 42, TextAnchor.MiddleLeft, Theme.Outline);
            nicknameText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var expBar = UIFactory.Rect("Exp", card, new Vector2(0, 0.38f), new Vector2(1, 0.62f), new Vector2(left, 0), new Vector2(-22, 0));
            var expBg = UIFactory.Panel(expBar, Theme.Outline);
            expBg.sprite = SpriteFactory.RoundedPanel;
            expBg.type = Image.Type.Sliced;
            expBg.raycastTarget = false;
            expFill = UIFactory.Rect("Fill", expBar, Vector2.zero, new Vector2(0f, 1f), new Vector2(5, 5), new Vector2(-5, -5));
            var fillImage = UIFactory.Panel(expFill, Theme.StarYellow);
            fillImage.sprite = SpriteFactory.RoundedPanel;
            fillImage.type = Image.Type.Sliced;
            fillImage.raycastTarget = false;
            expText = UIFactory.Label(UIFactory.Rect("Text", expBar, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0)),
                "", 24, TextAnchor.MiddleCenter, Color.white);

            powerText = UIFactory.TitleLabel(UIFactory.Rect("Power", card, Vector2.zero, new Vector2(1, 0.36f), new Vector2(left, 8), new Vector2(-16, 0)),
                "", 34, TextAnchor.MiddleLeft, Theme.ComicRed);
            powerText.supportRichText = true;
        }

        void RefreshProfile()
        {
            var save = game.Save;
            nicknameText.text = string.IsNullOrEmpty(save.nickname) ? "닉네임 없음" : save.nickname;
            levelText.text = "Lv." + save.accountLevel;

            bool max = save.accountLevel >= AccountLevel.MaxLevel;
            double need = game.AccountExpToNext;
            float ratio = max ? 1f : Mathf.Clamp01((float)(save.accountExp / need));
            expFill.anchorMax = new Vector2(ratio, 1f);
            expFill.gameObject.SetActive(ratio > 0.001f);
            expText.text = max ? "MAX" : "EXP " + (ratio * 100f).ToString("0.0") + "%";

            powerText.text = "<color=#2b1d2e>전투력</color> " + NumberFormat.Short(game.Equipment.PartyPower());

            // 프로필 그림: 파티 첫 번째 영웅 (주인공). 의상을 바꾸면 같이 바뀌어요
            if (game.Config.party.Count > 0)
            {
                var hero = game.Config.party[0];
                var portrait = ArtLibrary.Portrait(hero.id);
                var sprite = portrait != null ? portrait : ArtLibrary.Thumbnail(game.Equipment.HeroArt(hero));
                if (sprite != avatarSprite)
                {
                    avatarSprite = sprite;
                    avatarImage.sprite = sprite;
                }
                avatarImage.color = sprite == null ? Color.clear : portrait != null ? Color.white : game.Equipment.HeroTint(hero);
            }
        }

        void OnProfileClicked()
        {
            var save = game.Save;
            string exp = save.accountLevel >= AccountLevel.MaxLevel
                ? "최고 레벨"
                : "경험치 " + NumberFormat.Short(save.accountExp) + " / " + NumberFormat.Short(game.AccountExpToNext);
            Toast((string.IsNullOrEmpty(save.nickname) ? "" : save.nickname + "  ") + "Lv." + save.accountLevel + "  ·  " + exp
                  + "\n파티 전투력 " + game.Equipment.PartyPower().ToString("N0"), Color.white);
        }

        /// <summary>재화 표시: 크림색 둥근 알약 + 왼쪽 아이콘 + 숫자.</summary>
        Text CurrencyPill(RectTransform bar, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color iconColor, bool gem)
        {
            var pill = UIFactory.Rect(name, bar, anchorMin, anchorMax, offsetMin, offsetMax);
            UIFactory.RoundPanel(pill, Theme.Cream);
            var icon = UIFactory.Rect("Icon", pill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -30), new Vector2(72, 30));
            if (gem)
            {
                // 다이아: 둥근 네모를 45도 돌려 보석 모양으로
                var img = UIFactory.RoundPanel(icon, iconColor);
                img.raycastTarget = false;
                icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
                icon.localScale = Vector3.one * 0.75f;
            }
            else
            {
                UIFactory.Icon(icon, iconColor);
            }
            var text = UIFactory.TitleLabel(UIFactory.Rect("Text", pill, Vector2.zero, Vector2.one, new Vector2(84, 4), new Vector2(-14, 0)),
                "", 40, TextAnchor.MiddleLeft, Theme.Outline);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = 40;
            return text;
        }

        void BuildBottomPanel()
        {
            var panel = UIFactory.Rect("BottomPanel", canvasRoot, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 660));
            UIFactory.Panel(panel, Theme.Cream);
            UIFactory.Halftone(panel, 0.06f);
            UIFactory.Panel(UIFactory.Rect("Line", panel, new Vector2(0, 1), Vector2.one, new Vector2(0, -8), Vector2.zero), Theme.Outline);

            // 무기 강화 영역: 위는 무기 카드, 아래는 강화 버튼
            var weapon = UIFactory.Rect("Weapon", panel, Vector2.zero, Vector2.one, new Vector2(36, 200), new Vector2(-36, -34));
            var card = UIFactory.Rect("Card", weapon, new Vector2(0, 0.5f), Vector2.one, Vector2.zero, Vector2.zero);
            // 코믹 팝 카드: 주황 바탕, 살짝 기울임, 별·집중선 장식, 흰 글자
            UIFactory.RoundPanel(card, Theme.ComicOrange);
            card.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            UIFactory.ComicDecor(card);
            weaponTitle = UIFactory.TitleLabel(UIFactory.Rect("Title", card, new Vector2(0, 0.6f), Vector2.one, new Vector2(34, 0), new Vector2(-40, -12)),
                "", 56, TextAnchor.MiddleLeft, Color.white);
            weaponStats = UIFactory.Label(UIFactory.Rect("Stats", card, new Vector2(0, 0.33f), new Vector2(1, 0.6f), new Vector2(34, 0), new Vector2(-40, 0)),
                "", 36, TextAnchor.MiddleLeft, Color.white);
            idleText = UIFactory.Label(UIFactory.Rect("Idle", card, new Vector2(0, 0.06f), new Vector2(1, 0.33f), new Vector2(34, 6), new Vector2(-40, 0)),
                "", 32, TextAnchor.MiddleLeft, Theme.CreamDeep);
            // 강화 확률 공개 버튼 (강화형 확률 아이템 공개 의무)
            UIFactory.CreateButton(UIFactory.Rect("RateInfo", card, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-200, -96), new Vector2(-24, -16)),
                "확률", 36, Theme.ComicRed, ShowUpgradeRates, out _);
            upgradeButton = UIFactory.CreateButton(UIFactory.Rect("Upgrade", weapon, new Vector2(0, 0), new Vector2(1, 0.45f), Vector2.zero, new Vector2(0, -6)),
                "", 46, UpgradeReady, OnUpgradeClicked, out upgradeLabel);
            upgradeImage = upgradeButton.GetComponent<Image>();

            // 컨텐츠 탭 7개 (두 번째는 장비, 세 번째는 소환, 마지막은 상점)
            var tabs = UIFactory.Rect("Tabs", panel, Vector2.zero, new Vector2(1, 0), new Vector2(16, 20), new Vector2(-16, 180));
            string[] names = { "사냥", "장비", "소환", "요일 던전", "주말 던전", "레이드", "상점" };
            float w = 1f / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var rt = UIFactory.Rect("Tab" + i, tabs, new Vector2(i * w, 0), new Vector2((i + 1) * w, 1), new Vector2(6, 0), new Vector2(-6, 0));
                if (i == 1)
                {
                    // 장비 탭: 분홍색 (다른 탭 색은 Theme.TabColor 순서를 그대로 써요)
                    UIFactory.CreateButton(rt, names[i], 32, Theme.Pink, () => OnTabClicked(index), out _);
                    rt.localRotation = Quaternion.Euler(0f, 0f, -3f);
                }
                else if (i == 2)
                {
                    // 소환 탭: 빨간색 (눈에 띄게)
                    UIFactory.CreateButton(rt, names[i], 32, Theme.ComicRed, () => OnTabClicked(index), out _);
                    rt.localRotation = Quaternion.Euler(0f, 0f, 3f);
                }
                else UIFactory.TabButton(rt, names[i], i == 0 ? 0 : i - 2, 32, () => OnTabClicked(index));
            }

            BuildCollapseToggle(panel, weapon);
        }

        // ---------- 무기 강화 영역 열고 닫기 ----------

        const string WeaponOpenKey = "ui.weaponPanelOpen";
        const float PanelOpenHeight = 660f;   // 열었을 때 아래 패널 높이
        const float PanelClosedHeight = 210f; // 닫았을 때 (탭만 보여요)
        RectTransform bottomPanel;
        RectTransform weaponArea;
        Text collapseLabel;
        bool weaponOpen = true;

        /// <summary>아래 패널 위쪽 가운데에 "강화 닫기/열기" 버튼. 상태는 다음에 켜도 기억해요.</summary>
        void BuildCollapseToggle(RectTransform panel, RectTransform weapon)
        {
            bottomPanel = panel;
            weaponArea = weapon;
            var rt = UIFactory.Rect("CollapseToggle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-130f, -6f), new Vector2(130f, 72f));
            UIFactory.CreateButton(rt, "", 34, Theme.Mint, ToggleWeaponPanel, out collapseLabel);
            weaponOpen = PlayerPrefs.GetInt(WeaponOpenKey, 1) == 1;
            ApplyWeaponPanel();
        }

        void ToggleWeaponPanel()
        {
            weaponOpen = !weaponOpen;
            PlayerPrefs.SetInt(WeaponOpenKey, weaponOpen ? 1 : 0);
            PlayerPrefs.Save();
            ApplyWeaponPanel();
        }

        void ApplyWeaponPanel()
        {
            weaponArea.gameObject.SetActive(weaponOpen);
            bottomPanel.offsetMax = new Vector2(bottomPanel.offsetMax.x, weaponOpen ? PanelOpenHeight : PanelClosedHeight);
            collapseLabel.text = weaponOpen ? "강화 닫기" : "강화 열기";
        }

        /// <summary>전투 화면 오른쪽 위의 설정 버튼. 소리 크기, 푸시 알림, 공지사항, 쿠폰 등록 등이 여기 있어요.</summary>
        void BuildSettingsButton()
        {
            var rt = UIFactory.Rect("Settings", canvasRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -500), new Vector2(-30, -410));
            UIFactory.CreateButton(rt, Loc.T("settings.button"), 38, Theme.Blue, OpenSettings, out _);
        }

        /// <summary>설정 버튼 바로 아래의 배속 버튼. 누를 때마다 1배속 ↔ 2배속.</summary>
        void BuildSpeedButton()
        {
            var rt = UIFactory.Rect("Speed", canvasRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -605), new Vector2(-30, -515));
            var button = UIFactory.CreateButton(rt, "", 34, Theme.Mint, OnSpeedClicked, out speedLabel);
            speedImage = button.GetComponent<Image>();
        }

        /// <summary>
        /// 전투 화면 왼쪽 위의 출석·퀘스트 버튼 (오른쪽 위 설정·배속 버튼과 마주 보게).
        /// 받을 보상이 있으면 버튼 모서리에 빨간 점이 떠요.
        /// </summary>
        void BuildQuestButtons()
        {
            var a = UIFactory.Rect("Attendance", canvasRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -500), new Vector2(250, -410));
            UIFactory.CreateButton(a, "출석", 38, Theme.Pink, () => OpenQuests(QuestPopup.Tab.Attendance), out _);
            attendanceDot = RedDot(a);

            var q = UIFactory.Rect("Quest", canvasRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -605), new Vector2(250, -515));
            UIFactory.CreateButton(q, "퀘스트", 38, Theme.Purple, () => OpenQuests(QuestPopup.Tab.Daily), out _);
            questDot = RedDot(q);
        }

        static GameObject RedDot(RectTransform parent)
        {
            var rt = UIFactory.Rect("Dot", parent, Vector2.one, Vector2.one, new Vector2(-34, -30), new Vector2(10, 14));
            var img = UIFactory.Panel(rt, Theme.ComicRed);
            img.sprite = SpriteFactory.OutlinedCircle;
            img.preserveAspect = true;
            img.raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Mark", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "!", 28, TextAnchor.MiddleCenter, Color.white);
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        /// <summary>빨간 점은 0.5초에 한 번만 확인해요 (몬스터를 잡을 때마다 계산하지 않도록).</summary>
        void UpdateQuestDots()
        {
            if (game == null || game.Quests == null || attendanceDot == null) return;
            questDotTimer -= Time.unscaledDeltaTime;
            if (questDotTimer > 0f) return;
            questDotTimer = 0.5f;
            attendanceDot.SetActive(game.Quests.CanClaimAttendance);
            questDot.SetActive(game.Quests.HasAnyClaimable);
        }

        /// <summary>출석·퀘스트 창 열기. 출석 버튼이어도 오늘 출석을 이미 받았으면 그대로 출석부를 보여 줘요.</summary>
        public void OpenQuests(QuestPopup.Tab tab)
        {
            ClosePopups();
            questPopup = QuestPopup.Open(game, canvasRoot, tab);
        }

        public void OpenSettings()
        {
            ClosePopups();
            settingsPopup = SettingsPopup.Open(game, canvasRoot);
        }

        void BuildToast()
        {
            var rt = UIFactory.Rect("Toast", canvasRoot, new Vector2(0, 0.36f), new Vector2(1, 0.36f), new Vector2(40, -60), new Vector2(-40, 60));
            toastText = UIFactory.TitleLabel(rt, "", 54, TextAnchor.MiddleCenter, Color.white);
            toastText.color = new Color(1, 1, 1, 0);
        }

        // ---------- 갱신 ----------

        void Refresh()
        {
            var save = game.Save;
            var config = game.Config;
            goldText.text = "골드 " + NumberFormat.Short(save.gold);
            diamondText.text = "다이아 " + NumberFormat.Short(save.diamonds);
            stageText.text = "스테이지 " + config.stageTable.StageLabel(save.stage)
                             + "   (최고 " + config.stageTable.StageLabel(save.bestStage) + ")";
            RefreshProfile();

            float fast = Mathf.Max(1f, config.fastBattleSpeed);
            if (!game.HasBattleSpeed)
            {
                // 이용권이 없으면 회색 '잠김' 버튼. 누르면 상점 패키지 탭으로 안내해요
                speedLabel.text = fast.ToString("0.#") + "배속 잠김";
                speedImage.color = Theme.Locked;
            }
            else
            {
                speedLabel.text = game.IsFastSpeed ? fast.ToString("0.#") + "배속" : "1배속";
                speedImage.color = game.IsFastSpeed ? Theme.Orange : Theme.Mint;
            }

            weaponTitle.text = config.weapon.displayName + "  +" + save.weaponLevel;
            weaponStats.text = "파티 공격력 x" + game.WeaponAttackMultiplier.ToString("0.00")
                               + "   체력 x" + game.WeaponHpMultiplier.ToString("0.00");
            idleText.text = "방치 수익: 초당 약 " + NumberFormat.Short(game.IdleGoldPerSecond()) + " 골드 (최대 "
                            + config.offlineMaxHours.ToString("0") + "시간)";

            if (game.IsWeaponMaxLevel)
            {
                upgradeLabel.text = "최대 강화 달성!";
                upgradeImage.color = UpgradeLocked;
                upgradeButton.interactable = false;
            }
            else
            {
                double cost = game.UpgradeCost;
                float rate = game.UpgradeSuccessRate;
                float bonus = rate - game.UpgradeBaseSuccessRate;
                string rateText = "성공 " + Percent(rate) + (bonus > 0.0001f ? " (보정 +" + Percent(bonus) + ")" : "");
                upgradeLabel.text = "무기 강화\n" + NumberFormat.Short(cost) + " 골드  ·  " + rateText;
                upgradeImage.color = save.gold >= cost ? UpgradeReady : UpgradeLocked;
                upgradeButton.interactable = true;
            }
        }

        void OnWaveStarted(string title, int wave, int total, bool boss)
        {
            waveText.text = boss
                ? title + "   <color=#ff8a96>보스 등장!</color>"
                : title + "   웨이브 " + wave + "/" + (total - 1);
            waveText.supportRichText = true;
            if (boss) Toast("보스 등장!", Theme.Pink);

            if (devNameText != null)
            {
                var table = game.Config.stageTable;
                devNameText.text = table.showDevNames && game.Battle.Content is StageContent sc
                    ? "[개발] " + table.DevName(sc.Stage)
                    : "";
            }
        }

        void OnBattleEnded(bool victory)
        {
            // 던전(요일/주말/레이드)은 보상 토스트를 따로 띄워요
            if (victory && !game.IsInDungeon) Toast("스테이지 클리어!", new Color(0.5f, 1f, 0.6f));
        }

        // ---------- 버튼 ----------

        void OnUpgradeClicked()
        {
            switch (game.TryUpgradeWeapon())
            {
                case UpgradeResult.Success:
                    Toast("강화 성공! +" + game.Save.weaponLevel, new Color(1f, 0.85f, 0.3f));
                    break;
                case UpgradeResult.Fail:
                    Toast("강화 실패... 다음 성공 확률 " + Percent(game.UpgradeSuccessRate) + " 로 올라가요", new Color(0.7f, 0.7f, 0.8f));
                    break;
                case UpgradeResult.NotEnoughGold:
                    Toast("골드가 부족해요", new Color(1f, 0.5f, 0.5f));
                    break;
                case UpgradeResult.MaxLevel:
                    Toast("이미 최대 강화예요", Color.white);
                    break;
            }
        }

        void OnSpeedClicked()
        {
            if (!game.HasBattleSpeed)
            {
                ClosePopups();
                shopPopup = ShopPopup.Open(game, canvasRoot, ShopCategory.Package);
                Toast("2배속은 상점의 '2배속 영구 이용권'(5,900원)으로 쓸 수 있어요", Color.white);
                return;
            }
            game.SetFastSpeed(!game.IsFastSpeed);
            Toast(game.IsFastSpeed ? "전투 " + speedLabel.text + " 켜짐" : "보통 속도로 돌아왔어요", Color.white);
        }

        void OnTabClicked(int index)
        {
            switch (index)
            {
                case 0:
                    if (game.IsInDungeon)
                    {
                        if (game.LeaveDungeon()) Toast("던전에서 나와 사냥으로 돌아왔어요 (입장 횟수는 그대로)", Color.white);
                    }
                    else Toast("기본 사냥 진행 중", Color.white);
                    break;
                case 1:
                    ClosePopups();
                    equipmentPopup = EquipmentPopup.Open(game, canvasRoot);
                    break;
                case 2:
                    ClosePopups();
                    gachaPopup = GachaPopup.Open(game, canvasRoot);
                    break;
                case 3:
                    ClosePopups();
                    dailyPopup = DailyDungeonPopup.Open(game, canvasRoot);
                    break;
                case 4:
                    ClosePopups();
                    weekendPopup = WeekendDungeonPopup.Open(game, canvasRoot);
                    break;
                case 5:
                    ClosePopups();
                    raidPopup = RaidPopup.Open(game, canvasRoot);
                    break;
                case 6:
                    ClosePopups();
                    shopPopup = ShopPopup.Open(game, canvasRoot);
                    break;
            }
        }

        void ClosePopups()
        {
            if (dailyPopup != null) Destroy(dailyPopup.gameObject);
            if (weekendPopup != null) Destroy(weekendPopup.gameObject);
            if (raidPopup != null) Destroy(raidPopup.gameObject);
            if (shopPopup != null) Destroy(shopPopup.gameObject);
            if (equipmentPopup != null) Destroy(equipmentPopup.gameObject);
            if (gachaPopup != null) Destroy(gachaPopup.gameObject);
            if (upgradeRatePopup != null) Destroy(upgradeRatePopup.gameObject);
            if (settingsPopup != null) settingsPopup.Close();
            if (questPopup != null) Destroy(questPopup.gameObject);
        }

        // ---------- 닉네임 ----------

        /// <summary>닉네임 정하기 창 (처음 시작할 때). 닉네임을 정하기 전에는 닫을 수 없어요.</summary>
        public void ShowNicknameSetup()
        {
            if (nicknamePopup != null) return;
            ClosePopups();
            nicknamePopup = NicknamePopup.Open(game, canvasRoot);
        }

        // ---------- 무기 강화 확률 공개 ----------

        RectTransform upgradeRatePopup;

        static string Percent(float rate) => (rate * 100f).ToString("0.##") + "%";

        /// <summary>
        /// 무기 강화 확률표. WeaponData 숫자에서 바로 그려서 데이터와 공개 확률이 항상 같아요.
        /// (한국 '강화형 확률 아이템' 공개 의무: 단계별 성공 확률 + 실패 보정 규칙)
        /// </summary>
        void ShowUpgradeRates()
        {
            if (upgradeRatePopup != null) Destroy(upgradeRatePopup.gameObject);
            var w = game.Config.weapon;
            int level = game.Save.weaponLevel;

            var dim = UIFactory.Stretch("UpgradeRatePopup", canvasRoot);
            upgradeRatePopup = dim;
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-500, -820), new Vector2(500, 820));
            UIFactory.RoundPanel(box, Theme.PopupBox);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -130), new Vector2(-30, -20)),
                "무기 강화 확률", 56, TextAnchor.MiddleCenter, Color.white);

            // 규칙 (독립 시행이 아닌 실패 보정 규칙도 공개해야 해요)
            var rules = new System.Text.StringBuilder();
            rules.Append("· 강화 1회마다 골드를 쓰고, 아래 확률로 +1 단계가 올라요.\n");
            rules.Append("· 실패하면 단계는 그대로이고 쓴 골드만 사라져요.\n");
            if (w.failBonusPerFail > 0f)
            {
                rules.Append("· <color=#ffd84d>실패 보정</color>: 실패할 때마다 다음 시도 성공 확률이 <color=#ffd84d>+")
                     .Append(Percent(w.failBonusPerFail)).Append("</color> 올라가요 (최대 100%). 성공하면 처음 확률로 돌아가요.\n");
            }
            float now = game.UpgradeSuccessRate, baseNow = game.UpgradeBaseSuccessRate;
            if (game.IsWeaponMaxLevel) rules.Append("· 지금: 최대 강화 (+").Append(level).Append(")");
            else
            {
                rules.Append("· 지금: +").Append(level).Append(" → +").Append(level + 1)
                     .Append("  기본 ").Append(Percent(baseNow));
                if (now - baseNow > 0.0001f) rules.Append("  보정 +").Append(Percent(now - baseNow));
                rules.Append("  <color=#ffd84d>이번 시도 ").Append(Percent(now)).Append("</color>");
            }
            var rulesText = UIFactory.Label(UIFactory.Rect("Rules", box, new Vector2(0, 1), Vector2.one, new Vector2(40, -470), new Vector2(-40, -140)),
                rules.ToString(), 32, TextAnchor.UpperLeft, Color.white);
            rulesText.supportRichText = true;

            // 단계별 기본 성공 확률 표: 확률이 같은 단계는 한 줄로 묶어요
            var rows = new System.Collections.Generic.List<string>();
            int start = 0;
            for (int lv = 1; lv <= w.maxLevel; lv++)
            {
                bool end = lv == w.maxLevel || Mathf.Abs(w.SuccessRate(lv) - w.SuccessRate(start)) > 0.00001f;
                if (!end) continue;
                int from = start, to = lv - 1; // 강화 전 단계 from~to
                string range = from == to ? "+" + from + "→+" + (from + 1) : "+" + from + "~+" + to;
                int fails = w.MaxFailsBeforeGuarantee(from);
                string row = range + "  " + Percent(w.SuccessRate(from));
                if (fails > 0) row += " <size=24>(" + (fails + 1) + "회째 확정)</size>";
                bool current = !game.IsWeaponMaxLevel && level >= from && level <= to;
                rows.Add(current ? "<color=#ffd84d>" + row + "</color>" : row);
                start = lv;
            }

            const int columns = 2;
            int perColumn = Mathf.CeilToInt(rows.Count / (float)columns);
            for (int c = 0; c < columns; c++)
            {
                var col = new System.Text.StringBuilder();
                for (int r = c * perColumn; r < Mathf.Min(rows.Count, (c + 1) * perColumn); r++) col.Append(rows[r]).Append('\n');
                float x0 = c / (float)columns, x1 = (c + 1) / (float)columns;
                var t = UIFactory.Label(UIFactory.Rect("Col" + c, box, new Vector2(x0, 0), new Vector2(x1, 1), new Vector2(40, 170), new Vector2(-10, -490)),
                    col.ToString(), 28, TextAnchor.UpperLeft, Color.white);
                t.supportRichText = true;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 16;
                t.resizeTextMaxSize = 28;
            }

            UIFactory.Label(UIFactory.Rect("Note", box, Vector2.zero, new Vector2(1, 0), new Vector2(40, 130), new Vector2(-40, 170)),
                "표의 확률은 실패 보정 전 기본 확률이에요. (n회째 확정) = 실패 보정으로 늦어도 그 시도에는 반드시 성공해요.",
                24, TextAnchor.MiddleLeft, Theme.CreamDeep);

            UIFactory.CreateButton(UIFactory.Rect("Close", box, new Vector2(0.3f, 0), new Vector2(0.7f, 0), new Vector2(0, 24), new Vector2(0, 124)),
                "닫기", 44, UpgradeReady, () => Destroy(dim.gameObject), out _);
        }

        // ---------- 공용 ----------

        public void Toast(string message, Color color)
        {
            toastText.text = message;
            toastText.transform.SetAsLastSibling(); // 팝업 위에도 보이도록
            color.a = 1f;
            toastText.color = color;
            toastTimer = 1.8f;
        }

        RectTransform offlinePopup;

        /// <summary>방치 보상 창. 이미 떠 있으면 새 숫자로 바꿔서 하나만 보여 줘요.</summary>
        public void ShowOfflineReward(double gold, double seconds, Action onClaim)
        {
            if (offlinePopup != null) Destroy(offlinePopup.gameObject);
            var dim = UIFactory.Stretch("OfflinePopup", canvasRoot);
            offlinePopup = dim;
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420, -300), new Vector2(420, 300));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 0.75f), Vector2.one, new Vector2(30, 0), new Vector2(-30, -20)),
                "방치 보상", 60, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Label(UIFactory.Rect("Body", box, new Vector2(0, 0.35f), new Vector2(1, 0.75f), new Vector2(30, 0), new Vector2(-30, 0)),
                NumberFormat.Duration(seconds) + " 동안 영웅들이 사냥했어요\n<color=#ffd84d>골드 +" + NumberFormat.Short(gold) + "</color>",
                46, TextAnchor.MiddleCenter, Color.white).supportRichText = true;

            var btnRect = UIFactory.Rect("Claim", box, new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.3f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(btnRect, "받기", 50, UpgradeReady, () =>
            {
                onClaim?.Invoke();
                Destroy(dim.gameObject);
                Toast("골드 +" + NumberFormat.Short(gold), Gold);
            }, out _);
        }
    }
}
