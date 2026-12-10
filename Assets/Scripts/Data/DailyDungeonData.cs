using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 요일 던전 하나 (예: 월요일 경험치 동굴). 열리는 요일, 나오는 몬스터, 주는 성장 재료를 정합니다.
    /// 인스펙터에서 숫자만 바꾸면 밸런스가 바뀝니다.
    /// </summary>
    [CreateAssetMenu(fileName = "DailyDungeon", menuName = "IdleGacha/Daily Dungeon")]
    public class DailyDungeonData : ScriptableObject
    {
        public string id = "dungeon";
        public string displayName = "던전";
        [Tooltip("이 던전이 열리는 요일")]
        public DayOfWeek day = DayOfWeek.Monday;
        public Color themeColor = Color.white;

        [Header("보상 재료")]
        [Tooltip("저장 데이터에 쓰는 재료 id. 다른 던전과 겹치지 않게")]
        public string materialId = "material";
        public string materialName = "재료";
        [Tooltip("1단계 클리어 시 받는 개수")]
        [Min(1)] public double baseReward = 5;
        [Tooltip("단계가 하나 오를 때마다 곱해지는 보상 배율")]
        [Min(1f)] public float rewardGrowthPerTier = 1.3f;

        [Header("몬스터")]
        public List<MonsterData> monsters = new List<MonsterData>();
        public MonsterData boss;
        [Min(0)] public int normalWaves = 2;       // 일반 웨이브 수 (마지막에 보스 웨이브 1개 추가)
        [Min(1)] public int monstersPerWave = 3;
        [Tooltip("같은 진행도의 기본 사냥보다 얼마나 단단한지 (1 = 같음)")]
        [Min(0.1f)] public float hpMultiplier = 1.3f;
        [Min(0.1f)] public float attackMultiplier = 1.2f;
        public float bossHpMultiplier = 10f;
        public float bossAttackMultiplier = 2f;
        public float bossSizeMultiplier = 1.8f;

        public double Reward(int tier) => Math.Floor(baseReward * Math.Pow(rewardGrowthPerTier, Mathf.Max(0, tier - 1)));

        public bool IsValid() => monsters != null && monsters.Count > 0 && boss != null && !string.IsNullOrEmpty(materialId);
    }
}
