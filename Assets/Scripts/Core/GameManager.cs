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
        /// <summary>영웅 레벨업·성급·무기 돌파.</summary>
        public HeroGrowthManager Growth { get; private set; }
        /// <summary>출석 이벤트 + 일일/주간/월간 퀘스트.</summary>
        public QuestManager Quests { get; private set; }
        public AudioManager Audio { get; private set; }
        /// <summary>닉네임 중복확인·등록. 지금은 서버가 없어서 기기 안에서만 확인해요 (서버가 생기면 서버 버전으로 바꿔 끼워요).</summary>
        /// <summary>서버가 필요한 기능 (저장 백업, 소환, 랭킹, 닉네임, 쿠폰, 공지). 로컬 또는 UGS.</summary>
        public GameBackend Backend { get; private set; }

        public INicknameService Nicknames { get; private set; }
        /// <summary>공지사항. 지금은 게임 안 파일에서 읽어요 (서버가 생기면 서버 버전으로 바꿔 끼워요).</summary>
        public INoticeService Notices { get; private set; }
        /// <summary>쿠폰 등록. 지금은 게임 안 목록과 비교하는 시험용이에요 (서버가 생기면 서버 버전으로 바꿔 끼워요).</summary>
        public ICouponService Coupons { get; private set; }
        /// <summary>푸시 알림. 지금은 켜기/끄기만 저장해요.</summary>
        public IPushNotificationService Push { get; private set; }

        /// <summary>닉네임을 아직 안 정했는지 (처음 시작).</summary>
        public bool NeedsNickname => string.IsNullOrEmpty(Save.nickname);

        /// <summary>지금 기본 사냥이 아닌 던전(요일/주말/레이드)을 도는 중인지.</summary>
        public bool IsInDungeon => Battle != null && Battle.Content != null && !(Battle.Content is StageContent);

        /// <summary>골드, 무기, 스테이지 등이 바뀌면 호출 (UI 갱신용)</summary>
        public event Action Changed;

        // 자동 저장 간격 (5분). 소환·강화·구매·스테이지 클리어 같은 중요한 순간과
        // 앱을 내리거나 끌 때는 이것과 상관없이 바로 저장해요.
        const float AutoSaveInterval = 300f;
        float autoSaveTimer;
        float questCheckTimer = 5f; // 처음 Update 에서 바로 한 번 확인 (오늘 첫 접속)

        TimeSync timeSync;

        // 방치 보상: 인터넷 시간을 받은 뒤에 "마지막 저장 ~ 앱을 켠(돌아온) 순간" 만큼 줘요.
        bool offlinePending;          // 아직 계산 안 한 방치 시간이 있는지
        long offlineSinceTicks;       // 방치 시작 시각 (마지막 저장, 게임 시각)
        double offlineAnchorRealtime; // 앱을 켠(돌아온) 순간의 앱 실행 시간
        double offlineActiveSeconds;  // 인터넷 시간을 받기 전에 앱을 켜 두고 논 시간 (방치 시간에서 빼요)

        static double Realtime => Time.realtimeSinceStartupAsDouble;

        // 무기 강화 배율 x 무기 돌파 배율 (파티 전체)
        public double WeaponAttackMultiplier => Config.weapon.AttackMultiplier(Save.weaponLevel) * BreakthroughMultiplier;
        public double WeaponHpMultiplier => Config.weapon.HpMultiplier(Save.weaponLevel) * BreakthroughMultiplier;
        double BreakthroughMultiplier => Growth != null ? Growth.BreakthroughMultiplier : 1.0;

        /// <summary>무기 최대 강화 단계 (기본 최대 + 돌파로 늘어난 만큼).</summary>
        public int WeaponMaxLevel => Config.weapon.maxLevel + (Growth != null ? Growth.ExtraWeaponLevels : 0);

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
            GameClock.InitFromSave(Save.lastSaveUtcTicks); // 폰 시계 대신 마지막 저장 시각에서 시작 (시계 조작 방지)
            GameClock.Synced += OnClockSynced;
            timeSync = gameObject.AddComponent<TimeSync>(); // 인터넷에서 진짜 시각 받기
            Backend = GameBackend.Create(this, gameObject); // 로컬 또는 서버 (Resources/Settings/backend.json)
            DailyDungeon = new DailyDungeonManager(this);
            WeekendDungeon = new WeekendDungeonManager(this);
            Raid = new RaidManager(this);
            Shop = new ShopManager(this);
            Equipment = new EquipmentManager(this);
            Gacha = new GachaManager(this);
            Growth = new HeroGrowthManager(this);
            Quests = new QuestManager(this);
            Nicknames = Backend.Nicknames;
            Notices = Backend.Notices;
            Coupons = Backend.Coupons;
            Push = new LocalPushNotificationService();
            if (!Loc.SetLanguage(Save.language)) Save.language = Loc.DefaultLanguage;
            Push.Apply(Save.pushEnabled);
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
            BeginOfflineWindow();
            ShowPendingOfflineReward(); // 지난번에 못 받은 방치 보상이 있으면 바로 보여 줘요
            StartStage();
            if (GameClock.IsSynced) OnClockSynced();
            if (!Consent.Accepted) UI.ShowConsent(); // 처음 시작: 약관 동의 → 게스트로 시작 → 닉네임
            else if (NeedsNickname) UI.ShowNicknameSetup(); // 닉네임부터 정해요
        }

        /// <summary>첫 실행 동의 창에서 [게스트로 시작] 을 눌렀을 때.</summary>
        public void OnConsentAccepted()
        {
            if (NeedsNickname) UI.ShowNicknameSetup();
        }

        void Update()
        {
            autoSaveTimer += Time.unscaledDeltaTime;
            if (autoSaveTimer >= AutoSaveInterval) SaveNow();
            if (Backend != null) Backend.CloudSave.Tick(Time.unscaledDeltaTime); // 서버 백업 (몰아서 1분에 한 번)

            // 앱을 켜 둔 채 0시가 지나면 퀘스트를 새로 시작해요 (몇 초에 한 번만 확인)
            questCheckTimer += Time.unscaledDeltaTime;
            if (questCheckTimer >= 5f)
            {
                questCheckTimer = 0f;
                Quests.CheckReset();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (offlinePending) offlineActiveSeconds += Realtime - offlineAnchorRealtime;
                SaveNow();
                Backend.CloudSave.FlushNow(); // 앱을 내릴 때 서버에도 바로 올려요
                GameClock.MarkUnsynced(); // 내려가 있는 동안 폰 시계가 바뀔 수 있으니 돌아오면 다시 받아요
            }
            else
            {
                BeginOfflineWindow(); // 앱으로 돌아왔을 때도 방치 보상
                if (timeSync != null) timeSync.Resync();
            }
        }

        void OnApplicationQuit() => SaveNow();


        void OnDestroy()
        {
            GameClock.Synced -= OnClockSynced;
            if (Instance == this) Time.timeScale = 1f; // 다음 Play 나 다른 씬에 배속이 남지 않도록
        }

        public void SaveNow()
        {
            autoSaveTimer = 0f;
            if (restarting) return; // 다른 계정의 저장으로 바꾸는 중: 지금 진행을 덮어쓰지 않아요
            if (Save == null) return;
            SaveSystem.Save(Save);
            if (Backend != null) Backend.CloudSave.MarkDirty();
        }

        bool restarting;

        /// <summary>
        /// 게임을 처음부터 다시 켜요 (계정을 바꿔 다른 저장을 불러왔을 때). 지금 화면·전투를 모두 지우고 새로 만들어요.
        /// 그 사이에는 저장하지 않아요.
        /// </summary>
        public static void Restart()
        {
            if (Instance != null) Instance.restarting = true;
            var runner = new GameObject("[Restart]").AddComponent<Restarter>();
            DontDestroyOnLoad(runner.gameObject);
        }

        class Restarter : MonoBehaviour
        {
            System.Collections.IEnumerator Start()
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (scene.buildIndex >= 0)
                {
                    // 씬을 다시 불러 모든 오브젝트를 지우고, 불러온 뒤 GameManager 를 새로 만들어요
                    yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex);
                }
                else
                {
                    // 빌드 목록에 없는 씬(에디터에서 저장 안 한 씬 등): GameManager 만 지우고 다시 만들어요
                    if (Instance != null) Destroy(Instance.gameObject);
                    yield return null;
                }
                yield return null;
                if (FindAnyObjectByType<GameManager>() == null) new GameObject("[IdleGacha]").AddComponent<GameManager>();
                Destroy(gameObject);
            }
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

        // ---------- 계정 (닉네임, 레벨) ----------

        /// <summary>닉네임을 정해요. 이름 검사·중복확인은 <see cref="Nicknames"/> 에서 먼저 해야 해요.</summary>
        public void SetNickname(string nickname)
        {
            Save.nickname = nickname ?? "";
            SaveNow();
            Changed?.Invoke();
        }

        /// <summary>다음 레벨까지 필요한 경험치.</summary>
        public double AccountExpToNext => AccountLevel.ExpToNext(Save.accountLevel);

        /// <summary>계정 경험치를 더하고, 다 차면 레벨이 올라요.</summary>
        public void AddAccountExp(double amount)
        {
            if (amount <= 0 || double.IsNaN(amount)) return;
            if (Save.accountLevel >= AccountLevel.MaxLevel) return;
            Save.accountExp += amount;
            int before = Save.accountLevel;
            while (Save.accountLevel < AccountLevel.MaxLevel && Save.accountExp >= AccountExpToNext)
            {
                Save.accountExp -= AccountExpToNext;
                Save.accountLevel++;
            }
            if (Save.accountLevel >= AccountLevel.MaxLevel) Save.accountExp = 0;
            if (Save.accountLevel > before)
            {
                UI.Toast("레벨 업! Lv." + Save.accountLevel, Theme.StarYellow);
                SaveNow();
            }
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
        /// <summary>이번 강화 시도의 성공 확률 (실패 보정 포함).</summary>
        public float UpgradeSuccessRate => Config.weapon.SuccessRate(Save.weaponLevel, Save.weaponFailStreak);
        /// <summary>실패 보정 없는 기본 성공 확률.</summary>
        public float UpgradeBaseSuccessRate => Config.weapon.SuccessRate(Save.weaponLevel);
        public bool IsWeaponMaxLevel => Save.weaponLevel >= WeaponMaxLevel;

        public UpgradeResult TryUpgradeWeapon()
        {
            if (IsWeaponMaxLevel) return UpgradeResult.MaxLevel;
            double cost = UpgradeCost;
            if (Save.gold < cost) return UpgradeResult.NotEnoughGold;

            Save.gold -= cost;
            float rate = UpgradeSuccessRate;
            bool success = rate >= 1f || UnityEngine.Random.value < rate; // 100% 면 항상 성공
            Quests.Report(QuestEvent.Enhance); // 성공·실패 모두 강화 1회
            if (success)
            {
                Save.weaponLevel++;
                Save.weaponFailStreak = 0; // 성공하면 실패 보정 초기화
                Battle.RefreshPartyStats();
            }
            else
            {
                Save.weaponFailStreak++; // 실패 보정: 다음 시도 성공 확률이 올라가요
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
            Quests.Report(QuestEvent.StageClear);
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
            var pool = Config.stageTable.MonstersFor(Save.stage) ?? Config.monsters;
            foreach (var m in pool) avg += m.goldReward;
            avg /= Mathf.Max(1, pool.Count);
            return avg * Config.stageTable.GoldScale(Save.stage) * Config.offlineKillsPerMinute / 60.0;
        }

        /// <summary>앱을 켜거나 돌아왔을 때: 방치 시간 계산을 예약해요 (인터넷 시간을 받으면 계산).</summary>
        void BeginOfflineWindow()
        {
            if (Save.lastSaveUtcTicks <= 0) return;
            if (!offlinePending)
            {
                offlineSinceTicks = Save.lastSaveUtcTicks;
                offlineActiveSeconds = 0;
                offlinePending = true;
            }
            offlineAnchorRealtime = Realtime;
        }

        /// <summary>인터넷 시간을 받았을 때: 방치 시간을 진짜 시각으로 계산해서 보상에 더해요.</summary>
        void OnClockSynced()
        {
            Quests?.CheckReset(); // 인터넷 시간을 받으면 날짜가 넘어갔는지 바로 확인
            if (!offlinePending || Save == null) return;
            offlinePending = false;

            // 앱을 켠(돌아온) 순간의 진짜 시각
            DateTime anchorUtc = GameClock.UtcNow.AddSeconds(-(Realtime - offlineAnchorRealtime));
            double seconds = (anchorUtc - new DateTime(offlineSinceTicks, DateTimeKind.Utc)).TotalSeconds - offlineActiveSeconds;
            offlineActiveSeconds = 0;
            AddOfflineTime(seconds);
        }

        /// <summary>
        /// 방치 시간만큼 보상을 "받을 보상"에 쌓고 바로 저장해요. 보상 창을 띄운 채 앱을 꺼도
        /// 다음에 켜면 다시 받을 수 있어요. 쌓인 시간은 모두 합쳐 최대 offlineMaxHours 까지.
        /// </summary>
        void AddOfflineTime(double seconds)
        {
            if (seconds < Config.offlineMinSeconds) return;
            double room = Config.offlineMaxHours * 3600.0 - Save.pendingOfflineSeconds;
            if (room <= 0) return;
            seconds = Math.Min(seconds, room);

            double reward = Math.Floor(IdleGoldPerSecond() * seconds);
            if (reward <= 0) return;

            Save.pendingOfflineGold += reward;
            Save.pendingOfflineSeconds += seconds;
            SaveNow(); // 받을 보상과 기준 시각을 같이 저장 (같은 시간에 두 번 받지 않고, 꺼도 안 사라져요)
            ShowPendingOfflineReward();
        }

        void ShowPendingOfflineReward()
        {
            if (Save.pendingOfflineGold <= 0) return;
            UI.ShowOfflineReward(Save.pendingOfflineGold, Save.pendingOfflineSeconds, ClaimOfflineReward);
        }

        /// <summary>방치 보상 받기 버튼.</summary>
        void ClaimOfflineReward()
        {
            double gold = Save.pendingOfflineGold;
            Save.pendingOfflineGold = 0;
            Save.pendingOfflineSeconds = 0;
            AddGold(gold);
            SaveNow();
        }

        /// <summary>푸시 알림 켜기/끄기 (저장돼요).</summary>
        public void SetPushEnabled(bool on)
        {
            Save.pushEnabled = on;
            Push.Apply(on);
            SaveNow();
        }

        /// <summary>언어 바꾸기 (저장돼요). 아직 고를 수 없는 언어면 false.</summary>
        public bool SetLanguage(string code)
        {
            if (!Loc.SetLanguage(code)) return false;
            Save.language = code;
            SaveNow();
            NotifyChanged();
            return true;
        }

        /// <summary>개발용: 진행 상황 초기화.</summary>
        public void ResetProgress()
        {
            if (Nicknames is LocalNicknameService local) local.Release(Save.nickname);
            SaveSystem.Delete();
            Save = new SaveData();
            offlinePending = false;
            Gacha.RecalculateBonus();
            ApplyBattleSpeed();
            Battle.RefreshPartyStats();
            Battle.RefreshAppearance();
            SaveNow();
            StartStage();
            UI.ShowNicknameSetup(); // 새로 시작하니 닉네임도 다시 정해요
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
            // 컨텐츠(사냥·던전·레이드)에 따라 배경 그림을 바꿔 주는 BattleBackground 를 써요
            var bg = gameObject.AddComponent<BattleBackground>();
            if (bg.Init(this)) return;
            Destroy(bg);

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
