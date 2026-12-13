using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 게임 전체 데이터를 묶는 루트 에셋.
    /// Assets/Resources/GameConfig.asset 이 있으면 그걸 쓰고, 없으면 코드 기본값(DefaultData)을 씁니다.
    /// 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 에셋을 만들어 인스펙터에서 숫자를 조절하세요.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "IdleGacha/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("첫 번째가 주인공, 나머지는 동료 영웅")]
        public List<HeroData> party = new List<HeroData>();
        public List<MonsterData> monsters = new List<MonsterData>();
        public MonsterData boss;
        public StageTable stageTable;
        public WeaponData weapon;
        [Tooltip("요일 던전 (비어 있으면 코드 기본값을 씁니다)")]
        public DailyDungeonTable dailyDungeons;
        [Tooltip("주말 던전 (비어 있으면 코드 기본값을 씁니다)")]
        public WeekendDungeonTable weekendDungeons;
        [Tooltip("레이드 (비어 있으면 코드 기본값을 씁니다)")]
        public RaidData raid;
        [Tooltip("상점 상품 목록 (비어 있으면 코드 기본값을 씁니다)")]
        public ShopTable shop;
        [Tooltip("장비 창: 꾸미기·장비·스킬 (비어 있으면 코드 기본값을 씁니다)")]
        public EquipmentTable equipment;
        [Tooltip("장비 소환: 가격·레벨별 확률·천장·장비 목록 (비어 있으면 코드 기본값을 씁니다)")]
        public GachaTable gachaEquipment;
        [Tooltip("스킬 소환: 가격·레벨별 확률·천장·스킬 목록 (비어 있으면 코드 기본값을 씁니다)")]
        public GachaTable gachaSkill;
        [Tooltip("영웅 성장: 레벨업·성급·무기 돌파 (비어 있으면 코드 기본값을 씁니다)")]
        public HeroGrowthTable heroGrowth;
        [Tooltip("출석 이벤트 + 일일/주간/월간 퀘스트 (비어 있으면 코드 기본값을 씁니다)")]
        public QuestTable quests;

        [Header("전투 배속")]
        [Tooltip("배속 버튼을 켰을 때 전투 속도 (2 = 2배속). 사냥·던전·레이드 모두에 적용돼요")]
        [Range(1f, 4f)] public float fastBattleSpeed = 2f;

        [Header("방치(오프라인) 보상")]
        [Min(0f)] public float offlineMaxHours = 8f;
        [Tooltip("오프라인일 때 분당 처치한 것으로 치는 몬스터 수")]
        [Min(0f)] public float offlineKillsPerMinute = 10f;
        [Tooltip("이보다 짧게 나갔다 오면 보상 없음 (초)")]
        [Min(0f)] public float offlineMinSeconds = 60f;

        public const string ResourcePath = "GameConfig";

        public bool IsValid()
        {
            return party != null && party.Count > 0 && monsters != null && monsters.Count > 0
                   && boss != null && stageTable != null && weapon != null;
        }

        public static GameConfig LoadOrDefault()
        {
            var config = Resources.Load<GameConfig>(ResourcePath);
            if (config != null && config.IsValid())
            {
                // 던전이 생기기 전에 만든 에셋이면 빠진 던전만 기본값으로 채웁니다.
                bool needDaily = config.dailyDungeons == null || !config.dailyDungeons.IsValid();
                bool needWeekend = config.weekendDungeons == null || !config.weekendDungeons.IsValid();
                bool needRaid = config.raid == null || !config.raid.IsValid()
                                || config.raid.version < RaidData.CurrentVersion; // 단계·보상이 바뀌기 전 에셋
                bool needShop = config.shop == null || !config.shop.IsValid();
                bool needEquipment = config.equipment == null || !config.equipment.IsValid();
                bool needGachaEquipment = config.gachaEquipment == null || !config.gachaEquipment.IsValid();
                bool needGachaSkill = config.gachaSkill == null || !config.gachaSkill.IsValid();
                bool needHeroGrowth = config.heroGrowth == null || !config.heroGrowth.IsValid();
                bool needQuests = config.quests == null || !config.quests.IsValid();
                // 2배속 이용권이 생기기 전에 만든 상점 에셋이면 이용권 상품만 덧붙여요
                bool needSpeedProduct = !needShop && config.shop.UnlockProduct(ShopTable.BattleSpeedUnlockId) == null;
                // 칸이 늘기 전에 만든 장비 에셋이면 빠진 칸만 기본값에서 덧붙여요
                var missingSlots = new List<EquipmentItem>();
                if (!needEquipment)
                {
                    foreach (var item in DefaultData.CreateEquipment().items)
                    {
                        bool found = false;
                        foreach (var have in config.equipment.items) if (have != null && have.id == item.id) found = true;
                        if (!found) missingSlots.Add(item);
                    }
                }
                // 챕터가 생기기 전에 만든 스테이지 에셋이면 챕터(배경·몬스터·보스·개발자용 이름)만 기본값으로 채워요
                if (config.stageTable.chapters == null || config.stageTable.chapters.Count == 0)
                {
                    config = Instantiate(config);
                    config.stageTable = Instantiate(config.stageTable);
                    config.stageTable.chapters = DefaultData.CreateStageChapters();
                }

                // 예전 기본 몬스터 성장률(체력 x1.15, 공격력 x1.10)이 그대로인 스테이지 에셋이면 새 성장률로 바꿔요.
                // 직접 바꾼 숫자는 그대로 둬요
                if (HasOldStageGrowth(config.stageTable))
                {
                    config = Instantiate(config);
                    config.stageTable = Instantiate(config.stageTable);
                    var fresh = CreateInstance<StageTable>();
                    config.stageTable.hpGrowth = fresh.hpGrowth;
                    config.stageTable.attackGrowth = fresh.attackGrowth;
                    DestroyImmediate(fresh);
                }

                if (missingSlots.Count > 0)
                {
                    config = Instantiate(config);
                    config.equipment = Instantiate(config.equipment);
                    config.equipment.items.AddRange(missingSlots);
                }

                // 스킬 레벨·장비 세트가 생기기 전에 만든 소환 에셋이면 그 숫자만 기본값에서 채워요
                if (!needGachaSkill && config.gachaSkill.maxItemLevel <= 0)
                {
                    config = Instantiate(config);
                    config.gachaSkill = Instantiate(config.gachaSkill);
                    var d = DefaultData.CreateSkillGacha();
                    config.gachaSkill.maxItemLevel = d.maxItemLevel;
                    config.gachaSkill.bonusPerItemLevel = d.bonusPerItemLevel;
                    config.gachaSkill.levelMaterialId = d.levelMaterialId;
                    foreach (var g in config.gachaSkill.grades)
                    {
                        if (g == null) continue;
                        var dg = d.Info(g.grade);
                        g.levelBooks = dg.levelBooks;
                        g.levelGold = dg.levelGold;
                    }
                }
                if (!needGachaEquipment && (config.gachaEquipment.sets == null || config.gachaEquipment.sets.Count == 0))
                {
                    config = Instantiate(config);
                    config.gachaEquipment = Instantiate(config.gachaEquipment);
                    var d = DefaultData.CreateEquipmentGacha();
                    config.gachaEquipment.sets = d.sets;
                    config.gachaEquipment.setTiers = d.setTiers;
                    foreach (var g in config.gachaEquipment.grades)
                        if (g != null) g.setMultiplier = d.Info(g.grade).setMultiplier;
                }

                // 예전 기본 확률 그대로인 소환 에셋이면 새 확률(최상급 Lv.5부터)로 바꿔요. 직접 바꾼 숫자는 그대로 둬요
                if (!needGachaEquipment && HasOldRates(config.gachaEquipment))
                {
                    config = Instantiate(config);
                    config.gachaEquipment = Instantiate(config.gachaEquipment);
                    ApplyDefaultRates(config.gachaEquipment);
                }
                if (!needGachaSkill && HasOldRates(config.gachaSkill))
                {
                    config = Instantiate(config);
                    config.gachaSkill = Instantiate(config.gachaSkill);
                    ApplyDefaultRates(config.gachaSkill);
                }

                if (needDaily || needWeekend || needRaid || needShop || needSpeedProduct || needEquipment || needGachaEquipment || needGachaSkill || needHeroGrowth || needQuests)
                {
                    config = Instantiate(config); // 원본 에셋 파일은 건드리지 않도록 복사본에 채움
                    if (needDaily) config.dailyDungeons = DefaultData.CreateDailyDungeons();
                    if (needWeekend) config.weekendDungeons = DefaultData.CreateWeekendDungeons();
                    if (needRaid) config.raid = DefaultData.CreateRaid();
                    if (needShop) config.shop = DefaultData.CreateShop();
                    if (needEquipment) config.equipment = DefaultData.CreateEquipment();
                    if (needGachaEquipment) config.gachaEquipment = DefaultData.CreateEquipmentGacha();
                    if (needGachaSkill) config.gachaSkill = DefaultData.CreateSkillGacha();
                    if (needHeroGrowth) config.heroGrowth = DefaultData.CreateHeroGrowth();
                    if (needQuests) config.quests = DefaultData.CreateQuests();
                    if (needSpeedProduct)
                    {
                        config.shop = Instantiate(config.shop);
                        config.shop.products.Insert(0, DefaultData.CreateShop().UnlockProduct(ShopTable.BattleSpeedUnlockId));
                    }
                }
                return config;
            }
            return DefaultData.Create();
        }

        /// <summary>밸런스 조정 전 기본 몬스터 성장률 (스테이지마다 체력 x1.15, 공격력 x1.10).</summary>
        static bool HasOldStageGrowth(StageTable t)
        {
            return t != null && Mathf.Abs(t.hpGrowth - 1.15f) < 0.0001f && Mathf.Abs(t.attackGrowth - 1.10f) < 0.0001f;
        }

        static bool HasOldRates(GachaTable t)
        {
            if (t == null || t.rules == null || t.rules.levels.Count == 0) return false;
            var r = t.rules.levels[0].rates;
            var old = DefaultData.OldGachaLv1Rates;
            if (r == null || r.Length != old.Length) return false;
            for (int i = 0; i < old.Length; i++) if (Mathf.Abs(r[i] - old[i]) > 0.0001f) return false;
            return true;
        }

        static void ApplyDefaultRates(GachaTable t)
        {
            var rates = DefaultData.DefaultGachaRates();
            for (int i = 0; i < t.rules.levels.Count && i < rates.Length; i++)
                t.rules.levels[i].rates = (float[])rates[i].Clone();
        }
    }
}
