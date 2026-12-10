using UnityEngine;

namespace IdleGacha.Data
{
    public enum HeroRole
    {
        Attacker, // 적을 공격
        Healer    // 다친 아군을 회복 (아무도 안 다쳤으면 약하게 공격)
    }

    /// <summary>평타 모션 종류. Auto 면 역할·사거리·id 를 보고 알아서 골라요.</summary>
    public enum AttackMotion
    {
        Auto,
        Melee,  // 근접 베기 (앞으로 돌진하며 휘두르기)
        Bow,    // 활 쏘기 (뒤로 당겼다 화살 발사)
        Magic,  // 마법탄 (살짝 떠오르며 구슬 발사)
        Heal    // 회복 (위로 뛰며 초록 빛 발사)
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
        [Tooltip("평타 모션. Auto 면 자동으로 골라요.")]
        public AttackMotion motion = AttackMotion.Auto;

        [Header("능력치")]
        public double maxHp = 100;
        public double attack = 10;          // 힐러는 이 값만큼 회복
        [Min(0.1f)] public float attackInterval = 1f; // 초당 공격 간격
        [Min(0.3f)] public float attackRange = 1.2f;  // 2 이상이면 투사체를 날림
        [Min(0f)] public float moveSpeed = 2.5f;

        [Header("치명타")]
        [Range(0f, 1f)] public float critChance = 0.15f;      // 치명타 확률 (0.15 = 15%)
        [Min(1f)] public float critMultiplier = 2.0f;         // 치명타 피해 배율 (2 = 2배)
    }
}
