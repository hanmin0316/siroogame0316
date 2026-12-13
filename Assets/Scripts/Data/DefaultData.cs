using System;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>에셋이 없을 때 쓰는 기본 데이터. 에디터 메뉴로 이 값을 그대로 에셋으로 뽑을 수 있습니다.</summary>
    public static partial class DefaultData
    {
        public static GameConfig Create()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.name = "GameConfig";

            config.party.Add(Hero("knight", "기사", HeroRole.Attacker, new Color(0.30f, 0.55f, 1f), 1.0f, 160, 12, 1.0f, 1.2f, 2.6f));
            config.party.Add(Hero("archer", "궁수", HeroRole.Attacker, new Color(0.35f, 0.85f, 0.40f), 0.85f, 90, 10, 0.8f, 4.5f, 2.4f));
            config.party.Add(Hero("mage", "마법사", HeroRole.Attacker, new Color(0.70f, 0.40f, 1f), 0.85f, 80, 20, 1.6f, 3.8f, 2.2f));
            config.party.Add(Hero("priest", "성직자", HeroRole.Healer, new Color(1f, 0.90f, 0.45f), 0.85f, 100, 9, 1.3f, 4.0f, 2.2f));

            // 사냥 몬스터·보스는 챕터마다 달라요 (DefaultStageChapters.cs). 아래 기본 몬스터·보스는 1챕터 것이고,
            // 챕터 설정이 비어 있을 때만 쓰여요.
            var table = ScriptableObject.CreateInstance<StageTable>();
            table.name = "StageTable";
            table.chapters = CreateStageChapters();
            config.stageTable = table;
            config.monsters.AddRange(table.chapters[0].monsters);
            config.boss = table.chapters[0].bosses[table.chapters[0].bosses.Count - 1];

            var weapon = ScriptableObject.CreateInstance<WeaponData>();
            weapon.name = "Weapon_Sword";
            config.weapon = weapon;

            config.dailyDungeons = CreateDailyDungeons();
            config.weekendDungeons = CreateWeekendDungeons();
            config.raid = CreateRaid();
            config.shop = CreateShop();
            config.equipment = CreateEquipment();
            config.gachaEquipment = CreateEquipmentGacha();
            config.gachaSkill = CreateSkillGacha();
            config.heroGrowth = CreateHeroGrowth();
            config.quests = CreateQuests();

            return config;
        }

        /// <summary>
        /// 영웅 성장 기본값 (숫자는 HeroGrowthTable 필드 기본값). docs/GROWTH_BALANCE.md 의 시뮬레이션 기준:
        /// 레벨 1당 +5%, 별 0개 Lv.50 까지 · 별마다 +10 (별 5개 Lv.100), 별마다 +20%,
        /// 무기 돌파 1단계마다 무기 최대 강화 +10 · 파티 +15% (최대 20단계, N단계는 무기 +N0 필요).
        /// </summary>
        public static HeroGrowthTable CreateHeroGrowth()
        {
            var t = ScriptableObject.CreateInstance<HeroGrowthTable>();
            t.name = "HeroGrowthTable";
            return t;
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
        /// 다이아는 기획안대로 주당 소환 약 5회분(소환 1회 50 x 5 = 250)까지만 받도록 한도를 둡니다.
        /// 1단계 50개 x 3회 = 150, 5단계부터 약 87개 x 3회 → 한도 250 에 걸림.
        /// </summary>
        public static WeekendDungeonTable CreateWeekendDungeons()
        {
            var table = ScriptableObject.CreateInstance<WeekendDungeonTable>();
            table.name = "WeekendDungeonTable";

            // 토: 수정 보물고 - 다이아
            table.dungeons.Add(WeekendDungeon("diamond_vault", "수정 보물고", DayOfWeek.Saturday, new Color(0.55f, 0.85f, 1f),
                WeekendRewardType.Diamond, 50, 1.15f,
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
        /// 피해량 단계: 500부터 1.6배씩 15단계 (500, 800, 1.28K … 10단계 약 34K … 15단계 약 361K).
        /// 무기 0강 파티가 30초 동안 약 1K 피해 → 2단계쯤, 강화·조합을 맞출수록 높은 단계로.
        /// 10단계(불사 단계)부터 보스가 죽지 않아 피해량이 끝없이 쌓이고, 그 피해량이 그대로 랭킹 점수가 돼요.
        /// 보상: 단계마다 다이아 20, 돌파 재료 3씩 늘어요 (15단계 다이아 300 · 재료 45).
        /// </summary>
        public static RaidData CreateRaid()
        {
            var raid = ScriptableObject.CreateInstance<RaidData>();
            raid.name = "Raid_abyss_lord";
            raid.id = "abyss_lord";
            raid.displayName = "레이드: 심연의 군주";
            raid.themeColor = new Color(0.85f, 0.35f, 1f);
            raid.boss = Monster("abyss_lord", "심연의 군주", new Color(0.55f, 0.20f, 0.75f), 1.0f, 1000, 8, 1.6f, 1.4f, 0.8f, 0);
            raid.version = RaidData.CurrentVersion;
            raid.immortalFromTier = 10;

            double damage = 500;
            for (int tier = 1; tier <= 15; tier++)
            {
                raid.tiers.Add(new RaidRewardTier { damage = System.Math.Floor(damage), material = tier * 3, diamonds = tier * 20 });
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

        /// <summary>
        /// 장비 창 기본값 (사용자 디자인 시트 기준).
        /// 영웅마다 무기 2칸, 장비 2칸, 스킬 2개. 의상은 사용자가 보내 준 일러스트 16벌씩.
        /// 아이콘은 Resources/Art/Icons/{id}.png, 의상은 Resources/Art/Costumes/{영웅}/{영웅}_01~16.png.
        /// </summary>
        public static EquipmentTable CreateEquipment()
        {
            var t = ScriptableObject.CreateInstance<EquipmentTable>();
            t.name = "EquipmentTable";

            t.profiles.Add(new HeroProfile { heroId = "knight", roleText = "근접 탱커" });
            t.profiles.Add(new HeroProfile { heroId = "priest", roleText = "회복 / 지원" });
            t.profiles.Add(new HeroProfile { heroId = "mage", roleText = "마법 딜러" });
            t.profiles.Add(new HeroProfile { heroId = "archer", roleText = "원거리 딜러" });

            // ----- 의상 (사용자 일러스트) -----
            Costumes(t, "knight", new[] {
                "은빛 기사", "황금 성기사", "흑철 기사", "십자군 기사", "태양 기사", "숲의 엘프 기사", "용비늘 기사", "북방 전사",
                "사자 기사", "사막 전사", "얼음 기사", "견습 병사", "해골 기사", "청동 수호자", "장미 기사", "그림자 기사" });
            Costumes(t, "priest", new[] {
                "대주교", "성전 수도사", "숲의 드루이드", "수녀", "수도승", "붉은 심판관", "현자 사제", "날개 투구 성기사",
                "견습 사제", "어둠의 사제", "순례자", "여성 성기사", "물의 무녀", "드워프 사제", "엘프 사제", "떠돌이 치유사" });
            Costumes(t, "archer", new[] {
                "숲의 궁수", "엘프 궁수", "카우보이 사냥꾼", "석궁병", "그림자 암살자", "위장 사냥꾼", "귀족 궁수", "설원 궁수",
                "사막 궁수", "중갑 석궁병", "곰가죽 사냥꾼", "기계공 궁수", "어둠의 궁수", "소년 궁수", "마법 궁수", "외눈 사냥꾼" });
            Costumes(t, "mage", new[] {
                "화염 마법사", "얼음 마법사", "번개 마법사", "숲의 마법사", "빛의 마법사", "어둠의 마법사", "해골 강령술사", "연금술사",
                "바람 마법사", "바다 마법사", "별의 마법사", "시간 마법사", "사슴 드루이드", "부적 마법사", "수정 마법사", "대마법사" });
            // 예전 치비 그림도 고를 수 있게 남겨 둬요 (artPath 비움 = Art/Heroes/{영웅}.png)
            foreach (var hero in new[] { "knight", "priest", "archer", "mage" })
                t.looks.Add(new LookOption { id = hero + "_classic", slot = LookSlot.Costume, heroId = hero, displayName = "예전 치비" });

            // ----- 색감 (모든 영웅 공용, 무료) -----
            t.looks.Add(Look("color_none", "원래 색", Color.white));
            t.looks.Add(Look("color_warm", "따뜻하게", new Color(1f, 0.90f, 0.80f)));
            t.looks.Add(Look("color_cool", "시원하게", new Color(0.82f, 0.92f, 1f)));
            t.looks.Add(Look("color_rose", "장밋빛", new Color(1f, 0.82f, 0.88f)));
            t.looks.Add(Look("color_forest", "숲빛", new Color(0.85f, 1f, 0.85f)));
            t.looks.Add(Look("color_night", "밤하늘", new Color(0.78f, 0.78f, 1f)));

            // ----- 장비 (무기 2 + 장비 2) -----
            var steel = new Color(0.80f, 0.82f, 0.90f);
            t.items.Add(Item("knight_weapon1", "knight", EquipSlot.Weapon, "철검", "기사의 기본 검", steel, 4f, 1f));
            t.items.Add(Item("knight_weapon2", "knight", EquipSlot.Weapon, "강철 방패", "막고 밀쳐내는 방패", steel, 1f, 4f));
            t.items.Add(Item("knight_gear1", "knight", EquipSlot.Gear, "기사 투구", "머리를 지키는 투구", steel, 0f, 4f));
            t.items.Add(Item("knight_gear2", "knight", EquipSlot.Gear, "판금 갑옷", "온몸을 감싸는 갑옷", steel, 0f, 5f));

            var purple = new Color(0.65f, 0.45f, 0.95f);
            t.items.Add(Item("mage_weapon1", "mage", EquipSlot.Weapon, "대마법사의 지팡이", "마력이 담긴 지팡이", new Color(0.5f, 0.8f, 1f), 5f, 0f));
            t.items.Add(Item("mage_weapon2", "mage", EquipSlot.Weapon, "마법사 모자", "주문을 더 세게", purple, 3f, 1f));
            t.items.Add(Item("mage_gear1", "mage", EquipSlot.Gear, "마법 로브", "마법을 막아 주는 로브", purple, 1f, 3f));
            t.items.Add(Item("mage_gear2", "mage", EquipSlot.Gear, "마나 반지", "마나가 흐르는 반지", new Color(0.5f, 0.8f, 1f), 3f, 1f));

            var holy = new Color(1f, 0.85f, 0.4f);
            t.items.Add(Item("priest_weapon1", "priest", EquipSlot.Weapon, "신성한 철퇴", "회복량이 올라가요", steel, 4f, 1f));
            t.items.Add(Item("priest_weapon2", "priest", EquipSlot.Weapon, "성스러운 홀", "빛의 힘을 모아요", holy, 3f, 1f));
            t.items.Add(Item("priest_gear1", "priest", EquipSlot.Gear, "두건", "몸을 감싸는 두건", new Color(0.45f, 0.4f, 0.5f), 0f, 4f));
            t.items.Add(Item("priest_gear2", "priest", EquipSlot.Gear, "신성한 묵주", "축복이 깃든 묵주", holy, 2f, 2f));

            var leather = new Color(0.65f, 0.45f, 0.25f);
            t.items.Add(Item("archer_weapon1", "archer", EquipSlot.Weapon, "리커브 활", "멀리 쏘는 활", leather, 5f, 0f));
            t.items.Add(Item("archer_weapon2", "archer", EquipSlot.Weapon, "화살통", "화살을 더 빨리", leather, 3f, 1f));
            t.items.Add(Item("archer_gear1", "archer", EquipSlot.Gear, "가죽 조끼", "가볍고 튼튼한 조끼", leather, 1f, 3f));
            t.items.Add(Item("archer_gear2", "archer", EquipSlot.Gear, "레인저 부츠", "날렵한 발놀림", leather, 2f, 2f));

            // ----- 늘어난 칸: 소환 장비 종류마다 한 칸씩 (그 직업 장비가 있는 종류만) -----
            // 아이콘은 Art/Icons/{id}.png (소환 장비 하급·중급 그림을 빌려 왔어요)
            t.items.Add(Item("knight_gloves", "knight", EquipSlot.Gear, "강철 장갑", "단단히 쥐는 손", steel, 2f, 2f));
            t.items.Add(Item("knight_boots", "knight", EquipSlot.Gear, "철 장화", "흔들리지 않는 발", steel, 0f, 3f));
            t.items.Add(Item("knight_acc", "knight", EquipSlot.Gear, "기사의 반지", "기사단의 증표", holy, 2f, 2f));
            t.items.Add(Item("mage_offhand", "mage", EquipSlot.Gear, "마법서", "주문이 적힌 책", purple, 3f, 0f));
            t.items.Add(Item("mage_boots", "mage", EquipSlot.Gear, "가죽 부츠", "오래 걸어도 편해요", leather, 1f, 2f));
            t.items.Add(Item("priest_armor", "priest", EquipSlot.Gear, "수련자 로브", "기도할 때 입는 옷", holy, 0f, 4f));
            t.items.Add(Item("priest_boots", "priest", EquipSlot.Gear, "가죽 샌들", "순례길의 신발", leather, 1f, 2f));
            t.items.Add(Item("archer_helmet", "archer", EquipSlot.Gear, "매의 고글", "멀리까지 보여요", leather, 3f, 0f));
            t.items.Add(Item("archer_gloves", "archer", EquipSlot.Gear, "가죽 팔보호대", "시위를 당기기 편해요", leather, 2f, 1f));
            t.items.Add(Item("archer_acc", "archer", EquipSlot.Gear, "숲의 반지", "숲의 기운이 깃든 반지", new Color(0.4f, 0.8f, 0.4f), 2f, 2f));

            // ----- 스킬 (2개씩, 지금은 패시브로 능력치를 올려요) -----
            t.skills.Add(Skill("knight_skill1", "knight", "방패 강타", "방패로 내려쳐요. 공격력이 올라가요", new Color(0.5f, 0.8f, 1f), SkillEffect.AttackPercent, 6f));
            t.skills.Add(Skill("knight_skill2", "knight", "도발", "적의 공격을 받아내요. 체력이 올라가요", new Color(1f, 0.45f, 0.2f), SkillEffect.HpPercent, 8f));
            t.skills.Add(Skill("mage_skill1", "mage", "파이어볼", "불덩이를 날려요. 공격력이 올라가요", new Color(1f, 0.5f, 0.15f), SkillEffect.AttackPercent, 8f));
            t.skills.Add(Skill("mage_skill2", "mage", "순간이동", "위험할 때 피해요. 체력이 올라가요", new Color(0.75f, 0.45f, 1f), SkillEffect.HpPercent, 6f));
            t.skills.Add(Skill("priest_skill1", "priest", "성스러운 치유", "아군을 더 많이 회복해요", new Color(1f, 0.9f, 0.4f), SkillEffect.AttackPercent, 8f));
            t.skills.Add(Skill("priest_skill2", "priest", "보호막", "빛의 방패로 지켜요. 체력이 올라가요", new Color(0.5f, 0.8f, 1f), SkillEffect.HpPercent, 6f));
            t.skills.Add(Skill("archer_skill1", "archer", "더블 샷", "화살 두 발을 쏴요. 공격력이 올라가요", new Color(1f, 0.45f, 0.2f), SkillEffect.AttackPercent, 7f));
            t.skills.Add(Skill("archer_skill2", "archer", "매의 눈", "약점을 노려요. 공격력이 올라가요", new Color(0.45f, 0.9f, 0.4f), SkillEffect.AttackPercent, 5f));
            // 칸마다 받는 소환 장비 종류 (투구 칸에는 투구만)
            SetAccept(t, "knight_weapon1", GachaEquipType.Weapon);
            SetAccept(t, "knight_weapon2", GachaEquipType.Offhand);
            SetAccept(t, "knight_gear1", GachaEquipType.Helmet);
            SetAccept(t, "knight_gear2", GachaEquipType.Armor);
            SetAccept(t, "mage_weapon1", GachaEquipType.Weapon);
            SetAccept(t, "mage_weapon2", GachaEquipType.Helmet);
            SetAccept(t, "mage_gear1", GachaEquipType.Armor);
            SetAccept(t, "mage_gear2", GachaEquipType.Accessory);
            SetAccept(t, "priest_weapon1", GachaEquipType.Weapon);
            SetAccept(t, "priest_weapon2", GachaEquipType.Offhand);
            SetAccept(t, "priest_gear1", GachaEquipType.Helmet);
            SetAccept(t, "priest_gear2", GachaEquipType.Accessory);
            SetAccept(t, "archer_weapon1", GachaEquipType.Weapon);
            SetAccept(t, "archer_weapon2", GachaEquipType.Offhand);
            SetAccept(t, "archer_gear1", GachaEquipType.Armor);
            SetAccept(t, "archer_gear2", GachaEquipType.Boots);
            SetAccept(t, "knight_gloves", GachaEquipType.Gloves);
            SetAccept(t, "knight_boots", GachaEquipType.Boots);
            SetAccept(t, "knight_acc", GachaEquipType.Accessory);
            SetAccept(t, "mage_offhand", GachaEquipType.Offhand);
            SetAccept(t, "mage_boots", GachaEquipType.Boots);
            SetAccept(t, "priest_armor", GachaEquipType.Armor);
            SetAccept(t, "priest_boots", GachaEquipType.Boots);
            SetAccept(t, "archer_helmet", GachaEquipType.Helmet);
            SetAccept(t, "archer_gloves", GachaEquipType.Gloves);
            SetAccept(t, "archer_acc", GachaEquipType.Accessory);
            return t;
        }

        /// <summary>의상 16벌. 1~4번은 무료, 5~12번은 다이아 300, 13~16번은 다이아 500.</summary>
        static void Costumes(EquipmentTable t, string heroId, string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                int n = i + 1;
                string id = heroId + "_" + n.ToString("00");
                t.looks.Add(new LookOption
                {
                    id = id, slot = LookSlot.Costume, heroId = heroId, displayName = names[i],
                    diamondPrice = n <= 4 ? 0 : n <= 12 ? 300 : 500,
                    artPath = "Costumes/" + heroId + "/" + id
                });
            }
        }

        static LookOption Look(string id, string name, Color color)
        {
            return new LookOption { id = id, slot = LookSlot.Color, displayName = name, color = color };
        }

        static void SetAccept(EquipmentTable t, string itemId, GachaEquipType type)
        {
            foreach (var item in t.items) if (item.id == itemId) item.acceptType = type;
        }

        static EquipmentItem Item(string id, string heroId, EquipSlot slot, string name, string desc, Color color, float atk, float hp)
        {
            return new EquipmentItem
            {
                id = id, heroId = heroId, slot = slot, displayName = name, description = desc, iconColor = color,
                attackPercentPerLevel = atk, hpPercentPerLevel = hp
            };
        }

        static SkillData Skill(string id, string heroId, string name, string desc, Color color, SkillEffect effect, float percent)
        {
            return new SkillData
            {
                id = id, heroId = heroId, displayName = name, description = desc, iconColor = color,
                effect = effect, percentPerLevel = percent
            };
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

        // ---------- 소환 (장비·스킬) ----------

        // 소환 레벨 1~10: 이 레벨이 되는 누적 소환 횟수
        static readonly int[] GachaLevelPulls = { 0, 10, 30, 60, 100, 160, 250, 380, 550, 800 };

        // 레벨별 등급 확률 (%): 하급, 중급, 상급, 최상급, 신화 (합 100)
        // 최상급은 소환 Lv.5 부터, 신화는 Lv.7 부터 나와요 (그 전에는 0%. 신화 천장 300회는 그대로)
        static readonly float[][] GachaLevelRates =
        {
            new[] { 80.00f, 18.0f,  2.0f, 0.0f, 0.00f }, // Lv.1
            new[] { 77.00f, 20.0f,  3.0f, 0.0f, 0.00f }, // Lv.2
            new[] { 74.00f, 22.0f,  4.0f, 0.0f, 0.00f }, // Lv.3
            new[] { 71.00f, 24.0f,  5.0f, 0.0f, 0.00f }, // Lv.4
            new[] { 67.50f, 26.0f,  6.0f, 0.5f, 0.00f }, // Lv.5  최상급 시작
            new[] { 64.00f, 28.0f,  7.3f, 0.7f, 0.00f }, // Lv.6
            new[] { 60.45f, 30.0f,  8.5f, 1.0f, 0.05f }, // Lv.7  신화 시작
            new[] { 56.90f, 32.0f,  9.7f, 1.3f, 0.10f }, // Lv.8
            new[] { 53.35f, 34.0f, 10.9f, 1.6f, 0.15f }, // Lv.9
            new[] { 49.80f, 36.0f, 12.0f, 2.0f, 0.20f }, // Lv.10
        };

        /// <summary>예전 기본 확률 Lv.1 (이 숫자 그대로인 에셋은 새 확률로 바꿔요).</summary>
        public static readonly float[] OldGachaLv1Rates = { 69.0f, 25.0f, 5.0f, 0.95f, 0.05f };

        /// <summary>지금 기본 확률표 (레벨 순서).</summary>
        public static float[][] DefaultGachaRates() => GachaLevelRates;

        static readonly string[] GradeLabels = { "하급", "중급", "상급", "최상급", "신화" };
        static readonly Color[] GradeColors =
        {
            new Color(0.62f, 0.66f, 0.70f), // 하급 회색
            new Color(0.36f, 0.75f, 0.42f), // 중급 초록
            new Color(0.30f, 0.58f, 0.95f), // 상급 파랑
            new Color(0.66f, 0.42f, 0.92f), // 최상급 보라
            new Color(1.00f, 0.55f, 0.15f), // 신화 주황빛 금색
        };

        /// <summary>장비·스킬 소환이 같이 쓰는 기본 틀 (가격, 레벨별 확률, 천장, 등급 이름·색).</summary>
        static GachaTable BaseGacha(string id, string name, string itemWord, string text,
            float[] attack, float[] hp, float[] equipAttack, float[] equipHp, int[] overflow, string overflowMaterialId)
        {
            var t = ScriptableObject.CreateInstance<GachaTable>();
            t.name = "Gacha_" + id;
            t.id = id; t.bannerName = name; t.itemWord = itemWord; t.bannerText = text;
            t.singleCost = 50; t.tenCost = 450;
            t.overflowMaterialId = overflowMaterialId;
            t.rules.mythPity = 300;
            t.rules.tenPullGuaranteeHigh = true;
            for (int i = 0; i < GachaLevelPulls.Length; i++)
                t.rules.levels.Add(new GachaLevel { pullsToReach = GachaLevelPulls[i], rates = (float[])GachaLevelRates[i].Clone() });
            for (int g = 0; g < GradeLabels.Length; g++)
                t.grades.Add(new GachaGradeInfo { grade = (GachaGrade)g, label = GradeLabels[g], color = GradeColors[g],
                    attackPercent = attack[g], hpPercent = hp[g], equipAttackPercent = equipAttack[g], equipHpPercent = equipHp[g],
                    bonusPerExtraStar = 0.5f, overflowMaterial = overflow[g] });
            return t;
        }

        // 직업별 장비·스킬 이름 (Art_Source/gacha_class_sheet.png "직업별 장비 & 스킬" 시트 순서 그대로)
        // [등급][번호] = 하급, 중급, 상급, 최상급, 신화 / 시트에서 왼쪽부터. 아이콘: Art/Icons/Gacha/{영웅}_{eq|sk}_{등급}{번호}.png
        static readonly string[] GachaHeroes = { "knight", "mage", "archer", "priest" };
        static readonly string[][][] GachaEquipNames =
        {
            // 기사
            new[] { new[] { "낡은 검", "나무 방패", "가죽 갑옷", "철 투구", "철 장화" }, new[] { "강철 검", "강철 방패", "사슬 갑옷", "강철 건틀릿", "기사의 반지" }, new[] { "기사단 장검", "문장 방패", "판금 갑옷", "날개 장화", "황금 목걸이" }, new[] { "화염 대검", "용 문장 방패", "용린 갑옷", "기사왕의 왕관", "루비 반지" }, new[] { "별의 성검", "성광 갑옷", "수호성 방패" } },
            // 마법사
            new[] { new[] { "나무 지팡이", "견습 로브", "천 모자", "가죽 부츠", "구리 반지" }, new[] { "수정 지팡이", "마법 로브", "마법사 모자", "마법서", "에메랄드 반지" }, new[] { "푸른 수정 지팡이", "별무늬 로브", "현자의 모자", "마나 구슬", "사파이어 반지" }, new[] { "화염 지팡이", "대마도사 로브", "마력의 왕관", "고대 마법서", "루비 마법 반지" }, new[] { "별빛 지팡이", "성운 로브", "차원의 목걸이" } },
            // 궁수
            new[] { new[] { "나무 활", "가죽 화살통", "가죽 조끼", "가죽 장화", "사냥 단검" }, new[] { "장궁", "레인저 튜닉", "레인저 장화", "가죽 팔보호대", "숲의 반지" }, new[] { "바람의 활", "그림자 외투", "매의 고글", "정예 화살통", "비취 목걸이" }, new[] { "불사조 활", "용가죽 갑옷", "황금 건틀릿", "황금 화살", "사냥왕의 왕관" }, new[] { "천공의 활", "별빛 화살통", "별의 목걸이" } },
            // 성직자
            new[] { new[] { "나무 메이스", "수련자 로브", "천 두건", "가죽 샌들", "나무 십자가" }, new[] { "강철 메이스", "사제복", "기도서", "은 펜던트", "순례자 장화" }, new[] { "성수 홀", "대사제 로브", "황금 로켓", "성서", "은 반지" }, new[] { "대주교의 홀", "성광 예복", "성배", "빛의 왕관", "성기사 방패" }, new[] { "천상의 홀", "천사의 예복", "황금 성십자가" } },
        };
        // 장비 종류: W 무기, O 보조(방패·화살통·마법서), H 투구·모자·왕관, A 갑옷·로브, G 장갑, B 신발, C 장신구(반지·목걸이·십자가 …)
        static readonly string[][] GachaEquipTypeCodes =
        {
            new[] { "WOAHB", "WOAGC", "WOABC", "WOAHC", "WAO" }, // 기사
            new[] { "WAHBC", "WAHOC", "WAHOC", "WAHOC", "WAC" }, // 마법사
            new[] { "WOABW", "WABGC", "WAHOC", "WAGOH", "WOC" }, // 궁수
            new[] { "WAHBC", "WAOCB", "WACOC", "WACHO", "WAC" }, // 성직자
        };

        static GachaEquipType EquipTypeCode(char c)
        {
            switch (c)
            {
                case 'W': return GachaEquipType.Weapon;
                case 'O': return GachaEquipType.Offhand;
                case 'H': return GachaEquipType.Helmet;
                case 'A': return GachaEquipType.Armor;
                case 'G': return GachaEquipType.Gloves;
                case 'B': return GachaEquipType.Boots;
                case 'C': return GachaEquipType.Accessory;
                default: return GachaEquipType.Any;
            }
        }

        static readonly string[][][] GachaSkillNames =
        {
            // 기사
            new[] { new[] { "베기", "방패 막기", "돌진" }, new[] { "회오리 베기", "질풍 찌르기", "철벽" }, new[] { "연속 베기", "빛의 방패", "전투의 함성" }, new[] { "화염 일격", "수호의 성채", "대지 폭발" }, new[] { "수호신 강림", "성광 폭발" } },
            // 마법사
            new[] { new[] { "불화살", "비전 폭발", "마나 보호막" }, new[] { "파이어볼", "번개", "서리 결정" }, new[] { "메테오", "연쇄 번개", "비전 폭풍" }, new[] { "눈보라", "화염 소용돌이", "해일 소용돌이" }, new[] { "은하 소용돌이", "초신성" } },
            // 궁수
            new[] { new[] { "조준 사격", "관통 화살", "질주" }, new[] { "삼연발", "독화살", "가시 덫" }, new[] { "화살비", "회오리 화살", "매의 눈" }, new[] { "화염 화살", "번개 화살", "불꽃 연사" }, new[] { "유성 화살", "별빛 화살" } },
            // 성직자
            new[] { new[] { "치유", "축복", "기도" }, new[] { "집단 치유", "신성한 방패", "성스러운 빛" }, new[] { "부활", "빛의 기둥", "수호의 가호" }, new[] { "천상의 문", "정화의 바람", "천사의 날개" }, new[] { "천상의 눈", "성역" } },
        };

        /// <summary>시트 순서대로 직업별 아이템을 넣어요. kind: "eq" 장비, "sk" 스킬.</summary>
        static void AddClassItems(GachaTable t, string kind, string[][][] names)
        {
            for (int h = 0; h < GachaHeroes.Length; h++)
                for (int g = 0; g < names[h].Length; g++)
                    for (int i = 0; i < names[h][g].Length; i++)
                    {
                        string id = GachaHeroes[h] + "_" + kind + "_" + g + i;
                        var type = kind == "eq" ? EquipTypeCode(GachaEquipTypeCodes[h][g][i]) : GachaEquipType.Any;
                        t.items.Add(new GachaItem { id = id, heroId = GachaHeroes[h], displayName = names[h][g][i],
                            grade = (GachaGrade)g, equipType = type, iconId = "Gacha/" + id, iconColor = GradeColors[g] });
                    }
        }

        /// <summary>
        /// 장비 소환: 직업마다 하급 5 · 중급 5 · 상급 5 · 최상급 5 · 신화 3 (4직업 = 92종).
        /// 보유 효과·장착 효과는 그 직업 영웅의 공격력·체력. 장비 창 무기·장비 칸에 장착해요.
        /// </summary>
        public static GachaTable CreateEquipmentGacha()
        {
            var t = BaseGacha("equipment", "장비 소환", "장비",
                "기사 · 마법사 · 궁수 · 성직자 장비가 나와요!\n소환할수록 레벨이 올라 좋은 장비가 잘 나와요",
                new[] { 1f, 2f, 4f, 8f, 20f }, new[] { 1f, 2f, 4f, 8f, 20f },          // 보유 효과 (공격력, 체력 %)
                new[] { 5f, 10f, 20f, 40f, 100f }, new[] { 5f, 10f, 20f, 40f, 100f },   // 장착 효과 (공격력, 체력 %)
                new[] { 1, 2, 5, 10, 30 }, "breakthrough_ore");
            AddClassItems(t, "eq", GachaEquipNames);

            // 세트: 시트의 한 줄(같은 직업·같은 등급)이 하나의 테마
            string[][] setNames =
            {
                new[] { "견습 기사", "강철 기사", "기사단", "화룡", "성광" },          // 기사
                new[] { "견습 마법사", "비전 학도", "푸른 현자", "대마도사", "성운" },  // 마법사
                new[] { "사냥꾼", "레인저", "그림자 매", "불사조", "천공" },            // 궁수
                new[] { "수련자", "사제", "대사제", "대주교", "천상" },                 // 성직자
            };
            for (int h = 0; h < GachaHeroes.Length; h++)
                for (int g = 0; g < setNames[h].Length; g++)
                    t.sets.Add(new GachaSet { heroId = GachaHeroes[h], grade = (GachaGrade)g, displayName = setNames[h][g] });
            t.setTiers.Add(new GachaSetTier { pieces = 2, attackPercent = 3f });
            t.setTiers.Add(new GachaSetTier { pieces = 3, hpPercent = 5f });
            t.setTiers.Add(new GachaSetTier { pieces = 4, attackPercent = 8f });
            t.setTiers.Add(new GachaSetTier { pieces = 5, attackPercent = 10f, hpPercent = 10f });
            float[] setScale = { 1f, 2f, 4f, 8f, 12f };
            for (int g = 0; g < t.grades.Count; g++) t.grades[g].setMultiplier = setScale[g];
            return t;
        }

        /// <summary>
        /// 스킬 소환: 직업마다 하급 3 · 중급 3 · 상급 3 · 최상급 3 · 신화 2 (4직업 = 56종).
        /// 보유 효과·장착 효과는 그 직업 영웅의 공격력(성직자는 회복량) 위주. 장비 창 스킬 칸에 장착해요.
        /// </summary>
        public static GachaTable CreateSkillGacha()
        {
            var t = BaseGacha("skill", "스킬 소환", "스킬",
                "기사 · 마법사 · 궁수 · 성직자 스킬이 나와요!\n소환할수록 레벨이 올라 좋은 스킬이 잘 나와요",
                new[] { 2f, 4f, 8f, 15f, 35f }, new[] { 0f, 1f, 2f, 4f, 10f },         // 보유 효과 (공격력, 체력 %)
                new[] { 10f, 20f, 40f, 75f, 150f }, new[] { 0f, 5f, 10f, 20f, 50f },    // 장착 효과 (공격력, 체력 %)
                new[] { 1, 2, 5, 10, 30 }, "skill_book");
            AddClassItems(t, "sk", GachaSkillNames);

            // 뽑은 스킬은 Lv.1 로 바로 쓰고, 골드 + 스킬북으로 Lv.10 까지 올려요
            t.maxItemLevel = 10;
            t.bonusPerItemLevel = 0.2f;
            t.levelMaterialId = "skill_book";
            int[] books = { 1, 2, 3, 5, 8 };
            double[] gold = { 500, 1000, 2000, 4000, 8000 };
            for (int g = 0; g < t.grades.Count; g++) { t.grades[g].levelBooks = books[g]; t.grades[g].levelGold = gold[g]; }
            return t;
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
