using System;
using System.Globalization;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 게임에서 쓰는 "지금 시각"과 "오늘 요일".
    ///
    /// 폰 시계를 바꿔서 던전 입장·상점·다이아를 다시 채우는 걸 막으려고, 폰 시계를 그대로 믿지 않아요.
    ///   1. 인터넷 시간: TimeSync 가 인터넷(구글 등)에서 진짜 시각을 받아 오면 그 시각을 기준으로 써요.
    ///      그 뒤로는 폰 시계가 아니라 "앱이 켜진 뒤 흐른 시간"(바꿀 수 없음)만 더해요.
    ///   2. 인터넷이 없을 때: 마지막으로 저장한 시각에서 앱을 켜 둔 시간만큼만 흘러요.
    ///      그래서 인터넷 없이 폰 시계만 바꿔서는 날짜가 넘어가지 않아요 (새 날 초기화는 인터넷이 연결되면 받아요).
    ///   3. 날짜·주는 앞으로만 가요 (IsAfter). 시계를 미래로 돌렸다 되돌려도 또 초기화되지 않아요.
    ///   4. 초기화 기준은 폰의 시간대가 아니라 한국 시간(UTC+9) 자정이에요. 시간대를 바꿔도 날짜가 안 바뀌어요.
    ///
    /// 테스트할 때는 에디터 메뉴 IdleGacha > 테스트 요일 로 요일만 바꿔 볼 수 있어요.
    /// 요일 바꾸기는 에디터와 개발용 빌드에서만 먹히고, 정식 출시 빌드에서는 무시됩니다.
    /// ⚠️ 서버가 생기면 서버 시각을 SetNetworkTime 으로 넣어 주면 돼요. 폰 안의 저장 파일을 직접 고치는 건 서버 저장이 있어야 막을 수 있어요.
    /// </summary>
    public static class GameClock
    {
        const string OverrideKey = "idlegacha_debug_day_override";

        /// <summary>하루·한 주가 바뀌는 기준 시간대. 한국 시간(UTC+9) 자정.</summary>
        public static readonly TimeSpan ResetUtcOffset = TimeSpan.FromHours(9);

        static bool synced;
        static DateTime syncedUtc;
        static double syncedAt;

        static bool hasBase;
        static DateTime baseUtc;
        static double baseAt;

        static double Realtime => Time.realtimeSinceStartupAsDouble;

        /// <summary>에디터에서 Play 를 다시 누를 때 지난 Play 의 시각이 남지 않도록.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            synced = false;
            hasBase = false;
            Synced = null;
        }

        /// <summary>인터넷 시간을 받아 와서 지금 시각을 믿을 수 있는지.</summary>
        public static bool IsSynced => synced;

        /// <summary>인터넷 시간을 받아 오면 호출 (방치 보상 지급, 창 갱신용).</summary>
        public static event Action Synced;

        /// <summary>믿을 수 있는 지금 시각 (UTC).</summary>
        public static DateTime UtcNow
        {
            get
            {
                if (synced) return syncedUtc.AddSeconds(Realtime - syncedAt);
                if (hasBase) return baseUtc.AddSeconds(Realtime - baseAt);
                return DateTime.UtcNow; // 처음 설치 + 인터넷 없음: 이때만 폰 시계를 써요
            }
        }

        /// <summary>게임 기준 지금 시각 (한국 시간). 날짜·요일·초기화 계산에 써요.</summary>
        public static DateTime Now => DateTime.SpecifyKind(UtcNow + ResetUtcOffset, DateTimeKind.Unspecified);

        /// <summary>앱을 켤 때: 마지막으로 저장한 (믿을 수 있는) 시각에서 시작해요.</summary>
        public static void InitFromSave(long lastSaveUtcTicks)
        {
            if (lastSaveUtcTicks <= 0 || hasBase || synced) return;
            baseUtc = new DateTime(lastSaveUtcTicks, DateTimeKind.Utc);
            baseAt = Realtime;
            hasBase = true;
        }

        /// <summary>인터넷(또는 나중에 서버)에서 받은 진짜 시각을 넣어요.</summary>
        public static void SetNetworkTime(DateTime serverUtc)
        {
            syncedUtc = DateTime.SpecifyKind(serverUtc, DateTimeKind.Utc);
            syncedAt = Realtime;
            synced = true;
            Synced?.Invoke();
            DayChanged?.Invoke(); // 날짜가 넘어갔을 수 있으니 열려 있는 창을 갱신해요
        }

        /// <summary>앱이 백그라운드로 갈 때: 다시 돌아오면 인터넷 시간을 새로 받아야 해요.</summary>
        public static void MarkUnsynced()
        {
            baseUtc = UtcNow;
            baseAt = Realtime;
            hasBase = true;
            synced = false;
        }

        /// <summary>날짜 열쇠 (yyyy-MM-dd, 한국 시간). 글자 순서 = 날짜 순서.</summary>
        public static string DateKey() => DateKey(Now);

        static string DateKey(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// current 가 stored 보다 뒤(미래)인지. 비어 있으면 true.
        /// 날짜·주가 앞으로 갈 때만 초기화해서, 시계를 되돌렸다가 다시 맞춰도 또 초기화되지 않게 해요.
        /// </summary>
        public static bool IsAfter(string current, string stored)
        {
            if (string.IsNullOrEmpty(stored)) return true;
            return string.CompareOrdinal(current, stored) > 0;
        }

        static bool OverrideAllowed => Application.isEditor || Debug.isDebugBuild;

        /// <summary>테스트용으로 정한 요일. 없으면 null.</summary>
        public static DayOfWeek? DayOverride
        {
            get
            {
                if (!OverrideAllowed) return null;
                int v = PlayerPrefs.GetInt(OverrideKey, -1);
                if (v < 0 || v > 6) return null;
                return (DayOfWeek)v;
            }
            set
            {
                if (value.HasValue) PlayerPrefs.SetInt(OverrideKey, (int)value.Value);
                else PlayerPrefs.DeleteKey(OverrideKey);
                PlayerPrefs.Save();
                DayChanged?.Invoke();
            }
        }

        /// <summary>테스트 요일이 바뀌면 호출 (열려 있는 창 갱신용)</summary>
        public static event Action DayChanged;

        public static bool IsOverridden => DayOverride.HasValue;

        public static DayOfWeek Today => DayOverride ?? Now.DayOfWeek;

        public static string KoreanDay(DayOfWeek day)
        {
            string[] names = { "일", "월", "화", "수", "목", "금", "토" };
            return names[(int)day];
        }

        /// <summary>이번 주 월요일 날짜 (yyyy-MM-dd). 주간 한도를 셀 때 씁니다.</summary>
        public static string WeekKey()
        {
            var today = Now.Date;
            int sinceMonday = ((int)today.DayOfWeek + 6) % 7; // 월=0 … 일=6
            return DateKey(today.AddDays(-sinceMonday));
        }
    }
}
