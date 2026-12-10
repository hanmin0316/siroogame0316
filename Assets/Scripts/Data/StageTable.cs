using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>스테이지 난이도와 보상 곡선. 숫자만 바꾸면 밸런스가 바뀝니다.</summary>
    [CreateAssetMenu(fileName = "StageTable", menuName = "IdleGacha/Stage Table")]
    public class StageTable : ScriptableObject
    {
        [Min(1)] public int stagesPerChapter = 10;  // 1-1 ~ 1-10, 다음은 2-1
        [Min(1)] public int normalWavesPerStage = 3; // 일반 웨이브 수 (마지막에 보스 웨이브 1개 추가)
        [Min(1)] public int monstersPerWave = 3;

        [Header("스테이지마다 곱해지는 성장률")]
        public float hpGrowth = 1.15f;
        public float attackGrowth = 1.10f;
        public float goldGrowth = 1.12f;

        [Header("보스")]
        public float bossHpMultiplier = 8f;
        public float bossAttackMultiplier = 2f;
        public float bossGoldMultiplier = 10f;
        public float bossSizeMultiplier = 1.8f;

        public double HpScale(int stage) => System.Math.Pow(hpGrowth, stage - 1);
        public double AttackScale(int stage) => System.Math.Pow(attackGrowth, stage - 1);
        public double GoldScale(int stage) => System.Math.Pow(goldGrowth, stage - 1);

        public string StageLabel(int stage)
        {
            int chapter = (stage - 1) / stagesPerChapter + 1;
            int index = (stage - 1) % stagesPerChapter + 1;
            return chapter + "-" + index;
        }
    }
}
