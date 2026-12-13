using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;

namespace IdleGacha.Content
{
    /// <summary>
    /// 레이드 한 판. 보스 1마리와 제한 시간. 시간이 끝나거나, 파티가 쓰러지거나, 보스를 잡으면 끝나고
    /// 그때까지 준 피해량(BattleManager.DamageDealt)으로 보상 단계가 정해져요.
    /// 불사 단계(기본 10단계)가 켜져 있으면 보스 체력 = 그 단계 피해량이고, 다 깎아도 죽지 않아
    /// 시간이 끝나거나 파티가 쓰러질 때까지 피해량이 끝없이 쌓여요 (랭킹 점수).
    /// </summary>
    public class RaidContent : IBattleContent, ITimedContent
    {
        readonly GameManager game;
        readonly RaidData raid;

        public RaidContent(GameManager game, RaidData raid)
        {
            this.game = game;
            this.raid = raid;
        }

        public string Title => raid.displayName;
        public int WaveCount => 1;
        public bool IsBossWave(int waveIndex) => true;
        public float TimeLimit => raid.timeLimitSeconds;

        public List<MonsterSpawn> BuildWave(int waveIndex)
        {
            var boss = raid.boss;
            // 공격력은 기본 사냥 최고 스테이지 기준이라, 진행할수록 보스도 같이 세져요.
            double attackScale = game.Config.stageTable.AttackScale(game.Save.bestStage) * raid.bossAttackMultiplier;
            return new List<MonsterSpawn>
            {
                new MonsterSpawn
                {
                    data = boss,
                    hpScale = raid.BossHp / System.Math.Max(1.0, boss.maxHp),
                    attackScale = attackScale,
                    gold = 0, // 보상은 끝날 때 피해량 단계로 한 번에
                    sizeScale = raid.bossSizeMultiplier,
                    isBoss = true,
                    immortal = raid.ImmortalTier > 0
                }
            };
        }

        double Damage => game.Battle.DamageDealt;

        public void OnCleared() => game.Raid.OnFinished(Damage, "보스 처치!");
        public void OnFailed() => game.Raid.OnFinished(Damage, "파티가 쓰러졌어요");
        public void OnTimeUp() => game.Raid.OnFinished(Damage, "시간 종료");
    }
}
