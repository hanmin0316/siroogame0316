using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 주말 던전 전체 규칙: 토/일 던전 목록, 하루 입장 횟수, 단계(난이도) 개방 조건, 다이아 주간 한도.
    /// 단계 N 은 기본 사냥 최고 스테이지가 UnlockStage(N) 이상이면 열리고, 그 스테이지 수준의 몬스터가 나옵니다.
    /// </summary>
    [CreateAssetMenu(fileName = "WeekendDungeonTable", menuName = "IdleGacha/Weekend Dungeon Table")]
    public class WeekendDungeonTable : ScriptableObject
    {
        public List<WeekendDungeonData> dungeons = new List<WeekendDungeonData>();

        [Tooltip("하루 입장 횟수 (요일 던전과 따로 셈, 자정에 초기화)")]
        [Min(1)] public int entriesPerDay = 3;
        [Min(1)] public int maxTier = 10;
        [Tooltip("단계 하나가 열리는 데 필요한 기본 사냥 스테이지 간격 (10 이면 1단계=1스테이지, 2단계=11스테이지 …)")]
        [Min(1)] public int stagesPerTier = 10;

        [Header("다이아 주간 한도 (유료 다이아 가치 보호)")]
        [Tooltip("소환 1회에 드는 다이아. 게임에서는 장비 소환 1회 가격을 먼저 써요 (소환 가격이 없을 때만 이 값)")]
        [Min(1)] public int diamondsPerSummon = 50;
        [Tooltip("주말 던전에서 한 주(월~일)에 받을 수 있는 다이아 = 소환 몇 회분")]
        [Min(0)] public int weeklyDiamondCapSummons = 5;

        public long WeeklyDiamondCap => (long)diamondsPerSummon * weeklyDiamondCapSummons;

        public int UnlockStage(int tier) => 1 + (Mathf.Max(1, tier) - 1) * stagesPerTier;

        /// <summary>최고 스테이지 기준으로 열린 가장 높은 단계.</summary>
        public int MaxUnlockedTier(int bestStage) => Mathf.Clamp((bestStage - 1) / stagesPerTier + 1, 1, maxTier);

        public WeekendDungeonData ForDay(DayOfWeek day)
        {
            foreach (var d in dungeons)
            {
                if (d != null && d.day == day) return d;
            }
            return null;
        }

        public bool IsValid()
        {
            if (dungeons == null || dungeons.Count == 0) return false;
            foreach (var d in dungeons)
            {
                if (d == null || !d.IsValid()) return false;
            }
            return true;
        }
    }
}
