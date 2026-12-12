using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 강화 무기. 강화 레벨이 오를수록 파티 전체의 공격력/체력이 올라갑니다.
    /// 강화는 확률형이라 실패하면 골드만 사라집니다 (레벨은 유지).
    /// '강화형 확률 아이템'이라 성공 확률과 실패 보정 규칙을 게임 안(무기 카드의 확률 버튼)과
    /// 홈페이지에 공개해야 해요. 공개 화면은 이 숫자에서 바로 그려서 숫자를 바꾸면 같이 바뀌어요.
    /// 실패 보정: 실패할 때마다 다음 시도 성공 확률이 failBonusPerFail 만큼 올라가고, 성공하면 처음으로 돌아가요.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "IdleGacha/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string id = "weapon";
        public string displayName = "견습 기사의 검";
        [Min(1)] public int maxLevel = 100;

        [Header("강화 1회당 파티 능력치 증가 (%)")]
        public float attackPercentPerLevel = 10f;
        public float hpPercentPerLevel = 5f;

        [Header("강화 비용 = baseCost x costGrowth^레벨")]
        public double baseCost = 50;
        public float costGrowth = 1.13f;

        [Header("확률 없는 고정 강화 (켜면 항상 성공, 확률 공개 대상 아님)")]
        public bool alwaysSucceed = false;

        [Header("기본 성공 확률 = start - drop x 레벨 (최소 min)")]
        [Range(0f, 1f)] public float startSuccessRate = 1f;
        [Range(0f, 0.2f)] public float successDropPerLevel = 0.02f;
        [Range(0f, 1f)] public float minSuccessRate = 0.3f;

        [Header("실패 보정: 실패 1번마다 다음 성공 확률 + (성공하면 초기화)")]
        [Range(0f, 0.5f)] public float failBonusPerFail = 0.05f;

        public double Cost(int level) => System.Math.Ceiling(baseCost * System.Math.Pow(costGrowth, level));
        /// <summary>기본 성공 확률 (실패 보정 없이).</summary>
        public float SuccessRate(int level) => alwaysSucceed ? 1f : Mathf.Clamp01(Mathf.Max(minSuccessRate, startSuccessRate - successDropPerLevel * level));

        /// <summary>실패 보정까지 더한 이번 시도의 성공 확률 (최대 100%).</summary>
        public float SuccessRate(int level, int failStreak)
        {
            float rate = SuccessRate(level) + Mathf.Max(0, failStreak) * failBonusPerFail;
            return rate >= 0.9999f ? 1f : rate; // 소수점 오차로 99.99999% 가 되지 않게 (확정 시도는 반드시 성공)
        }

        /// <summary>실패 보정으로 100% 가 되기까지 최대 몇 번 실패할 수 있는지 (그 다음 시도는 반드시 성공). 보정이 없으면 -1.</summary>
        public int MaxFailsBeforeGuarantee(int level)
        {
            float rate = SuccessRate(level);
            if (rate >= 1f) return 0;
            if (failBonusPerFail <= 0f) return -1;
            return Mathf.CeilToInt((1f - rate) / failBonusPerFail - 0.0001f);
        }
        public double AttackMultiplier(int level) => 1.0 + level * attackPercentPerLevel / 100.0;
        public double HpMultiplier(int level) => 1.0 + level * hpPercentPerLevel / 100.0;
    }
}
