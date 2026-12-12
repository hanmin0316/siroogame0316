using System;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 영웅 성장 규칙: 영웅 레벨업(월요일 경험치 물약), 성급(수요일 성급 재료), 파티 무기 돌파(목요일 돌파 재료).
    /// 영웅별 값은 영웅 id 로 저장해서, 나중에 영웅이 늘어나도(영웅 소환) 그대로 쓸 수 있어요.
    /// 숫자만 바꾸면 밸런스가 바뀌어요. 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 Data/Growth 폴더에 생겨요.
    ///
    ///   영웅 능력치 배율 = (1 + 레벨 보너스 x (레벨-1)) x (1 + 성급 보너스 x 별 수)
    ///   무기 돌파 배율   = 1 + 돌파 보너스 x 돌파 단계 (파티 전체, 무기 강화 배율에 곱해져요)
    /// </summary>
    [CreateAssetMenu(fileName = "HeroGrowthTable", menuName = "IdleGacha/Hero Growth Table")]
    public class HeroGrowthTable : ScriptableObject
    {
        public const string ExpPotionId = "exp_potion";
        public const string StarShardId = "star_shard";
        public const string BreakthroughOreId = "breakthrough_ore";

        [Header("영웅 레벨 (월요일 경험치 물약)")]
        [Min(1)] public int maxLevel = 100;
        [Tooltip("별이 없을 때 올릴 수 있는 최고 레벨")]
        [Min(1)] public int baseLevelCap = 50;
        [Tooltip("별 하나마다 늘어나는 최고 레벨")]
        [Min(0)] public int levelCapPerStar = 10;
        [Tooltip("레벨 1당 그 영웅 공격력·체력 + (%)")]
        public float percentPerLevel = 5f;
        [Tooltip("레벨업 물약 = potionBase + 지금 레벨 / potionEveryLevels")]
        [Min(0)] public int potionBase = 2;
        [Min(1)] public int potionEveryLevels = 4;
        [Tooltip("레벨업 골드 = goldBase x goldGrowth^지금 레벨")]
        public double goldBase = 200;
        public float goldGrowth = 1.08f;

        [Header("성급 (수요일 성급 재료)")]
        [Tooltip("별 0→1, 1→2 … 에 드는 성급 재료. 개수가 최대 별 수예요")]
        public int[] starCosts = { 10, 20, 40, 60, 80 };
        [Tooltip("별 하나마다 그 영웅 공격력·체력 + (%)")]
        public float percentPerStar = 20f;

        [Header("무기 돌파 (목요일 돌파 재료 · 레이드)")]
        [Min(0)] public int maxBreakthrough = 20;
        [Tooltip("N단계 돌파에 필요한 무기 강화 = N x 이 값 (10 이면 1단계 +10, 2단계 +20 …)")]
        [Min(1)] public int weaponLevelPerStep = 10;
        [Tooltip("돌파 1단계마다 늘어나는 무기 최대 강화 단계")]
        [Min(0)] public int weaponCapPerStep = 10;
        [Tooltip("N단계 돌파 재료 = N x 이 값")]
        [Min(1)] public int orePerStep = 3;
        [Tooltip("돌파 1단계마다 파티 공격력·체력 + (%)")]
        public float percentPerStep = 15f;

        public int MaxStars => starCosts != null ? starCosts.Length : 0;

        public int LevelCap(int stars) => Mathf.Min(maxLevel, baseLevelCap + Mathf.Max(0, stars) * levelCapPerStar);
        public int PotionCost(int level) => potionBase + Mathf.Max(0, level) / Mathf.Max(1, potionEveryLevels);
        public double GoldCost(int level) => Math.Ceiling(goldBase * Math.Pow(goldGrowth, Mathf.Max(0, level)));
        public int StarCost(int stars) => stars >= 0 && stars < MaxStars ? starCosts[stars] : 0;

        /// <summary>N단계 돌파에 필요한 무기 강화 단계.</summary>
        public int BreakthroughWeaponLevel(int step) => Mathf.Max(1, step) * weaponLevelPerStep;
        public int BreakthroughOreCost(int step) => Mathf.Max(1, step) * orePerStep;

        public double LevelMultiplier(int level) => 1.0 + Mathf.Max(0, level - 1) * percentPerLevel / 100.0;
        public double StarMultiplier(int stars) => 1.0 + Mathf.Max(0, stars) * percentPerStar / 100.0;
        public double BreakthroughMultiplier(int step) => 1.0 + Mathf.Max(0, step) * percentPerStep / 100.0;

        public bool IsValid() => maxLevel > 0 && starCosts != null;
    }
}
