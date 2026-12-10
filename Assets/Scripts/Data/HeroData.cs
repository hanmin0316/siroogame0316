using UnityEngine;

namespace IdleGacha.Data
{
    public enum HeroRole
    {
        Attacker, // 적을 공격
        Healer    // 다친 아군을 회복 (아무도 안 다쳤으면 약하게 공격)
    }

    /// <summary>영웅 한 명의 기본 능력치. 나중에 가챠로 얻는 영웅도 이 데이터로 추가하면 됩니다.</summary>
    [CreateAssetMenu(fileName = "Hero", menuName = "IdleGacha/Hero")]
    public class HeroData : ScriptableObject
    {
        public string id = "hero";
        public string displayName = "영웅";
        public HeroRole role = HeroRole.Attacker;
        public Color color = Color.white;
        [Min(0.3f)] public float size = 0.9f;

        [Header("능력치")]
        public double maxHp = 100;
        public double attack = 10;          // 힐러는 이 값만큼 회복
        [Min(0.1f)] public float attackInterval = 1f; // 초당 공격 간격
        [Min(0.3f)] public float attackRange = 1.2f;  // 2 이상이면 투사체를 날림
        [Min(0f)] public float moveSpeed = 2.5f;
    }
}
