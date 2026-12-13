using System.Collections.Generic;
using IdleGacha.Data;

namespace IdleGacha.Content
{
    /// <summary>
    /// 전투 컨텐츠 한 판의 규칙. BattleManager 는 이 인터페이스만 보고 전투를 돌립니다.
    /// 기본 사냥(StageContent) 외에 요일 던전, 주말 던전, 레이드도 이 인터페이스를 구현해서 추가하면 됩니다.
    /// </summary>
    public interface IBattleContent
    {
        string Title { get; }
        int WaveCount { get; }
        bool IsBossWave(int waveIndex);
        List<MonsterSpawn> BuildWave(int waveIndex);
        void OnCleared();
        void OnFailed();
    }

    /// <summary>
    /// 제한 시간이 있는 컨텐츠 (레이드). BattleManager 가 시간을 재고, 다 되면 OnTimeUp() 을 부릅니다.
    /// </summary>
    public interface ITimedContent
    {
        float TimeLimit { get; }
        void OnTimeUp();
    }

    /// <summary>몬스터 한 마리를 소환할 때 필요한 정보 (기본 데이터 + 배율).</summary>
    public struct MonsterSpawn
    {
        public MonsterData data;
        public double hpScale;
        public double attackScale;
        public double gold;
        public float sizeScale;
        public bool isBoss;
        /// <summary>죽지 않는 몬스터 (레이드 불사 보스). 체력바가 다 깎이면 다시 차요.</summary>
        public bool immortal;
    }

    /// <summary>앞으로 추가할 컨텐츠 종류. UI 탭과 저장 데이터에서 같이 씁니다.</summary>
    public enum ContentType
    {
        Stage,          // 기본 사냥
        DailyDungeon,   // 요일 던전
        WeekendDungeon, // 주말 던전 (토: 다이아, 일: 골드)
        Raid            // 레이드
    }
}
