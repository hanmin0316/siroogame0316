using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;

namespace IdleGacha.Content
{
    /// <summary>
    /// 기본 사냥. 일반 웨이브 N개 후 보스 웨이브. 깨면 다음 스테이지, 지면 같은 스테이지 재도전.
    /// 몬스터·보스는 StageTable 챕터 설정에서 스테이지마다 골라요 (챕터 설정이 없으면 GameConfig 의 몬스터·보스).
    /// </summary>
    public class StageContent : IBattleContent
    {
        readonly GameManager game;
        readonly int stage;
        readonly StageTable table;

        public StageContent(GameManager game, int stage)
        {
            this.game = game;
            this.stage = stage;
            table = game.Config.stageTable;
        }

        /// <summary>이 스테이지의 챕터 (배경 고르기용). 챕터 설정이 없으면 null.</summary>
        public StageChapter Chapter => table.ChapterFor(stage);

        public int Stage => stage;

        public string Title => "스테이지 " + table.StageLabel(stage);
        public int WaveCount => table.normalWavesPerStage + 1;
        public bool IsBossWave(int waveIndex) => waveIndex == WaveCount - 1;

        public List<MonsterSpawn> BuildWave(int waveIndex)
        {
            var list = new List<MonsterSpawn>();
            double hp = table.HpScale(stage);
            double atk = table.AttackScale(stage);
            double gold = table.GoldScale(stage);

            if (IsBossWave(waveIndex))
            {
                var boss = table.BossFor(stage) ?? game.Config.boss;
                list.Add(new MonsterSpawn
                {
                    data = boss,
                    hpScale = hp * table.bossHpMultiplier,
                    attackScale = atk * table.bossAttackMultiplier,
                    gold = boss.goldReward * gold * table.bossGoldMultiplier,
                    sizeScale = table.bossSizeMultiplier,
                    isBoss = true
                });
                return list;
            }

            var pool = table.MonstersFor(stage) ?? game.Config.monsters;
            for (int i = 0; i < table.monstersPerWave; i++)
            {
                var data = pool[UnityEngine.Random.Range(0, pool.Count)];
                list.Add(new MonsterSpawn
                {
                    data = data,
                    hpScale = hp,
                    attackScale = atk,
                    gold = data.goldReward * gold,
                    sizeScale = 1f,
                    isBoss = false
                });
            }
            return list;
        }

        public void OnCleared() => game.OnStageCleared();
        public void OnFailed() => game.OnStageFailed();
    }
}
