using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>몬스터 기본 능력치. 스테이지가 올라가면 StageTable 배율이 곱해집니다.</summary>
    [CreateAssetMenu(fileName = "Monster", menuName = "IdleGacha/Monster")]
    public class MonsterData : ScriptableObject
    {
        public string id = "monster";
        public string displayName = "몬스터";
        public Color color = Color.red;
        [Min(0.3f)] public float size = 0.8f;
        [Tooltip("전용 그림(Art/Monsters/{id}.png)이 아직 없을 때 대신 쓸 몬스터 그림 id. 몬스터 색으로 물들여요")]
        public string placeholderArtId = "";

        [Header("능력치 (1스테이지 기준)")]
        public double maxHp = 40;
        public double attack = 4;
        [Min(0.1f)] public float attackInterval = 1.2f;
        [Min(0.3f)] public float attackRange = 1.0f;
        [Min(0f)] public float moveSpeed = 1.5f;
        public double goldReward = 5;
    }
}
