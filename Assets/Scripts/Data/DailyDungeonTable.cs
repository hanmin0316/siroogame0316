using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 요일 던전 전체 규칙: 요일별 던전 목록, 하루 입장 횟수, 단계(난이도) 개방 조건.
    /// 단계 N 은 기본 사냥 최고 스테이지가 UnlockStage(N) 이상이면 열리고, 그 스테이지 수준의 몬스터가 나옵니다.
    /// </summary>
    [CreateAssetMenu(fileName = "DailyDungeonTable", menuName = "IdleGacha/Daily Dungeon Table")]
    public class DailyDungeonTable : ScriptableObject
    {
        public List<DailyDungeonData> dungeons = new List<DailyDungeonData>();

        [Tooltip("하루 입장 횟수 (모든 요일 던전 공용, 자정에 초기화)")]
        [Min(1)] public int entriesPerDay = 3;
        [Min(1)] public int maxTier = 10;
        [Tooltip("단계 하나가 열리는 데 필요한 기본 사냥 스테이지 간격 (10 이면 1단계=1스테이지, 2단계=11스테이지 …)")]
        [Min(1)] public int stagesPerTier = 10;

        [Header("테스트용")]
        [Tooltip("켜면 요일과 상관없이 모든 요일 던전에 들어갈 수 있어요 (주말에 시험해 볼 때)")]
        public bool openAllDaysForTesting;

        public int UnlockStage(int tier) => 1 + (Mathf.Max(1, tier) - 1) * stagesPerTier;

        /// <summary>최고 스테이지 기준으로 열린 가장 높은 단계.</summary>
        public int MaxUnlockedTier(int bestStage) => Mathf.Clamp((bestStage - 1) / stagesPerTier + 1, 1, maxTier);

        public DailyDungeonData ForDay(DayOfWeek day)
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
