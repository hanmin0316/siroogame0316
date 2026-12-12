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
        Text musicLabel;
        Image musicImage;
        Text sfxLabel;
        Image sfxImage;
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
            BuildSpeedButton();
            BuildMusicButton();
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

        void BuildTopBar()
        {
            var bar = UIFactory.Rect("TopBar", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -220), Vector2.zero);
            UIFactory.Panel(bar, Theme.Mint);
            UIFactory.Halftone(bar, 0.1f);
            UIFactory.Panel(UIFactory.Rect("Line", bar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 8)), Theme.Outline);

            goldText = CurrencyPill(bar, "Gold", new Vector2(0f, 0.5f), new Vector2(0.5f, 1f), Theme.Gold, false);
            diamondText = CurrencyPill(bar, "Diamond", new Vector2(0.5f, 0.5f), new Vector2(1f, 1f), Theme.Diamond, true);
            stageText = UIFactory.TitleLabel(UIFactory.Rect("Stage", bar, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(40, 14), new Vector2(-40, 0)),
                "", 44, TextAnchor.MiddleCenter, Theme.Outline);

            waveText = UIFactory.TitleLabel(UIFactory.Rect("Wave", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -320), new Vector2(0, -230)),
                "", 46, TextAnchor.MiddleCenter, Color.white);

            // 개발자용 챕터·스테이지 이름 (정식 빌드에서는 만들지 않아요)
            if (Debug.isDebugBuild)
            {
                devNameText = UIFactory.Label(UIFactory.Rect("DevStageName", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -370), new Vector2(0, -322)),
                    "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));
            }
        }

        /// <summary>재화 표시: 크림색 둥근 알약 + 왼쪽 아이콘 + 숫자.</summary>
        Text CurrencyPill(RectTransform bar, string name, Vector2 anchorMin, Vector2 anchorMax, Color iconColor, bool gem)
        {
            var pill = UIFactory.Rect(name, bar, anchorMin, anchorMax, new Vector2(30, 0), new Vector2(-30, -22));
            UIFactory.RoundPanel(pill, Theme.Cream);
            var icon = UIFactory.Rect("Icon", pill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -32), new Vector2(76, 32));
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
            return UIFactory.TitleLabel(UIFactory.Rect("Text", pill, Vector2.zero, Vector2.one, new Vector2(92, 4), new Vector2(-20, 0)),
                "", 46, TextAnchor.MiddleLeft, Theme.Outline);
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

        /// <summary>전투 화면 오른쪽 위의 배속 버튼. 누를 때마다 1배속 ↔ 2배속.</summary>
        void BuildSpeedButton()
        {
            var rt = UIFactory.Rect("Speed", canvasRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -420), new Vector2(-30, -330));
            var button = UIFactory.CreateButton(rt, "", 34, Theme.Mint, OnSpeedClicked, out speedLabel);
            speedImage = button.GetComponent<Image>();
        }

        /// <summary>배속 버튼 바로 아래의 배경음악 켜기/끄기 버튼.</summary>
        void BuildMusicButton()
        {
            var rt = UIFactory.Rect("Music", canvasRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -525), new Vector2(-30, -435));
            var button = UIFactory.CreateButton(rt, "", 34, Theme.Mint, OnMusicClicked, out musicLabel);
            musicImage = button.GetComponent<Image>();

            var sfxRect = UIFactory.Rect("Sfx", canvasRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -630), new Vector2(-30, -540));
            var sfxButton = UIFactory.CreateButton(sfxRect, "", 30, Theme.Mint, OnSfxClicked, out sfxLabel);
            sfxImage = sfxButton.GetComponent<Image>();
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

            bool musicOn = !save.musicMuted;
            musicLabel.text = musicOn ? "음악 켜짐" : "음악 꺼짐";
            musicImage.color = musicOn ? Theme.Mint : Theme.Locked;
            bool sfxOn = !save.sfxMuted;
            sfxLabel.text = sfxOn ? "효과음 켜짐" : "효과음 꺼짐";
            sfxImage.color = sfxOn ? Theme.Mint : Theme.Locked;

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

        void OnMusicClicked()
        {
            if (game.Audio == null) return;
            bool on = !game.Audio.IsMusicOn;
            game.Audio.SetMusicOn(on);
            Toast(on ? "배경음악을 켰어요" : "배경음악을 껐어요", Color.white);
        }

        void OnSfxClicked()
        {
            if (game.Audio == null) return;
            bool on = !game.Audio.IsSfxOn;
            game.Audio.SetSfxOn(on);
            Toast(on ? "효과음을 켰어요" : "효과음을 껐어요", Color.white);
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
