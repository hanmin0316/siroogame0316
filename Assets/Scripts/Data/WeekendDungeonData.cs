using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    public enum WeekendRewardType
    {
        Diamond, // 토요일: 다이아 (가챠 재화)
        Gold     // 일요일: 골드
    }

    /// <summary>
    /// 주말 던전 하나 (토: 다이아 던전, 일: 골드 던전). 열리는 요일, 몬스터, 보상을 정합니다.
    /// 인스펙터에서 숫자만 바꾸면 밸런스가 바뀝니다.
    /// </summary>
    [CreateAssetMenu(fileName = "WeekendDungeon", menuName = "IdleGacha/Weekend Dungeon")]
    public class WeekendDungeonData : ScriptableObject
    {
        public string id = "weekend";
        public string displayName = "주말 던전";
        [Tooltip("이 던전이 열리는 요일 (토요일 또는 일요일)")]
        public DayOfWeek day = DayOfWeek.Saturday;
        public Color themeColor = Color.white;

        [Header("보상")]
        public WeekendRewardType rewardType = WeekendRewardType.Diamond;
        [Tooltip("1단계 클리어 시 받는 양. 골드 던전은 여기에 그 단계 스테이지의 골드 배율이 곱해져요")]
        [Min(1)] public double baseReward = 200;
        [Tooltip("단계가 하나 오를 때마다 곱해지는 보상 배율")]
        [Min(1f)] public float rewardGrowthPerTier = 1.15f;

        [Header("몬스터")]
        public List<MonsterData> monsters = new List<MonsterData>();
        public MonsterData boss;
        [Min(0)] public int normalWaves = 2;       // 일반 웨이브 수 (마지막에 보스 웨이브 1개 추가)
        [Min(1)] public int monstersPerWave = 3;
        [Tooltip("같은 진행도의 기본 사냥보다 얼마나 단단한지 (1 = 같음)")]
        [Min(0.1f)] public float hpMultiplier = 1.4f;
        [Min(0.1f)] public float attackMultiplier = 1.25f;
        public float bossHpMultiplier = 10f;
        public float bossAttackMultiplier = 2f;
        public float bossSizeMultiplier = 1.8f;

        public string RewardName => rewardType == WeekendRewardType.Diamond ? "다이아" : "골드";

        /// <summary>단계별 기본 보상 (다이아 주간 한도는 매니저에서 따로 적용).</summary>
        public double Reward(int tier, StageTable stageTable, int equivalentStage)
        {
            double amount = baseReward * Math.Pow(rewardGrowthPerTier, Mathf.Max(0, tier - 1));
            if (rewardType == WeekendRewardType.Gold && stageTable != null) amount *= stageTable.GoldScale(equivalentStage);
            return Math.Floor(amount);
        }

        public bool IsValid() => monsters != null && monsters.Count > 0 && boss != null;
    }
}
