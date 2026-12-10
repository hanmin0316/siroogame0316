using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;

namespace IdleGacha.Content
{
    /// <summary>
    /// 주말 던전 한 판. 일반 웨이브 N개 후 보스. 깨면 다이아/골드 보상, 지면 입장 횟수는 그대로 두고 사냥으로 돌아갑니다.
    /// 난이도는 단계(tier)에 해당하는 기본 사냥 스테이지 배율 x 던전 배율. (요일 던전과 같은 방식)
    /// </summary>
    public class WeekendDungeonContent : IBattleContent
    {
        readonly GameManager game;
        readonly WeekendDungeonData dungeon;
        readonly int tier;
        readonly double hpScale;
        readonly double attackScale;

        public WeekendDungeonData Dungeon => dungeon;
        public int Tier => tier;

        public WeekendDungeonContent(GameManager game, WeekendDungeonData dungeon, int tier)
        {
            this.game = game;
            this.dungeon = dungeon;
            this.tier = tier;
            var stageTable = game.Config.stageTable;
            int equivalentStage = game.Config.weekendDungeons.UnlockStage(tier);
            hpScale = stageTable.HpScale(equivalentStage) * dungeon.hpMultiplier;
            attackScale = stageTable.AttackScale(equivalentStage) * dungeon.attackMultiplier;
        }

        public string Title => dungeon.displayName + " " + tier + "단계";
        public int WaveCount => dungeon.normalWaves + 1;
        public bool IsBossWave(int waveIndex) => waveIndex == WaveCount - 1;

        public List<MonsterSpawn> BuildWave(int waveIndex)
        {
            var list = new List<MonsterSpawn>();
            if (IsBossWave(waveIndex))
            {
                list.Add(new MonsterSpawn
                {
                    data = dungeon.boss,
                    hpScale = hpScale * dungeon.bossHpMultiplier,
                    attackScale = attackScale * dungeon.bossAttackMultiplier,
                    gold = 0, // 보상은 클리어할 때 한 번에 줍니다
                    sizeScale = dungeon.bossSizeMultiplier,
                    isBoss = true
                });
                return list;
            }

            var pool = dungeon.monsters;
            for (int i = 0; i < dungeon.monstersPerWave; i++)
            {
                list.Add(new MonsterSpawn
                {
                    data = pool[UnityEngine.Random.Range(0, pool.Count)],
                    hpScale = hpScale,
                    attackScale = attackScale,
                    gold = 0,
                    sizeScale = 1f,
                    isBoss = false
                });
            }
            return list;
        }

        public void OnCleared() => game.WeekendDungeon.OnCleared(dungeon, tier);
        public void OnFailed() => game.WeekendDungeon.OnFailed(dungeon, tier);
    }
}
