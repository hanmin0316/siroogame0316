using System;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>에셋이 없을 때 쓰는 기본 데이터. 에디터 메뉴로 이 값을 그대로 에셋으로 뽑을 수 있습니다.</summary>
    public static class DefaultData
    {
        public static GameConfig Create()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.name = "GameConfig";

            config.party.Add(Hero("knight", "기사", HeroRole.Attacker, new Color(0.30f, 0.55f, 1f), 1.0f, 160, 12, 1.0f, 1.2f, 2.6f));
            config.party.Add(Hero("archer", "궁수", HeroRole.Attacker, new Color(0.35f, 0.85f, 0.40f), 0.85f, 90, 10, 0.8f, 4.5f, 2.4f));
            config.party.Add(Hero("mage", "마법사", HeroRole.Attacker, new Color(0.70f, 0.40f, 1f), 0.85f, 80, 20, 1.6f, 3.8f, 2.2f));
            config.party.Add(Hero("priest", "성직자", HeroRole.Healer, new Color(1f, 0.90f, 0.45f), 0.85f, 100, 9, 1.3f, 4.0f, 2.2f));

            config.monsters.Add(Monster("slime", "슬라임", new Color(0.45f, 0.95f, 0.75f), 0.7f, 40, 4, 1.2f, 1.0f, 1.4f, 5));
            config.monsters.Add(Monster("goblin", "고블린", new Color(0.95f, 0.55f, 0.25f), 0.8f, 60, 6, 1.1f, 1.0f, 1.8f, 7));
            config.monsters.Add(Monster("bat", "박쥐", new Color(0.85f, 0.30f, 0.55f), 0.6f, 30, 5, 0.9f, 1.0f, 2.4f, 6));
            config.boss = Monster("ogre", "오우거", new Color(0.90f, 0.20f, 0.20f), 0.9f, 60, 7, 1.5f, 1.2f, 1.2f, 6);

            var table = ScriptableObject.CreateInstance<StageTable>();
            table.name = "StageTable";
            config.stageTable = table;

            var weapon = ScriptableObject.CreateInstance<WeaponData>();
            weapon.name = "Weapon_Sword";
            config.weapon = weapon;

            config.dailyDungeons = CreateDailyDungeons();
            config.weekendDungeons = CreateWeekendDungeons();
            config.raid = CreateRaid();
            config.shop = CreateShop();

            return config;
        }

        /// <summary>요일 던전 5종 (월~금). 기획안의 요일별 보상 표를 따릅니다.</summary>
        public static DailyDungeonTable CreateDailyDungeons()
        {
            var table = ScriptableObject.CreateInstance<DailyDungeonTable>();
            table.name = "DailyDungeonTable";

            // 월: 경험치 동굴 - 영웅 경험치 물약
            table.dungeons.Add(Dungeon("exp_cave", "경험치 동굴", DayOfWeek.Monday, new Color(0.45f, 0.85f, 1f),
                "exp_potion", "영웅 경험치 물약", 10,
                Monster("cave_slime", "동굴 슬라임", new Color(0.35f, 0.75f, 0.95f), 0.75f, 45, 4, 1.2f, 1.0f, 1.4f, 0),
                Monster("cave_bat", "동굴 박쥐", new Color(0.40f, 0.45f, 0.80f), 0.6f, 30, 5, 0.9f, 1.0f, 2.4f, 0),
                Monster("cave_golem", "수정 골렘", new Color(0.55f, 0.90f, 1f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            // 화: 강철 광산 - 무기 강화석
            table.dungeons.Add(Dungeon("steel_mine", "강철 광산", DayOfWeek.Tuesday, new Color(0.80f, 0.82f, 0.90f),
                "enhance_stone", "무기 강화석", 5,
                Monster("mine_goblin", "광부 고블린", new Color(0.75f, 0.60f, 0.35f), 0.8f, 60, 6, 1.1f, 1.0f, 1.8f, 0),
                Monster("iron_beetle", "강철 딱정벌레", new Color(0.60f, 0.62f, 0.70f), 0.7f, 70, 4, 1.3f, 1.0f, 1.3f, 0),
                Monster("mine_troll", "광산 트롤", new Color(0.70f, 0.72f, 0.80f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            // 수: 영혼의 숲 - 영웅 성급 재료
            table.dungeons.Add(Dungeon("spirit_forest", "영혼의 숲", DayOfWeek.Wednesday, new Color(0.55f, 1f, 0.55f),
                "star_shard", "영웅 성급 재료", 3,
                Monster("wisp", "도깨비불", new Color(0.70f, 1f, 0.80f), 0.55f, 30, 6, 0.9f, 1.0f, 2.2f, 0),
                Monster("treant", "나무 정령", new Color(0.35f, 0.70f, 0.30f), 0.85f, 70, 5, 1.4f, 1.0f, 1.2f, 0),
                Monster("forest_guardian", "숲의 수호자", new Color(0.30f, 0.85f, 0.40f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            // 목: 대장간 유적 - 무기 돌파 재료
            table.dungeons.Add(Dungeon("forge_ruins", "대장간 유적", DayOfWeek.Thursday, new Color(1f, 0.55f, 0.25f),
                "breakthrough_ore", "무기 돌파 재료", 2,
                Monster("ember", "불씨 정령", new Color(1f, 0.45f, 0.20f), 0.6f, 35, 6, 1.0f, 1.0f, 2.0f, 0),
                Monster("living_anvil", "살아있는 모루", new Color(0.50f, 0.40f, 0.35f), 0.8f, 75, 5, 1.4f, 1.0f, 1.1f, 0),
                Monster("forge_master", "타락한 대장장이", new Color(0.95f, 0.40f, 0.15f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            // 금: 지혜의 탑 - 스킬북
            table.dungeons.Add(Dungeon("wisdom_tower", "지혜의 탑", DayOfWeek.Friday, new Color(0.80f, 0.60f, 1f),
                "skill_book", "스킬북", 2,
                Monster("living_book", "떠도는 마도서", new Color(0.75f, 0.55f, 0.95f), 0.6f, 35, 6, 1.0f, 1.0f, 2.0f, 0),
                Monster("apprentice", "견습 마법사", new Color(0.55f, 0.45f, 0.90f), 0.75f, 45, 7, 1.2f, 1.0f, 1.6f, 0),
                Monster("archmage", "탑의 대마법사", new Color(0.85f, 0.45f, 1f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            return table;
        }

        /// <summary>
        /// 주말 던전 2종. 토: 다이아 던전, 일: 골드 던전.
        /// 다이아는 기획안대로 주당 소환 약 5회분(300 x 5 = 1500)까지만 받도록 한도를 둡니다.
        /// 1단계 200개 x 3회 = 600, 10단계 약 700개 x 3회 → 한도 1500 에 걸림.
        /// </summary>
        public static WeekendDungeonTable CreateWeekendDungeons()
        {
            var table = ScriptableObject.CreateInstance<WeekendDungeonTable>();
            table.name = "WeekendDungeonTable";

            // 토: 수정 보물고 - 다이아
            table.dungeons.Add(WeekendDungeon("diamond_vault", "수정 보물고", DayOfWeek.Saturday, new Color(0.55f, 0.85f, 1f),
                WeekendRewardType.Diamond, 200, 1.15f,
                Monster("crystal_imp", "수정 임프", new Color(0.60f, 0.90f, 1f), 0.6f, 35, 6, 1.0f, 1.0f, 2.2f, 0),
                Monster("gem_golem", "보석 골렘", new Color(0.40f, 0.70f, 0.95f), 0.85f, 75, 5, 1.4f, 1.0f, 1.1f, 0),
                Monster("vault_keeper", "보물고 수호자", new Color(0.70f, 0.95f, 1f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            // 일: 황금 금고 - 골드
            table.dungeons.Add(WeekendDungeon("gold_vault", "황금 금고", DayOfWeek.Sunday, new Color(1f, 0.84f, 0.3f),
                WeekendRewardType.Gold, 1500, 1.1f,
                Monster("coin_mimic", "동전 미믹", new Color(1f, 0.80f, 0.25f), 0.7f, 55, 6, 1.1f, 1.0f, 1.6f, 0),
                Monster("gold_goblin", "황금 고블린", new Color(0.95f, 0.70f, 0.20f), 0.75f, 50, 6, 1.0f, 1.0f, 2.0f, 0),
                Monster("gold_dragon", "황금 드래곤", new Color(1f, 0.75f, 0.15f), 0.9f, 60, 7, 1.5f, 1.2f, 1.1f, 0)));

            return table;
        }

        /// <summary>
        /// 레이드 기본값. 기획안: 일정 스테이지(2-1) 도달 후 열림, 제한 시간 동안 준 피해량으로 보상 단계,
        /// 무기 돌파 재료와 다이아 보상. 사용자 요청으로 한 주 2회, 월~토 시즌 + 일요일 랭킹 정산.
        /// 피해량 단계: 300부터 1.6배씩 10단계 (300, 480, 768 … 약 20.6K).
        /// 무기 0강 파티가 30초 동안 약 1K 피해 → 3단계쯤, 강화할수록 높은 단계로.
        /// </summary>
        public static RaidData CreateRaid()
        {
            var raid = ScriptableObject.CreateInstance<RaidData>();
            raid.name = "Raid_abyss_lord";
            raid.id = "abyss_lord";
            raid.displayName = "레이드: 심연의 군주";
            raid.themeColor = new Color(0.85f, 0.35f, 1f);
            raid.boss = Monster("abyss_lord", "심연의 군주", new Color(0.55f, 0.20f, 0.75f), 1.0f, 1000, 8, 1.6f, 1.4f, 0.8f, 0);

            double damage = 300;
            for (int tier = 1; tier <= 10; tier++)
            {
                raid.tiers.Add(new RaidRewardTier { damage = System.Math.Floor(damage), material = tier * 2, diamonds = tier * 10 });
                damage *= 1.6;
            }

            raid.rankRewards.Add(new RaidRankReward { maxRank = 1, diamonds = 300, material = 30 });
            raid.rankRewards.Add(new RaidRankReward { maxRank = 3, diamonds = 200, material = 20 });
            raid.rankRewards.Add(new RaidRankReward { maxRank = 10, diamonds = 120, material = 12 });
            raid.rankRewards.Add(new RaidRankReward { maxRank = 20, diamonds = 60, material = 6 });
            raid.rankRewards.Add(new RaidRankReward { maxRank = 30, diamonds = 30, material = 3 });
            return raid;
        }

        /// <summary>
        /// 상점 기본 상품.
        /// 골드 상점: 무기 0강·1-1 기준 가격. 스테이지가 오르면 골드 성장률만큼 비싸져요 (버는 골드도 같이 늘어나니까).
        /// 다이아 상점: 주말 던전·레이드에서 모은 다이아를 쓰는 곳. 소환 1회(300) 보다 싼 소모품 위주.
        /// 다이아 패키지: 진짜 결제를 붙이기 전이라 모두 '준비 중'.
        /// </summary>
        public static ShopTable CreateShop()
        {
            var shop = ScriptableObject.CreateInstance<ShopTable>();
            shop.name = "ShopTable";
            var steel = new Color(0.80f, 0.82f, 0.90f);
            var exp = new Color(0.45f, 0.85f, 1f);
            var book = new Color(0.80f, 0.60f, 1f);
            var star = new Color(0.55f, 1f, 0.55f);
            var ore = new Color(1f, 0.55f, 0.25f);
            var gold = new Color(1f, 0.79f, 0.24f);
            var gem = new Color(0.50f, 0.84f, 1f);

            // 골드 상점
            shop.products.Add(Product("gold_enhance_stone", "무기 강화석 x5", "무기 강화에 쓰는 돌", ShopCategory.Gold, steel,
                ShopCurrency.Gold, 2000, ShopRewardType.Material, "enhance_stone", 5, 5));
            shop.products.Add(Product("gold_exp_potion", "영웅 경험치 물약 x10", "영웅 레벨업 재료", ShopCategory.Gold, exp,
                ShopCurrency.Gold, 1500, ShopRewardType.Material, "exp_potion", 10, 5));
            shop.products.Add(Product("gold_skill_book", "스킬북 x1", "스킬 레벨업 재료", ShopCategory.Gold, book,
                ShopCurrency.Gold, 5000, ShopRewardType.Material, "skill_book", 1, 3));

            // 다이아 상점
            shop.products.Add(Product("dia_gold_pouch", "골드 주머니", "방치 수익 2시간분 골드", ShopCategory.Diamond, gold,
                ShopCurrency.Diamond, 50, ShopRewardType.IdleGold, "", 2, 3));
            shop.products.Add(Product("dia_enhance_stone", "무기 강화석 x30", "무기 강화에 쓰는 돌 묶음", ShopCategory.Diamond, steel,
                ShopCurrency.Diamond, 100, ShopRewardType.Material, "enhance_stone", 30, 3));
            shop.products.Add(Product("dia_star_shard", "영웅 성급 재료 x5", "영웅 성급(별) 올리기 재료", ShopCategory.Diamond, star,
                ShopCurrency.Diamond, 150, ShopRewardType.Material, "star_shard", 5, 2));
            shop.products.Add(Product("dia_breakthrough", "무기 돌파 재료 x5", "무기 한계 돌파 재료", ShopCategory.Diamond, ore,
                ShopCurrency.Diamond, 200, ShopRewardType.Material, "breakthrough_ore", 5, 2));

            // 2배속 영구 이용권 (현금 5,900원, 한 번만). 결제 전이라 에디터·개발용 빌드에서만 '테스트 구매' 가 돼요
            var speed = Package("pkg_battle_speed", "2배속 영구 이용권", "전투 2배속 버튼을 영원히 쓸 수 있어요", new Color(1f, 0.54f, 0.24f), "5,900원", 1);
            speed.rewardType = ShopRewardType.Unlock;
            speed.rewardId = ShopTable.BattleSpeedUnlockId;
            speed.storeProductId = "battle_speed_2x";
            speed.comingSoon = false;
            shop.products.Add(speed);

            // 다이아 패키지 (현금, 준비 중)
            shop.products.Add(Package("pkg_dia_300", "다이아 한 줌", "다이아 300개", gem, "1,200원", 300));
            shop.products.Add(Package("pkg_dia_1650", "다이아 주머니", "다이아 1,500개 + 보너스 150개", gem, "5,900원", 1650));
            shop.products.Add(Package("pkg_dia_3600", "다이아 상자", "다이아 3,000개 + 보너스 600개", gem, "12,000원", 3600));
            shop.products.Add(Package("pkg_dia_8000", "다이아 금고", "다이아 6,000개 + 보너스 2,000개", gem, "25,000원", 8000));
            return shop;
        }

        static ShopProduct Product(string id, string name, string desc, ShopCategory category, Color color,
            ShopCurrency currency, double price, ShopRewardType rewardType, string rewardId, double amount, int dailyLimit)
        {
            return new ShopProduct
            {
                id = id, displayName = name, description = desc, category = category, iconColor = color,
                currency = currency, price = price, scalePriceWithStage = currency == ShopCurrency.Gold,
                rewardType = rewardType, rewardId = rewardId, rewardAmount = amount, dailyLimit = dailyLimit
            };
        }

        static ShopProduct Package(string id, string name, string desc, Color color, string priceLabel, double diamonds)
        {
            var p = Product(id, name, desc, ShopCategory.Package, color, ShopCurrency.RealMoney, 0, ShopRewardType.Diamond, "", diamonds, 0);
            p.realPriceLabel = priceLabel;
            p.storeProductId = id;
            p.comingSoon = true;
            return p;
        }

        static WeekendDungeonData WeekendDungeon(string id, string name, DayOfWeek day, Color color,
            WeekendRewardType rewardType, double baseReward, float growth,
            MonsterData a, MonsterData b, MonsterData boss)
        {
            var d = ScriptableObject.CreateInstance<WeekendDungeonData>();
            d.name = "Weekend_" + id;
            d.id = id; d.displayName = name; d.day = day; d.themeColor = color;
            d.rewardType = rewardType; d.baseReward = baseReward; d.rewardGrowthPerTier = growth;
            d.monsters.Add(a);
            d.monsters.Add(b);
            d.boss = boss;
            return d;
        }

        static DailyDungeonData Dungeon(string id, string name, DayOfWeek day, Color color,
            string materialId, string materialName, double baseReward,
            MonsterData a, MonsterData b, MonsterData boss)
        {
            var d = ScriptableObject.CreateInstance<DailyDungeonData>();
            d.name = "Dungeon_" + id;
            d.id = id; d.displayName = name; d.day = day; d.themeColor = color;
            d.materialId = materialId; d.materialName = materialName; d.baseReward = baseReward;
            d.monsters.Add(a);
            d.monsters.Add(b);
            d.boss = boss;
            return d;
        }

        static HeroData Hero(string id, string name, HeroRole role, Color color, float size,
            double hp, double atk, float interval, float range, float speed)
        {
            var h = ScriptableObject.CreateInstance<HeroData>();
            h.name = "Hero_" + id;
            h.id = id; h.displayName = name; h.role = role; h.color = color; h.size = size;
            h.maxHp = hp; h.attack = atk; h.attackInterval = interval; h.attackRange = range; h.moveSpeed = speed;
            return h;
        }

        static MonsterData Monster(string id, string name, Color color, float size,
            double hp, double atk, float interval, float range, float speed, double gold)
        {
            var m = ScriptableObject.CreateInstance<MonsterData>();
            m.name = "Monster_" + id;
            m.id = id; m.displayName = name; m.color = color; m.size = size;
            m.maxHp = hp; m.attack = atk; m.attackInterval = interval; m.attackRange = range; m.moveSpeed = speed;
            m.goldReward = gold;
            return m;
        }
    }
}
