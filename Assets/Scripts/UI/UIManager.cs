using System;
using IdleGacha.Core;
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
        Text weaponTitle, weaponStats, upgradeLabel, idleText;
        Button upgradeButton;
        Image upgradeImage;
        Text toastText;
        float toastTimer;
        RectTransform canvasRoot;
        DailyDungeonPopup dailyPopup;
        WeekendDungeonPopup weekendPopup;
        RaidPopup raidPopup;
        bool raidHudActive;

        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.12f, 0.95f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        static readonly Color Diamond = new Color(0.55f, 0.85f, 1f);
        static readonly Color UpgradeReady = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color UpgradeLocked = new Color(0.35f, 0.35f, 0.4f);

        public void Init(GameManager owner)
        {
            game = owner;
            BuildCanvas();
            BuildTopBar();
            BuildBottomPanel();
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
            UIFactory.Panel(bar, PanelColor);

            goldText = UIFactory.Label(UIFactory.Rect("Gold", bar, new Vector2(0, 0.5f), new Vector2(0.5f, 1), new Vector2(40, 0), new Vector2(0, -20)),
                "", 52, TextAnchor.MiddleLeft, Gold);
            diamondText = UIFactory.Label(UIFactory.Rect("Diamond", bar, new Vector2(0.5f, 0.5f), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-40, -20)),
                "", 52, TextAnchor.MiddleRight, Diamond);
            stageText = UIFactory.Label(UIFactory.Rect("Stage", bar, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(40, 10), new Vector2(-40, 0)),
                "", 44, TextAnchor.MiddleCenter, Color.white);

            waveText = UIFactory.Label(UIFactory.Rect("Wave", canvasRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -320), new Vector2(0, -230)),
                "", 46, TextAnchor.MiddleCenter, Color.white);
        }

        void BuildBottomPanel()
        {
            var panel = UIFactory.Rect("BottomPanel", canvasRoot, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 660));
            UIFactory.Panel(panel, PanelColor);

            // 무기 강화 영역
            var weapon = UIFactory.Rect("Weapon", panel, Vector2.zero, Vector2.one, new Vector2(40, 200), new Vector2(-40, -30));
            weaponTitle = UIFactory.Label(UIFactory.Rect("Title", weapon, new Vector2(0, 0.78f), Vector2.one, Vector2.zero, Vector2.zero),
                "", 54, TextAnchor.MiddleLeft, Color.white);
            weaponStats = UIFactory.Label(UIFactory.Rect("Stats", weapon, new Vector2(0, 0.62f), new Vector2(1, 0.78f), Vector2.zero, Vector2.zero),
                "", 38, TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 1f));
            idleText = UIFactory.Label(UIFactory.Rect("Idle", weapon, new Vector2(0, 0.48f), new Vector2(1, 0.62f), Vector2.zero, Vector2.zero),
                "", 34, TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.75f));
            upgradeButton = UIFactory.CreateButton(UIFactory.Rect("Upgrade", weapon, new Vector2(0, 0), new Vector2(1, 0.44f), Vector2.zero, Vector2.zero),
                "", 46, UpgradeReady, OnUpgradeClicked, out upgradeLabel);
            upgradeImage = upgradeButton.GetComponent<Image>();

            // 컨텐츠 탭 4개
            var tabs = UIFactory.Rect("Tabs", panel, Vector2.zero, new Vector2(1, 0), new Vector2(20, 20), new Vector2(-20, 180));
            string[] names = { "사냥", "요일 던전", "주말 던전", "레이드" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var rt = UIFactory.Rect("Tab" + i, tabs, new Vector2(i / 4f, 0), new Vector2((i + 1) / 4f, 1), new Vector2(8, 0), new Vector2(-8, 0));
                Color c = i == 0 ? new Color(0.25f, 0.45f, 0.85f) : new Color(0.22f, 0.24f, 0.3f);
                UIFactory.CreateButton(rt, names[i], 38, c, () => OnTabClicked(index), out _);
            }
        }

        void BuildToast()
        {
            var rt = UIFactory.Rect("Toast", canvasRoot, new Vector2(0, 0.36f), new Vector2(1, 0.36f), new Vector2(40, -60), new Vector2(-40, 60));
            toastText = UIFactory.Label(rt, "", 50, TextAnchor.MiddleCenter, Color.white);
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
                upgradeLabel.text = "무기 강화\n" + NumberFormat.Short(cost) + " 골드  ·  성공 " +
                                    Mathf.RoundToInt(game.UpgradeSuccessRate * 100) + "%";
                upgradeImage.color = save.gold >= cost ? UpgradeReady : UpgradeLocked;
                upgradeButton.interactable = true;
            }
        }

        void OnWaveStarted(string title, int wave, int total, bool boss)
        {
            waveText.text = boss
                ? title + "   <color=#ff6666>보스 등장!</color>"
                : title + "   웨이브 " + wave + "/" + (total - 1);
            waveText.supportRichText = true;
            if (boss) Toast("보스 등장!", new Color(1f, 0.4f, 0.4f));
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
                    Toast("강화 실패... 골드만 사라졌어요", new Color(0.7f, 0.7f, 0.8f));
                    break;
                case UpgradeResult.NotEnoughGold:
                    Toast("골드가 부족해요", new Color(1f, 0.5f, 0.5f));
                    break;
                case UpgradeResult.MaxLevel:
                    Toast("이미 최대 강화예요", Color.white);
                    break;
            }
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
                    dailyPopup = DailyDungeonPopup.Open(game, canvasRoot);
                    break;
                case 2:
                    ClosePopups();
                    weekendPopup = WeekendDungeonPopup.Open(game, canvasRoot);
                    break;
                case 3:
                    ClosePopups();
                    raidPopup = RaidPopup.Open(game, canvasRoot);
                    break;
            }
        }

        void ClosePopups()
        {
            if (dailyPopup != null) Destroy(dailyPopup.gameObject);
            if (weekendPopup != null) Destroy(weekendPopup.gameObject);
            if (raidPopup != null) Destroy(raidPopup.gameObject);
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

        public void ShowOfflineReward(double gold, double seconds, Action onClaim)
        {
            var dim = UIFactory.Stretch("OfflinePopup", canvasRoot);
            UIFactory.Panel(dim, new Color(0f, 0f, 0f, 0.7f)); // 뒤쪽 클릭 막기

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420, -300), new Vector2(420, 300));
            UIFactory.Panel(box, new Color(0.15f, 0.16f, 0.22f));

            UIFactory.Label(UIFactory.Rect("Title", box, new Vector2(0, 0.75f), Vector2.one, new Vector2(30, 0), new Vector2(-30, -20)),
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
