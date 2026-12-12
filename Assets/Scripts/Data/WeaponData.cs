using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 강화 무기. 강화 레벨이 오를수록 파티 전체의 공격력/체력이 올라갑니다.
    /// 기본은 기획안대로 확률 없는 고정 강화예요 (골드만 있으면 100% 성공).
    /// Always Succeed 를 끄면 예전처럼 확률 강화(실패하면 골드만 사라짐)가 되는데, 그러면
    /// '강화형 확률 아이템'이 돼서 성공 확률과 규칙을 게임 안·홈페이지에 공개해야 해요.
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

        [Header("확률 없는 고정 강화 (켜 두면 항상 성공, 확률 공개 대상 아님)")]
        public bool alwaysSucceed = true;

        [Header("Always Succeed 를 껐을 때만: 성공 확률 = start - drop x 레벨 (최소 min)")]
        [Range(0f, 1f)] public float startSuccessRate = 1f;
        [Range(0f, 0.2f)] public float successDropPerLevel = 0.02f;
        [Range(0f, 1f)] public float minSuccessRate = 0.3f;

        public double Cost(int level) => System.Math.Ceiling(baseCost * System.Math.Pow(costGrowth, level));
        public float SuccessRate(int level) => alwaysSucceed ? 1f : Mathf.Max(minSuccessRate, startSuccessRate - successDropPerLevel * level);
        public double AttackMultiplier(int level) => 1.0 + level * attackPercentPerLevel / 100.0;
        public double HpMultiplier(int level) => 1.0 + level * hpPercentPerLevel / 100.0;
    }
}
