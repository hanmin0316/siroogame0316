using System;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 게임에서 쓰는 "오늘 요일". 평소에는 기기 시계를 따르고,
    /// 테스트할 때는 에디터 메뉴 IdleGacha > 테스트 요일 로 요일만 바꿔 볼 수 있어요.
    /// 요일 바꾸기는 에디터와 개발용 빌드에서만 먹히고, 정식 출시 빌드에서는 무시됩니다.
    /// (입장 횟수 초기화 같은 날짜 계산은 항상 진짜 날짜를 씁니다.)
    /// </summary>
    public static class GameClock
    {
        const string OverrideKey = "idlegacha_debug_day_override";

        public static DateTime Now => DateTime.Now; // 기기 현지 시각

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
            return today.AddDays(-sinceMonday).ToString("yyyy-MM-dd");
        }
    }
}
