using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>저장되는 진행 상황. 필드를 추가해도 예전 저장은 기본값으로 읽힙니다.</summary>
    [Serializable]
    public class SaveData
    {
        // 계정 (처음 시작할 때 닉네임을 정해요. 비어 있으면 닉네임 정하기 창이 떠요)
        public string nickname = "";
        public int accountLevel = 1;  // 계정 레벨 (몬스터를 잡으면 경험치가 쌓여요)
        public double accountExp;     // 지금 레벨에서 모은 경험치

        // 첫 플레이 튜토리얼 (TutorialGuide). 끝내거나 건너뛰면 다시 안 나와요
        public bool tutorialDone;
        public string tutorialStep = ""; // 이어서 할 단계 id (TutorialSteps)

        public double gold;
        public long diamonds;
        public int stage = 1;
        public int bestStage = 1;
        public int weaponLevel;
        public int weaponFailStreak; // 무기 강화 연속 실패 횟수 (실패 보정용, 성공하면 0)
        public int weaponBreakthrough; // 무기 돌파 단계 (목요일 돌파 재료). 단계마다 최대 강화가 늘고 파티 능력치가 올라요

        // 영웅 성장 (영웅 id 별로 저장해서 영웅이 늘어나도 그대로 써요)
        public List<ItemCount> heroLevels = new List<ItemCount>(); // 영웅 id 별 레벨 (없으면 Lv.1)
        public List<ItemCount> heroStars = new List<ItemCount>();  // 영웅 id 별 별 개수 (없으면 0)
        public long lastSaveUtcTicks; // 오프라인 보상 계산용 (믿을 수 있는 게임 시각 GameClock.UtcNow 기준)

        // 아직 안 받은 방치 보상. 보상 창을 띄운 채 앱을 꺼도 다음에 켜면 다시 받을 수 있어요.
        public double pendingOfflineGold;
        public double pendingOfflineSeconds;

        // 성장 재료 (요일 던전 보상). JsonUtility 가 Dictionary 를 저장하지 못해 목록으로 둡니다.
        public List<ItemCount> materials = new List<ItemCount>();

        // 요일 던전
        public string dailyDungeonDate = "";   // 입장 횟수를 센 날짜 (기기 현지 날짜, yyyy-MM-dd)
        public int dailyDungeonEntriesUsed;     // 그날 쓴 입장 횟수
        public List<ItemCount> dailyDungeonBestTier = new List<ItemCount>(); // 던전 id 별 최고 클리어 단계 (소탕용)

        // 주말 던전
        public string weekendDungeonDate = "";   // 입장 횟수를 센 날짜 (yyyy-MM-dd)
        public int weekendDungeonEntriesUsed;     // 그날 쓴 입장 횟수
        public List<ItemCount> weekendDungeonBestTier = new List<ItemCount>(); // 던전 id 별 최고 클리어 단계
        public string weekendDiamondWeek = "";    // 다이아 한도를 센 주 (그 주 월요일 날짜)
        public long weekendDiamondsThisWeek;      // 이번 주 주말 던전에서 받은 다이아

        // 레이드 (한 주 = 한 시즌, 월요일 0시 초기화)
        public string raidWeek = "";              // 지금 시즌 (그 주 월요일 날짜)
        public int raidEntriesUsed;               // 이번 주 쓴 입장 횟수
        public double raidBestDamage;             // 역대 최고 피해량 (소탕용)
        public double raidSeasonScore;            // 이번 시즌 누적 피해량 (랭킹 점수)
        public double raidSeasonBaseline;         // 이번 시즌 가상 경쟁자 점수 기준값
        public string raidRankClaimedWeek = "";   // 마지막으로 랭킹 보상을 받은 시즌
        public string raidPrevWeek = "";          // 보상을 아직 안 받은 지난 시즌
        public double raidPrevScore;
        public double raidPrevBaseline;

        // 전투 배속 (1 = 보통, 2 = 2배속). 껐다 켜도 유지돼요.
        public int battleSpeed = 1;

        // 예전 버전의 음악/효과음 끄기 버튼 값 (지금은 아래 크기 값으로 옮겨서 써요. 옛 저장을 읽으려고 남겨 둬요)
        public bool musicMuted;
        public bool sfxMuted;

        // 설정 화면
        public int settingsVersion;        // 0 = 설정 화면 생기기 전 저장 (읽을 때 옛 값을 옮겨요). 저장할 때 1 로 써요
        public float bgmVolume = 1f;       // 배경음 크기 0~1 (0 = 꺼짐)
        public float sfxVolume = 1f;       // 효과음 크기 0~1 (0 = 꺼짐)
        public bool pushEnabled = true;    // 푸시 알림 받기
        public string language = "ko";     // 언어 (Loc.Languages 의 code)
        public List<string> redeemedCoupons = new List<string>(); // 이미 등록한 쿠폰 번호

        // 상점 (하루 구매 제한, 자정 초기화)
        public string shopDate = "";              // 구매 횟수를 센 날짜 (yyyy-MM-dd)
        public List<ItemCount> shopPurchases = new List<ItemCount>(); // 상품 id 별 오늘 산 횟수
        public List<string> unlocks = new List<string>(); // 영구 해금한 기능 (예: battle_speed = 2배속 이용권)

        // 장비 창
        public List<StringPair> heroLooks = new List<StringPair>();   // "영웅id/칸" → 고른 꾸미기 id
        public List<string> unlockedLooks = new List<string>();        // 다이아로 연 꾸미기 id
        public List<ItemCount> gearLevels = new List<ItemCount>();     // 장비 id 별 강화 레벨
        public List<ItemCount> skillLevels = new List<ItemCount>();    // 스킬 id 별 레벨 (0 = 아직 안 배움)

        // 소환 (장비·스킬). 소환 id(equipment, skill) 별로 따로 세요
        public List<ItemCount> gachaPulls = new List<ItemCount>();      // 소환 id 별 누적 소환 횟수 (= 소환 레벨 경험치)
        public List<ItemCount> gachaPity = new List<ItemCount>();       // 소환 id 별 신화 없이 소환한 횟수 (천장 카운트)
        public List<ItemCount> gachaItems = new List<ItemCount>();      // 아이템 id 별 별(★) 개수 (0 = 아직 없음)
        public List<StringPair> gachaEquipped = new List<StringPair>(); // 장비 창 칸 id(knight_weapon1 …) → 장착한 소환 아이템 id
        public List<ItemCount> gachaLevels = new List<ItemCount>();      // 소환 스킬 id 별 레벨 (없으면 Lv.1)

        // 퀘스트 (일일·주간·월간). 키가 앞으로 넘어가면 그 기간 진행을 지워요 (한국 0시 기준)
        public string questDayKey = "";    // 일일 퀘스트를 센 날 (yyyy-MM-dd)
        public string questWeekKey = "";   // 주간 퀘스트를 센 주 (그 주 월요일 날짜)
        public string questMonthKey = "";  // 월간 퀘스트를 센 달 (yyyy-MM)
        public List<ItemCount> questProgress = new List<ItemCount>(); // 퀘스트 id 별 진행 횟수
        public List<string> questClaimed = new List<string>();        // 이번 기간에 보상을 받은 퀘스트 id

        // 서버 다이아 지갑 (서버 모드): 아직 서버가 확인하지 않은 다이아 받기. 인터넷이 되면 보내요.
        public List<DiamondEarn> pendingDiamondEarns = new List<DiamondEarn>();

        // 출석 이벤트
        public int attendanceDay;             // 이번 출석부에서 받은 칸 수 (마지막 칸까지 받으면 다음 날 1칸부터)
        public string attendanceDate = "";    // 마지막으로 출석 보상을 받은 날 (yyyy-MM-dd)

        public static string GetString(List<StringPair> list, string key)
        {
            foreach (var e in list) if (e.key == key) return e.value;
            return null;
        }

        public static void SetString(List<StringPair> list, string key, string value)
        {
            foreach (var e in list)
            {
                if (e.key == key) { e.value = value; return; }
            }
            list.Add(new StringPair { key = key, value = value });
        }

        public static double Get(List<ItemCount> list, string id)
        {
            foreach (var e in list) if (e.id == id) return e.amount;
            return 0;
        }

        public static void Set(List<ItemCount> list, string id, double amount)
        {
            foreach (var e in list)
            {
                if (e.id == id) { e.amount = amount; return; }
            }
            list.Add(new ItemCount { id = id, amount = amount });
        }
    }

    /// <summary>저장용 (id, 개수) 한 쌍.</summary>
    [Serializable]
    public class ItemCount
    {
        public string id;
        public double amount;
    }

    /// <summary>서버에 보낼 다이아 받기 한 건 (id 로 같은 요청을 두 번 받지 않게 해요).</summary>
    [Serializable]
    public class DiamondEarn
    {
        public string id;
        public string source;  // quest_daily, attendance, weekend, raid_tier, iap, dev …
        public long amount;
        public string @ref = "";  // 결제 상품 id 등
    }

    /// <summary>저장용 (키, 글자) 한 쌍.</summary>
    [Serializable]
    public class StringPair
    {
        public string key;
        public string value;
    }

    /// <summary>PlayerPrefs 에 JSON 으로 저장합니다. (프로토타입용, 나중에 서버 저장으로 교체 가능)</summary>
    public static class SaveSystem
    {
        const string Key = "idlegacha_save_v1";

        public static SaveData Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                if (data == null) return new SaveData();
                if (data.stage < 1) data.stage = 1;
                if (data.nickname == null) data.nickname = "";
                if (data.tutorialStep == null) data.tutorialStep = "";
                if (data.accountLevel < 1) data.accountLevel = 1;
                if (double.IsNaN(data.accountExp) || data.accountExp < 0) data.accountExp = 0;
                if (data.bestStage < data.stage) data.bestStage = data.stage;
                if (data.materials == null) data.materials = new List<ItemCount>();
                if (data.heroLevels == null) data.heroLevels = new List<ItemCount>();
                if (data.heroStars == null) data.heroStars = new List<ItemCount>();
                if (data.weaponBreakthrough < 0) data.weaponBreakthrough = 0;
                if (data.dailyDungeonBestTier == null) data.dailyDungeonBestTier = new List<ItemCount>();
                if (data.dailyDungeonDate == null) data.dailyDungeonDate = "";
                if (data.weekendDungeonBestTier == null) data.weekendDungeonBestTier = new List<ItemCount>();
                if (data.weekendDungeonDate == null) data.weekendDungeonDate = "";
                if (data.weekendDiamondWeek == null) data.weekendDiamondWeek = "";
                if (data.raidWeek == null) data.raidWeek = "";
                if (data.raidRankClaimedWeek == null) data.raidRankClaimedWeek = "";
                if (data.raidPrevWeek == null) data.raidPrevWeek = "";
                if (data.battleSpeed < 1) data.battleSpeed = 1;
                if (double.IsNaN(data.pendingOfflineGold) || data.pendingOfflineGold < 0) data.pendingOfflineGold = 0;
                if (double.IsNaN(data.pendingOfflineSeconds) || data.pendingOfflineSeconds < 0) data.pendingOfflineSeconds = 0;
                if (data.shopDate == null) data.shopDate = "";
                if (data.shopPurchases == null) data.shopPurchases = new List<ItemCount>();
                if (data.heroLooks == null) data.heroLooks = new List<StringPair>();
                if (data.unlockedLooks == null) data.unlockedLooks = new List<string>();
                if (data.gearLevels == null) data.gearLevels = new List<ItemCount>();
                if (data.skillLevels == null) data.skillLevels = new List<ItemCount>();
                if (data.unlocks == null) data.unlocks = new List<string>();
                if (data.gachaPulls == null) data.gachaPulls = new List<ItemCount>();
                if (data.gachaPity == null) data.gachaPity = new List<ItemCount>();
                if (data.gachaItems == null) data.gachaItems = new List<ItemCount>();
                if (data.gachaEquipped == null) data.gachaEquipped = new List<StringPair>();
                if (data.gachaLevels == null) data.gachaLevels = new List<ItemCount>();
                if (data.questDayKey == null) data.questDayKey = "";
                if (data.questWeekKey == null) data.questWeekKey = "";
                if (data.questMonthKey == null) data.questMonthKey = "";
                if (data.questProgress == null) data.questProgress = new List<ItemCount>();
                if (data.questClaimed == null) data.questClaimed = new List<string>();
                if (data.attendanceDate == null) data.attendanceDate = "";
                if (data.pendingDiamondEarns == null) data.pendingDiamondEarns = new List<DiamondEarn>();
                if (data.attendanceDay < 0) data.attendanceDay = 0;
                MigrateSettings(data);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장 데이터를 읽지 못해 새로 시작합니다: " + e.Message);
                return new SaveData();
            }
        }

        /// <summary>설정 값 정리. 설정 화면이 생기기 전 저장이면 예전 켜기/끄기를 크기로 옮겨요.</summary>
        static void MigrateSettings(SaveData data)
        {
            if (data.settingsVersion < 1)
            {
                data.bgmVolume = data.musicMuted ? 0f : 1f;
                data.sfxVolume = data.sfxMuted ? 0f : 1f;
                data.pushEnabled = true;
                data.settingsVersion = 1;
            }
            data.musicMuted = false;
            data.sfxMuted = false;
            data.bgmVolume = float.IsNaN(data.bgmVolume) ? 1f : Mathf.Clamp01(data.bgmVolume);
            data.sfxVolume = float.IsNaN(data.sfxVolume) ? 1f : Mathf.Clamp01(data.sfxVolume);
            if (string.IsNullOrEmpty(data.language)) data.language = "ko";
            if (data.redeemedCoupons == null) data.redeemedCoupons = new List<string>();
        }

        public static void Save(SaveData data)
        {
            data.settingsVersion = 1; // 이 버전으로 저장했다는 표시 (다음에 읽을 때 옛 값 옮기기를 건너뛰어요)
            data.lastSaveUtcTicks = GameClock.UtcNow.Ticks; // 폰 시계가 아니라 게임 시각 (시계 조작 방지)
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>서버에서 받은 저장(JSON)으로 폰 저장을 바꿔요 (다른 기기에서 이어 하기). 읽을 수 없는 JSON 이면 false.</summary>
        public static bool ReplaceWithJson(string json)
        {
            try
            {
                if (JsonUtility.FromJson<SaveData>(json) == null) return false;
            }
            catch (Exception)
            {
                return false;
            }
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            return true;
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
