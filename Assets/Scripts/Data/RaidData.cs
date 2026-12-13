using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>레이드 보상 한 단계: 이만큼 피해를 주면 이 보상을 받아요.</summary>
    [Serializable]
    public class RaidRewardTier
    {
        [Tooltip("이 단계에 필요한 누적 피해량")]
        public double damage = 100;
        [Tooltip("무기 돌파 재료 개수")]
        [Min(0)] public int material = 1;
        [Min(0)] public int diamonds = 10;
    }

    /// <summary>주간 랭킹 보상 한 구간: maxRank 위 이내면 이 보상을 받아요.</summary>
    [Serializable]
    public class RaidRankReward
    {
        [Tooltip("이 순위 이내 (예: 3 이면 2~3위 구간, 위 구간보다 커야 함)")]
        [Min(1)] public int maxRank = 1;
        [Min(0)] public int diamonds = 100;
        [Min(0)] public int material = 5;
    }

    /// <summary>
    /// 레이드 규칙과 보스. 제한 시간 동안 보스에게 준 피해량으로 보상 단계가 정해져요 (이기고 지는 구조가 아님).
    /// 한 주에 entriesPerWeek 번 들어갈 수 있고, 월요일 0시에 초기화돼요.
    /// 인스펙터에서 숫자만 바꾸면 밸런스가 바뀝니다.
    /// </summary>
    [CreateAssetMenu(fileName = "Raid", menuName = "IdleGacha/Raid")]
    public class RaidData : ScriptableObject
    {
        /// <summary>기본값이 바뀔 때 올려요. 예전 버전으로 만든 에셋은 새 기본값으로 바꿔 써요.</summary>
        public const int CurrentVersion = 2;
        [Tooltip("데이터 버전. CurrentVersion 보다 낮으면 실행할 때 새 기본값을 써요 (직접 고친 에셋을 쓰려면 이 값을 CurrentVersion 으로)")]
        public int version; // 예전 에셋에는 이 칸이 없어서 0 으로 읽혀요

        public string id = "raid";
        public string displayName = "레이드";
        public Color themeColor = new Color(0.85f, 0.35f, 1f);

        [Header("입장")]
        [Tooltip("기본 사냥 최고 스테이지가 이 번호 이상이면 열려요 (11 = 2-1)")]
        [Min(1)] public int unlockStage = 11;
        [Tooltip("한 주(월~일)에 들어갈 수 있는 횟수. 월요일 0시에 초기화")]
        [Min(1)] public int entriesPerWeek = 2;
        [Tooltip("한 판의 제한 시간 (초)")]
        [Min(5f)] public float timeLimitSeconds = 30f;

        [Header("보스")]
        public MonsterData boss;
        [Tooltip("보스 공격력 = 보스 기본 공격력 x 최고 스테이지 공격 배율 x 이 값")]
        [Min(0.1f)] public float bossAttackMultiplier = 1.5f;
        [Tooltip("이 단계에 도달하면 보스가 더 이상 죽지 않아요 (불사). 보스 체력 = 이 단계 피해량.\n"
                 + "그 뒤로는 시간이 끝나거나 파티가 쓰러질 때까지 피해량이 끝없이 쌓여 랭킹 점수가 돼요. 0이면 끔")]
        [Min(0)] public int immortalFromTier = 10;
        [Tooltip("불사를 끈 경우(immortalFromTier = 0)에만: 보스 체력 = 마지막 보상 단계 피해량 x 이 값")]
        [Min(1f)] public float bossHpOverTopTier = 1.5f;
        public float bossSizeMultiplier = 2.4f;

        [Header("보상")]
        [Tooltip("돌파 재료 id (요일 던전 목요일 '대장간 유적'과 같은 재료)")]
        public string materialId = "breakthrough_ore";
        public string materialName = "무기 돌파 재료";
        [Tooltip("피해량이 낮은 단계부터 높은 단계 순서로")]
        public List<RaidRewardTier> tiers = new List<RaidRewardTier>();

        [Header("주간 랭킹 (월~토 시즌, 일요일 정산)")]
        [Tooltip("랭킹에 함께 나오는 다른 참가자 수 (서버가 생기기 전까지는 가상의 경쟁자)")]
        [Min(1)] public int rankingRivals = 29;
        [Tooltip("순위가 높은 구간부터 순서대로. 마지막 구간 밖이면 보상 없음")]
        public List<RaidRankReward> rankRewards = new List<RaidRankReward>();

        public int TierCount => tiers.Count;

        /// <summary>순위(1부터)에 맞는 랭킹 보상. 구간 밖이면 null.</summary>
        public RaidRankReward RankReward(int rank)
        {
            if (rank < 1) return null;
            foreach (var r in rankRewards)
            {
                if (rank <= r.maxRank) return r;
            }
            return null;
        }

        /// <summary>이 피해량으로 도달한 단계 (1부터). 1단계에도 못 미치면 0.</summary>
        public int TierFor(double damage)
        {
            int tier = 0;
            for (int i = 0; i < tiers.Count; i++)
            {
                if (damage >= tiers[i].damage) tier = i + 1;
                else break;
            }
            return tier;
        }

        /// <summary>단계(1부터)의 보상. 0이면 null.</summary>
        public RaidRewardTier Reward(int tier) => tier >= 1 && tier <= tiers.Count ? tiers[tier - 1] : null;

        /// <summary>보스가 불사가 되는 단계 (1부터). 0이면 불사 없음.</summary>
        public int ImmortalTier => immortalFromTier >= 1 && immortalFromTier <= tiers.Count ? immortalFromTier : 0;

        /// <summary>불사가 켜져 있으면 불사 단계 피해량 = 보스 체력 (체력바가 그 단계까지의 진행도).</summary>
        public double BossHp
        {
            get
            {
                if (tiers.Count == 0) return 1000;
                if (ImmortalTier > 0) return tiers[ImmortalTier - 1].damage;
                return tiers[tiers.Count - 1].damage * bossHpOverTopTier;
            }
        }

        public bool IsValid() => boss != null && tiers != null && tiers.Count > 0 && !string.IsNullOrEmpty(materialId);
    }
}
