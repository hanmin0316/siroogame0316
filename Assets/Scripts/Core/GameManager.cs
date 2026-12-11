using System;
using IdleGacha.Battle;
using IdleGacha.Content;
using IdleGacha.Data;
using IdleGacha.UI;
using UnityEngine;

namespace IdleGacha.Core
{
    public enum UpgradeResult { Success, Fail, NotEnoughGold, MaxLevel }

    /// <summary>
    /// 게임 전체를 묶는 관리자. 데이터 로드, 저장, 재화, 무기 강화, 스테이지 진행, 오프라인 보상을 담당합니다.
    /// 씬에 아무것도 없어도 Bootstrap 이 자동으로 만들어 줍니다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameConfig Config { get; private set; }
        public SaveData Save { get; private set; }
        public BattleManager Battle { get; private set; }
        public UIManager UI { get; private set; }
        public DailyDungeonManager DailyDungeon { get; private set; }
        public WeekendDungeonManager WeekendDungeon { get; private set; }
        public RaidManager Raid { get; private set; }
        public ShopManager Shop { get; private set; }
        public EquipmentManager Equipment { get; private set; }
        public GachaManager Gacha { get; private set; }
        public AudioManager Audio { get; private set; }

        /// <summary>지금 기본 사냥이 아닌 던전(요일/주말/레이드)을 도는 중인지.</summary>
        public bool IsInDungeon => Battle != null && Battle.Content != null && !(Battle.Content is StageContent);

        /// <summary>골드, 무기, 스테이지 등이 바뀌면 호출 (UI 갱신용)</summary>
        public event Action Changed;

        const float AutoSaveInterval = 10f;
        float autoSaveTimer;

        public double WeaponAttackMultiplier => Config.weapon.AttackMultiplier(Save.weaponLevel);
        public double WeaponHpMultiplier => Config.weapon.HpMultiplier(Save.weaponLevel);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Config = GameConfig.LoadOrDefault();
            Save = SaveSystem.Load();
            DailyDungeon = new DailyDungeonManager(this);
            WeekendDungeon = new WeekendDungeonManager(this);
            Raid = new RaidManager(this);
            Shop = new ShopManager(this);
            Equipment = new EquipmentManager(this);
            Gacha = new GachaManager(this);
            ApplyBattleSpeed();

            SetupCamera();
            SetupBackground();

            Battle = new GameObject("Battle").AddComponent<BattleManager>();
            Battle.transform.SetParent(transform, false);
            Battle.Init(this);

            UI = new GameObject("UI").AddComponent<UIManager>();
            UI.transform.SetParent(transform, false);
            UI.Init(this);

            Audio = new GameObject("Audio").AddComponent<AudioManager>();
            Audio.transform.SetParent(transform, false);
            Audio.Init(this);
        }

        void Start()
        {
            GrantOfflineReward();
            StartStage();
        }

        void Update()
        {
            autoSaveTimer += Time.unscaledDeltaTime;
            if (autoSaveTimer >= AutoSaveInterval) SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
            else GrantOfflineReward(); // 앱으로 돌아왔을 때도 방치 보상
        }

        void OnApplicationQuit() => SaveNow();

        void OnDestroy()
        {
            if (Instance == this) Time.timeScale = 1f; // 다음 Play 나 다른 씬에 배속이 남지 않도록
        }

        public void SaveNow()
        {
            autoSaveTimer = 0f;
            if (Save != null) SaveSystem.Save(Save);
        }

        /// <summary>재화를 직접 바꾼 뒤 화면을 갱신할 때.</summary>
        public void NotifyChanged() => Changed?.Invoke();

        // ---------- 전투 배속 ----------

        /// <summary>2배속 이용권(상점, 5,900원)을 가지고 있는지.</summary>
        public bool HasBattleSpeed => Shop.HasBattleSpeed;

        /// <summary>배속이 켜져 있는지 (저장돼서 껐다 켜도 유지). 이용권이 없으면 항상 꺼짐.</summary>
        public bool IsFastSpeed => Save.battleSpeed >= 2 && HasBattleSpeed;

        /// <summary>
        /// 배속을 켜고 끕니다. Time.timeScale 을 바꾸기 때문에 이동, 공격 간격, 투사체, 웨이브 대기,
        /// 레이드 제한 시간까지 모두 같은 비율로 빨라져요 (레이드 30초는 실제로 15초가 되지만 전투량은 똑같음).
        /// 화면 UI(토스트, 자동 저장)는 실제 시간을 써서 영향을 받지 않아요.
        /// </summary>
        public bool SetFastSpeed(bool fast)
        {
            if (fast && !HasBattleSpeed) return false; // 이용권이 있어야 켤 수 있어요
            Save.battleSpeed = fast ? 2 : 1;
            ApplyBattleSpeed();
            SaveNow();
            Changed?.Invoke();
            return true;
        }

        /// <summary>지금 전투 속도 (1 또는 배속). 히트스톱 같은 연출이 끝나면 이 값으로 되돌려요.</summary>
        public float BattleTimeScale => IsFastSpeed ? Mathf.Max(1f, Config.fastBattleSpeed) : 1f;

        void ApplyBattleSpeed()
        {
            Time.timeScale = BattleTimeScale;
        }

        // ---------- 재화 ----------

        public void AddGold(double amount)
        {
            if (amount <= 0) return;
            Save.gold += amount;
            Changed?.Invoke();
        }

        public void AddDiamonds(long amount)
        {
            if (amount <= 0) return;
            Save.diamonds += amount;
            Changed?.Invoke();
        }

        /// <summary>성장 재료 (요일 던전 보상 등) 보유 개수.</summary>
        public double GetMaterial(string id) => SaveData.Get(Save.materials, id);

        public void AddMaterial(string id, double amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(id)) return;
            SaveData.Set(Save.materials, id, GetMaterial(id) + amount);
            Changed?.Invoke();
        }

        /// <summary>던전/레이드를 포기하고 사냥으로 돌아가요 (입장 횟수는 쓰지 않음). 나왔으면 true.</summary>
        public bool LeaveDungeon()
        {
            if (DailyDungeon.IsInDungeon) return DailyDungeon.Leave();
            if (WeekendDungeon.IsInDungeon) return WeekendDungeon.Leave();
            if (Raid.IsInRaid) return Raid.Leave();
            return false;
        }

        // ---------- 무기 강화 ----------

        public double UpgradeCost => Config.weapon.Cost(Save.weaponLevel);
        public float UpgradeSuccessRate => Config.weapon.SuccessRate(Save.weaponLevel);
        public bool IsWeaponMaxLevel => Save.weaponLevel >= Config.weapon.maxLevel;

        public UpgradeResult TryUpgradeWeapon()
        {
            if (IsWeaponMaxLevel) return UpgradeResult.MaxLevel;
            double cost = UpgradeCost;
            if (Save.gold < cost) return UpgradeResult.NotEnoughGold;

            Save.gold -= cost;
            bool success = UnityEngine.Random.value < UpgradeSuccessRate;
            if (success)
            {
                Save.weaponLevel++;
                Battle.RefreshPartyStats();
            }
            SaveNow();
            Changed?.Invoke();
            return success ? UpgradeResult.Success : UpgradeResult.Fail;
        }

        // ---------- 스테이지 ----------

        public void StartStage()
        {
            Battle.StartContent(new StageContent(this, Save.stage));
            Changed?.Invoke();
        }

        public void OnStageCleared()
        {
            Save.stage++;
            if (Save.stage > Save.bestStage) Save.bestStage = Save.stage;
            SaveNow();
            StartStage();
        }

        public void OnStageFailed()
        {
            UI.Toast("패배! 무기를 강화하고 다시 도전해요", new Color(1f, 0.5f, 0.5f));
            StartStage();
        }

        // ---------- 방치 보상 ----------

        /// <summary>현재 스테이지에서 1초에 버는 골드 추정치 (오프라인 보상 기준).</summary>
        public double IdleGoldPerSecond()
        {
            double avg = 0;
            foreach (var m in Config.monsters) avg += m.goldReward;
            avg /= Mathf.Max(1, Config.monsters.Count);
            return avg * Config.stageTable.GoldScale(Save.stage) * Config.offlineKillsPerMinute / 60.0;
        }

        void GrantOfflineReward()
        {
            if (Save.lastSaveUtcTicks <= 0) return;
            double seconds = (DateTime.UtcNow - new DateTime(Save.lastSaveUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            if (seconds < Config.offlineMinSeconds) return;
            seconds = Math.Min(seconds, Config.offlineMaxHours * 3600.0);

            double reward = Math.Floor(IdleGoldPerSecond() * seconds);
            SaveNow(); // 같은 시간에 대해 두 번 받지 않도록 기준 시각을 지금으로
            if (reward <= 0) return;

            UI.ShowOfflineReward(reward, seconds, () => AddGold(reward));
        }

        /// <summary>개발용: 진행 상황 초기화.</summary>
        public void ResetProgress()
        {
            SaveSystem.Delete();
            Save = new SaveData();
            Gacha.RecalculateBonus();
            ApplyBattleSpeed();
            Battle.RefreshPartyStats();
            Battle.RefreshAppearance();
            SaveNow();
            StartStage();
        }

        // ---------- 화면 ----------

        static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 9.6f; // 1080x1920 세로 화면에서 가로 약 10.8칸
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Sky;
        }

        void SetupBackground()
        {
            var art = ArtLibrary.Background();
            if (art != null)
            {
                // 위쪽 바(약 y 7.4) 아래부터 아래 패널(약 y -3.0) 위까지 채워요. 가로는 넓은 화면도 덮도록 넉넉하게.
                var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
                bg.sprite = art;
                bg.sortingOrder = -1000;
                bg.transform.SetParent(transform, false);
                bg.transform.position = new Vector3(0f, 2.2f, 0f);
                bg.transform.localScale = new Vector3(15f, 10.8f, 1f);

                // 무기 강화 영역을 닫으면 아래가 더 보여서, 배경 아래로 풀밭을 이어 붙여요
                var grass = new GameObject("GrassBelow").AddComponent<SpriteRenderer>();
                grass.sprite = SpriteFactory.Square;
                grass.color = Theme.Hex(0x5DB35A);
                grass.sortingOrder = -1001;
                grass.transform.SetParent(transform, false);
                grass.transform.position = new Vector3(0f, -6.35f, 0f);
                grass.transform.localScale = new Vector3(15f, 6.5f, 1f);
                return;
            }

            var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
            ground.sprite = SpriteFactory.Square;
            ground.color = new Color(0.16f, 0.24f, 0.18f);
            ground.sortingOrder = -10;
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(0f, 1.2f, 0f);
            ground.transform.localScale = new Vector3(30f, 8.4f, 1f);
        }
    }
}
