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
        const string DungeonFolder = "Assets/Resources/Data/DailyDungeons";
        const string WeekendFolder = "Assets/Resources/Data/WeekendDungeons";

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
        [MenuItem(DayMenu + "일요일 (골드 던전)", false, 21)] static void DaySun() => SetDay(System.DayOfWeek.Sunday);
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
            game.SaveNow();
            game.UI.Toast("던전 입장 횟수와 이번 주 다이아 한도를 되돌렸어요", Color.white);
            Debug.Log("던전 입장 횟수와 다이아 주간 한도를 되돌렸어요.");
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
