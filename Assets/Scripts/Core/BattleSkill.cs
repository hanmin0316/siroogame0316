using IdleGacha.Data;

namespace IdleGacha.Core
{
    /// <summary>
    /// 전투에서 영웅이 쓰는 스킬 하나 (장비 창 스킬 칸 하나).
    ///   칸에 뽑은 스킬을 끼웠으면 그 스킬 (등급·레벨), 아니면 배운 기본 스킬. 둘 다 없으면 칸이 비어요.
    /// 위력 = 공격력 x power (여러 번 때리면 나눠서), 버프는 등급마다 세져요.
    /// </summary>
    public class BattleSkill
    {
        public string id;
        public string displayName;
        public int slot;            // 0 = 스킬 1칸, 1 = 스킬 2칸 (효과음 {직업}_skill1·2)
        public GachaGrade grade;
        public int level;
        public bool fromGacha;
        public SkillCombat spec;

        /// <summary>공격 스킬의 총 위력 (공격력의 몇 배).</summary>
        public float power;
        /// <summary>다시 쓰기까지 (초).</summary>
        public float cooldown;
        /// <summary>보호막: 받는 피해를 이만큼 줄여요 (0~1). 함성: 공격력 +이만큼.</summary>
        public float buff;
        /// <summary>보호막·함성이 이어지는 시간 (초).</summary>
        public float buffSeconds;

        // 등급별 기본값 (하급, 중급, 상급, 최상급, 신화)
        static readonly float[] GradePower = { 2.0f, 3.0f, 4.5f, 7.0f, 11.0f };
        static readonly float[] GradeCooldown = { 8f, 9f, 10f, 12f, 14f };
        static readonly float[] GradeShield = { 0.2f, 0.3f, 0.4f, 0.5f, 0.6f };
        static readonly float[] GradeRally = { 0.2f, 0.3f, 0.45f, 0.6f, 0.8f };

        /// <summary>전투에서 하는 일 한 줄. 예: "전투: 5연속 베기 공격력 450% · 10초마다".</summary>
        public string Describe()
        {
            string pct = (power * 100f).ToString("0") + "%";
            string what;
            switch (spec.kind)
            {
                case SkillKind.Strike: what = (spec.hits > 1 ? spec.hits + "연속 베기 " : "강타 ") + "공격력 " + pct; break;
                case SkillKind.Missile: what = spec.hits + "발 발사 공격력 " + pct; break;
                case SkillKind.Blast: what = (spec.allEnemies ? "모든 적 " : "범위 ") + "폭발 공격력 " + pct; break;
                case SkillKind.Meteor: what = (spec.hits > 1 ? spec.hits + "개 " : "") + "낙하 폭발 공격력 " + pct; break;
                case SkillKind.Bolt: what = (spec.hits > 1 ? "적 " + spec.hits + "명 " : "") + "번개 공격력 " + pct; break;
                case SkillKind.Rain: what = "넓은 범위 " + spec.hits + "번 쏟아짐"; break;
                case SkillKind.Beam: what = "한 줄 관통 공격력 " + pct; break;
                case SkillKind.Pillar: what = (spec.allEnemies ? "모든 적 " : "") + "빛기둥 공격력 " + pct; break;
                case SkillKind.Vortex: what = "소용돌이 " + spec.hits + "번 공격력 " + pct; break;
                case SkillKind.Whirl: what = "주변 회전 베기 공격력 " + pct; break;
                case SkillKind.Poison: what = (spec.allEnemies ? "범위 " : "") + "독 3초 공격력 " + (power * 125f).ToString("0") + "%"; break;
                case SkillKind.Heal: what = (spec.revive ? "부활 + " : "") + (spec.party ? "파티 회복 " : "회복 ") + (power * (spec.party ? 50f : 100f)).ToString("0") + "%"; break;
                case SkillKind.Shield: what = (spec.party ? "파티 " : "") + "받는 피해 -" + (buff * 100f).ToString("0") + "% " + buffSeconds.ToString("0") + "초"; break;
                default: what = (spec.party ? "파티 " : "") + "공격력 +" + (buff * 100f).ToString("0") + "% " + buffSeconds.ToString("0") + "초"; break;
            }
            return "전투: " + what + " · " + cooldown.ToString("0") + "초마다";
        }

        public static BattleSkill Create(string id, string name, string heroId, int slot, GachaGrade grade, int level, bool fromGacha)
        {
            var s = new BattleSkill
            {
                id = id, displayName = name, slot = slot, grade = grade, level = level, fromGacha = fromGacha,
                spec = SkillCombatTable.For(id, heroId)
            };
            int g = (int)grade;
            // 뽑은 스킬: 레벨마다 위력 +15%. 기본 스킬: 하급 수준에서 레벨마다 +10%
            float levelFactor = fromGacha ? 1f + (level - 1) * 0.15f : 0.75f + level * 0.1f;
            s.power = GradePower[g] * levelFactor;
            s.cooldown = fromGacha ? GradeCooldown[g] : 10f;
            s.buff = (s.spec.kind == SkillKind.Shield ? GradeShield[g] : GradeRally[g]) * (fromGacha ? 1f + (level - 1) * 0.05f : 0.8f + level * 0.04f);
            if (s.spec.kind == SkillKind.Shield) s.buff = System.Math.Min(s.buff, 0.8f);
            s.buffSeconds = 4f + g;
            return s;
        }
    }
}
