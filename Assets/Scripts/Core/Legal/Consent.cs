using System;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 첫 실행 동의 기록 (이 기기에 저장).
    ///   · 필수: 이용약관, 개인정보 수집·이용, 만 14세 이상 → 셋 다 동의해야 [게스트로 시작] 이 켜져요.
    ///   · 선택: 광고성 알림(이벤트·혜택). 동의·철회한 날짜를 같이 남겨요 (정보통신망법: 결과와 날짜를 알려 줘야 해요).
    /// 동의하기 전에는 서버 계정을 만들지 않아요 (<see cref="UgsClient"/> 가 <see cref="Accepted"/> 를 봐요).
    /// 약관을 크게 바꿔서 다시 동의를 받아야 하면 <see cref="PolicyVersion"/> 을 올리면 돼요. 그러면 다음 실행 때 동의 창이 다시 떠요.
    /// 계정 탈퇴 때는 기기 데이터와 함께 지워져서, 다시 시작하면 처음부터 동의를 받아요.
    /// </summary>
    public static class Consent
    {
        /// <summary>지금 약관·개인정보처리방침 판. 내용을 크게 바꾸면 올려요 (예: "2027-06").</summary>
        public const string PolicyVersion = "2027-01";

        const string VersionKey = "idlegacha_consent_version";
        const string AtKey = "idlegacha_consent_at";
        const string MarketingKey = "idlegacha_marketing_push";
        const string MarketingAtKey = "idlegacha_marketing_push_at";

        /// <summary>지금 판의 필수 항목에 동의했는지.</summary>
        public static bool Accepted => PlayerPrefs.GetString(VersionKey, "") == PolicyVersion;

        /// <summary>필수 항목에 동의한 날짜 (yyyy-MM-dd HH:mm). 없으면 빈 글자.</summary>
        public static string AcceptedAt => PlayerPrefs.GetString(AtKey, "");

        /// <summary>광고성 알림(선택)에 동의했는지.</summary>
        public static bool MarketingPush => PlayerPrefs.GetInt(MarketingKey, 0) == 1;

        /// <summary>광고성 알림에 동의하거나 철회한 날짜.</summary>
        public static string MarketingPushAt => PlayerPrefs.GetString(MarketingAtKey, "");

        /// <summary>방금 필수 항목에 동의했을 때 (서버 로그인 시작 등).</summary>
        public static event Action AcceptedNow;

        /// <summary>필수 항목 동의 + 선택 항목(광고성 알림) 동의 여부를 저장해요.</summary>
        public static void Accept(bool marketingPush)
        {
            PlayerPrefs.SetString(VersionKey, PolicyVersion);
            PlayerPrefs.SetString(AtKey, Stamp());
            SetMarketingPush(marketingPush);
            AcceptedNow?.Invoke();
        }

        /// <summary>광고성 알림 동의를 바꾸고, 바꾼 날짜를 돌려줘요.</summary>
        public static string SetMarketingPush(bool on)
        {
            string at = Stamp();
            PlayerPrefs.SetInt(MarketingKey, on ? 1 : 0);
            PlayerPrefs.SetString(MarketingAtKey, at);
            PlayerPrefs.Save();
            return at;
        }

        static string Stamp() => GameClock.Now.ToString("yyyy-MM-dd HH:mm");
    }

    /// <summary>
    /// 서버 없이(local) 돌 때 쓰는 이 기기의 회원번호(PID). 서버 모드에서는 서버 계정 id 를 써요 (<see cref="GameBackend.PlayerId"/>).
    /// 처음 물어볼 때 임의의 글자로 만들어 이 기기에 저장해요. 문의·환불 때 이 번호로 계정을 찾아요.
    /// </summary>
    public static class LocalPlayerId
    {
        const string Key = "idlegacha_local_pid";

        public static string Get()
        {
            string id = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(id))
            {
                id = "G" + Guid.NewGuid().ToString("N").Substring(0, 15).ToUpperInvariant();
                PlayerPrefs.SetString(Key, id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }
}
