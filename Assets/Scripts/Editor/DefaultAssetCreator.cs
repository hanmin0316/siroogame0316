using IdleGacha.Core;
using IdleGacha.Data;
using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>에디터 상단 메뉴 "IdleGacha" 에 개발용 기능을 추가합니다.</summary>
    public static class DefaultAssetCreator
    {
        const string Root = "Assets/Resources";
        const string DataFolder = "Assets/Resources/Data";
        const string StageFolder = "Assets/Resources/Data/Stages";
        const string DungeonFolder = "Assets/Resources/Data/DailyDungeons";
        const string WeekendFolder = "Assets/Resources/Data/WeekendDungeons";
        const string RaidFolder = "Assets/Resources/Data/Raid";
        const string ShopFolder = "Assets/Resources/Data/Shop";
        const string EquipmentFolder = "Assets/Resources/Data/Equipment";
        const string GachaFolder = "Assets/Resources/Data/Gacha";
        const string GrowthFolder = "Assets/Resources/Data/Growth";
        const string QuestFolder = "Assets/Resources/Data/Quests";

        [MenuItem("IdleGacha/기본 데이터 에셋 만들기")]
        static void CreateDefaultAssets()
        {
            string configPath = Root + "/" + GameConfig.ResourcePath + ".asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(configPath) != null &&
                !EditorUtility.DisplayDialog("기본 데이터", "이미 GameConfig 에셋이 있어요. 기본값으로 덮어쓸까요?", "덮어쓰기", "취소"))
            {
                return;
            }

            EnsureFolder("Assets", "Resources");
            EnsureFolder(Root, "Data");

            var config = DefaultData.Create();
            foreach (var hero in config.party) Write(hero);
            foreach (var monster in config.monsters) Write(monster);
            Write(config.boss);

            // 사냥 챕터 몬스터·보스: Data/Stages 폴더에 저장 (1챕터 몬스터는 위에서 이미 저장)
            EnsureFolder(DataFolder, "Stages");
            foreach (var chapter in config.stageTable.chapters)
            {
                foreach (var monster in chapter.monsters) if (!AssetDatabase.Contains(monster)) Write(monster, StageFolder);
                foreach (var boss in chapter.bosses) if (!AssetDatabase.Contains(boss)) Write(boss, StageFolder);
            }
            Write(config.stageTable);
            Write(config.weapon);

            // 요일 던전: Data/DailyDungeons 폴더에 던전과 던전 몬스터를 따로 저장
            EnsureFolder(DataFolder, "DailyDungeons");
            foreach (var dungeon in config.dailyDungeons.dungeons)
            {
                foreach (var monster in dungeon.monsters) Write(monster, DungeonFolder);
                Write(dungeon.boss, DungeonFolder);
                Write(dungeon, DungeonFolder);
            }
            Write(config.dailyDungeons, DungeonFolder);

            // 주말 던전: Data/WeekendDungeons 폴더에 따로 저장
            EnsureFolder(DataFolder, "WeekendDungeons");
            foreach (var dungeon in config.weekendDungeons.dungeons)
            {
                foreach (var monster in dungeon.monsters) Write(monster, WeekendFolder);
                Write(dungeon.boss, WeekendFolder);
                Write(dungeon, WeekendFolder);
            }
            Write(config.weekendDungeons, WeekendFolder);

            // 레이드: Data/Raid 폴더에 보스와 레이드 설정을 저장
            EnsureFolder(DataFolder, "Raid");
            Write(config.raid.boss, RaidFolder);
            Write(config.raid, RaidFolder);

            // 상점: Data/Shop 폴더에 상품 목록을 저장
            EnsureFolder(DataFolder, "Shop");
            Write(config.shop, ShopFolder);

            // 장비 창: Data/Equipment 폴더에 꾸미기·장비·스킬 목록을 저장
            EnsureFolder(DataFolder, "Equipment");
            Write(config.equipment, EquipmentFolder);

            // 장비·스킬 소환: Data/Gacha 폴더에 가격·레벨별 확률·아이템 목록을 저장
            EnsureFolder(DataFolder, "Gacha");
            Write(config.gachaEquipment, GachaFolder);
            Write(config.gachaSkill, GachaFolder);

            // 영웅 성장 (레벨업·성급·무기 돌파): Data/Growth 폴더에 저장
            EnsureFolder(DataFolder, "Growth");
            Write(config.heroGrowth, GrowthFolder);
            // 출석·퀘스트: Data/Quests 폴더에 출석부와 퀘스트 목록을 저장
            EnsureFolder(DataFolder, "Quests");
            Write(config.quests, QuestFolder);

            AssetDatabase.DeleteAsset(configPath);
            AssetDatabase.CreateAsset(config, configPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            Debug.Log("기본 데이터 에셋을 만들었어요: " + configPath);
        }

        [MenuItem("IdleGacha/저장 데이터 초기화")]
        static void ResetSave()
        {
            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.ResetProgress();
            }
            else
            {
                SaveSystem.Delete();
            }
            Debug.Log("저장 데이터를 초기화했어요.");
        }

        // ---------- 테스트 요일 (평일에도 주말 던전을, 주말에도 요일 던전을 시험해 보기) ----------

        const string DayMenu = "IdleGacha/테스트 요일/";

        [MenuItem(DayMenu + "실제 날짜로", false, 0)] static void DayReal() => SetDay(null);
        [MenuItem(DayMenu + "토요일 (다이아 던전)", false, 20)] static void DaySat() => SetDay(System.DayOfWeek.Saturday);
        [MenuItem(DayMenu + "일요일 (골드 던전 · 레이드 정산일)", false, 21)] static void DaySun() => SetDay(System.DayOfWeek.Sunday);
        [MenuItem(DayMenu + "월요일", false, 40)] static void DayMon() => SetDay(System.DayOfWeek.Monday);
        [MenuItem(DayMenu + "화요일", false, 41)] static void DayTue() => SetDay(System.DayOfWeek.Tuesday);
        [MenuItem(DayMenu + "수요일", false, 42)] static void DayWed() => SetDay(System.DayOfWeek.Wednesday);
        [MenuItem(DayMenu + "목요일", false, 43)] static void DayThu() => SetDay(System.DayOfWeek.Thursday);
        [MenuItem(DayMenu + "금요일", false, 44)] static void DayFri() => SetDay(System.DayOfWeek.Friday);

        static void SetDay(System.DayOfWeek? day)
        {
            GameClock.DayOverride = day;
            string msg = day.HasValue
                ? "테스트 요일: 오늘을 " + GameClock.KoreanDay(day.Value) + "요일로 봐요. (끝나면 '실제 날짜로' 를 눌러 주세요)"
                : "테스트 요일을 끄고 실제 날짜로 돌아왔어요.";
            Debug.Log(msg);
            if (Application.isPlaying && GameManager.Instance != null) GameManager.Instance.UI.Toast(msg, Color.white);
        }

        [MenuItem("IdleGacha/테스트: 던전 입장 횟수·다이아 한도 되돌리기")]
        static void ResetDungeonLimits()
        {
            if (!Application.isPlaying || GameManager.Instance == null)
            {
                Debug.Log("Play 중에 눌러 주세요.");
                return;
            }
            var game = GameManager.Instance;
            game.Save.dailyDungeonEntriesUsed = 0;
            game.WeekendDungeon.ResetForTesting();
            game.Raid.ResetEntriesForTesting();
            game.SaveNow();
            game.UI.Toast("던전·레이드 입장 횟수와 이번 주 다이아 한도를 되돌렸어요", Color.white);
            Debug.Log("던전·레이드 입장 횟수와 다이아 주간 한도를 되돌렸어요.");
        }

        // ---------- 테스트 레이드 ----------

        const string RaidMenu = "IdleGacha/테스트 레이드/";

        [MenuItem(RaidMenu + "스테이지 조건 무시 (바로 열기)", false, 0)]
        static void ToggleRaidUnlock()
        {
            RaidManager.DebugIgnoreUnlock = !RaidManager.DebugIgnoreUnlock;
            string msg = RaidManager.DebugIgnoreUnlock
                ? "테스트: 스테이지가 낮아도 레이드가 열려요 (다시 누르면 꺼져요)"
                : "테스트: 레이드 스테이지 조건을 다시 켰어요";
            Debug.Log(msg);
            RefreshRaid(msg);
        }

        [MenuItem(RaidMenu + "스테이지 조건 무시 (바로 열기)", true)]
        static bool ToggleRaidUnlockValidate()
        {
            Menu.SetChecked(RaidMenu + "스테이지 조건 무시 (바로 열기)", RaidManager.DebugIgnoreUnlock);
            return true;
        }

        [MenuItem(RaidMenu + "이번 주 입장 횟수 되돌리기", false, 20)]
        static void RaidResetEntries()
        {
            if (!PlayingGame(out var game)) return;
            game.Raid.ResetEntriesForTesting();
            RefreshRaid("레이드 입장 횟수를 되돌렸어요");
        }

        [MenuItem(RaidMenu + "남은 시간 3초로 (빨리 끝내기)", false, 21)]
        static void RaidSkipTime()
        {
            if (!PlayingGame(out var game)) return;
            if (!game.Raid.IsInRaid)
            {
                Debug.Log("레이드 전투 중에 눌러 주세요.");
                return;
            }
            game.Raid.SkipTimeForTesting(3f);
        }

        [MenuItem(RaidMenu + "시즌 점수 +5000 (순위 올려 보기)", false, 22)]
        static void RaidAddScore()
        {
            if (!PlayingGame(out var game)) return;
            game.Raid.AddSeasonScoreForTesting(5000);
            RefreshRaid("이번 시즌 레이드 점수 +5000");
        }

        [MenuItem(RaidMenu + "시즌 기록·랭킹 보상 수령 초기화", false, 23)]
        static void RaidResetSeason()
        {
            if (!PlayingGame(out var game)) return;
            game.Raid.ResetSeasonForTesting();
            RefreshRaid("레이드 시즌 기록과 랭킹 보상 수령 기록을 지웠어요");
        }

        // ---------- 테스트 상점 ----------

        const string ShopMenu = "IdleGacha/테스트 상점/";

        [MenuItem(ShopMenu + "골드 +100K", false, 0)]
        static void ShopAddGold()
        {
            if (!PlayingGame(out var game)) return;
            game.AddGold(100000);
            game.UI.Toast("테스트: 골드 +100K", Color.white);
        }

        [MenuItem(ShopMenu + "다이아 +1000", false, 1)]
        static void ShopAddDiamonds()
        {
            if (!PlayingGame(out var game)) return;
            game.Backend.Wallet.Earn("dev", 1000); // 서버 모드: 테스트 환경(production 이 아닌 곳)에서만 받아요
            game.UI.Toast("테스트: 다이아 +1000", Color.white);
        }

        [MenuItem(ShopMenu + "오늘 구매 횟수 되돌리기", false, 20)]
        static void ShopResetPurchases()
        {
            if (!PlayingGame(out var game)) return;
            game.Shop.ResetForTesting();
            game.SaveNow();
            game.UI.Toast("상점 오늘 구매 횟수를 되돌렸어요", Color.white);
        }

        // ---------- 테스트 퀘스트 (플레이 중에만) ----------

        const string QuestMenu = "IdleGacha/테스트 퀘스트/";

        [MenuItem(QuestMenu + "출석 한 번 더 받게 하기 (다음 칸)", false, 0)]
        static void QuestAttendanceAgain()
        {
            if (!PlayingGame(out var game)) return;
            game.Quests.AllowAttendanceAgainForTesting();
            game.UI.Toast("테스트: 오늘 출석을 다시 받을 수 있어요", Color.white);
        }

        [MenuItem(QuestMenu + "지금 퀘스트 모두 완료 상태로", false, 1)]
        static void QuestCompleteAll()
        {
            if (!PlayingGame(out var game)) return;
            game.Quests.CompleteAllForTesting();
            game.UI.Toast("테스트: 퀘스트를 모두 완료 상태로 바꿨어요", Color.white);
        }

        [MenuItem(QuestMenu + "퀘스트·출석 처음으로", false, 20)]
        static void QuestReset()
        {
            if (!PlayingGame(out var game)) return;
            game.Quests.ResetForTesting();
            game.UI.Toast("테스트: 퀘스트와 출석을 처음으로 되돌렸어요", Color.white);
        }

        [MenuItem(ShopMenu + "2배속 이용권 지우기 (다시 잠그기)", false, 21)]
        static void ShopResetUnlocks()
        {
            if (!PlayingGame(out var game)) return;
            game.Shop.ResetUnlocksForTesting();
            game.SaveNow();
            game.UI.Toast("2배속 이용권을 지웠어요 (다시 잠김)", Color.white);
        }

        // ---------- 테스트 장비 ----------

        const string EquipMenu = "IdleGacha/테스트 장비/";

        [MenuItem(EquipMenu + "성장 재료 전부 +100 (강화석·스킬북·물약·성급·돌파)", false, 0)]
        static void EquipAddMaterials()
        {
            if (!PlayingGame(out var game)) return;
            game.Equipment.AddMaterialsForTesting(100);
            game.UI.Toast("테스트: 성장 재료 전부 +100", Color.white);
        }

        [MenuItem(EquipMenu + "꾸미기·장비·스킬 초기화", false, 20)]
        static void EquipReset()
        {
            if (!PlayingGame(out var game)) return;
            game.Equipment.ResetForTesting();
            game.UI.Toast("꾸미기·장비·스킬을 처음 상태로 되돌렸어요", Color.white);
        }

        // ---------- 테스트 소환 ----------

        const string GachaMenu = "IdleGacha/테스트 소환/";

        [MenuItem(GachaMenu + "다이아 +5000", false, 0)]
        static void GachaAddDiamonds()
        {
            if (!PlayingGame(out var game)) return;
            game.Backend.Wallet.Earn("dev", 5000); // 서버 모드: 테스트 환경(production 이 아닌 곳)에서만 받아요
            game.UI.Toast("테스트: 다이아 +5000", Color.white);
        }

        [MenuItem(GachaMenu + "소환 레벨 +1 (장비·스킬 둘 다)", false, 20)]
        static void GachaLevelUp()
        {
            if (!PlayingGame(out var game)) return;
            foreach (var t in game.Gacha.Banners) game.Gacha.SetLevelForTesting(t, game.Gacha.Level(t) + 1);
            game.UI.Toast("테스트: 소환 레벨 +1", Color.white);
        }

        [MenuItem(GachaMenu + "신화 천장 직전으로 (다음 소환 신화 확정)", false, 21)]
        static void GachaNearPity()
        {
            if (!PlayingGame(out var game)) return;
            foreach (var t in game.Gacha.Banners) game.Gacha.SetPityForTesting(t, t.rules.mythPity - 1);
            game.UI.Toast("테스트: 다음 소환은 신화 확정이에요", Color.white);
        }

        [MenuItem(GachaMenu + "모든 장비·스킬 하나씩 받기 (장착 시험)", false, 22)]
        static void GachaGrantAll()
        {
            if (!PlayingGame(out var game)) return;
            game.Gacha.GrantAllForTesting();
            game.UI.Toast("테스트: 모든 직업의 장비·스킬을 하나씩 받았어요", Color.white);
        }

        [MenuItem(GachaMenu + "소환 레벨·도감·천장·장착 초기화", false, 40)]
        static void GachaReset()
        {
            if (!PlayingGame(out var game)) return;
            game.Gacha.ResetForTesting();
            game.UI.Toast("소환 레벨, 도감, 천장, 장착을 처음 상태로 되돌렸어요", Color.white);
        }

        static bool PlayingGame(out GameManager game)
        {
            game = GameManager.Instance;
            if (Application.isPlaying && game != null) return true;
            Debug.Log("Play 중에 눌러 주세요.");
            return false;
        }

        static void RefreshRaid(string msg)
        {
            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.UI.Toast(msg, Color.white);
                GameManager.Instance.Raid.NotifyChanged(); // 열린 창 다시 그리기
            }
        }

        static void Write(ScriptableObject asset, string folder = DataFolder)
        {
            string path = folder + "/" + asset.name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
