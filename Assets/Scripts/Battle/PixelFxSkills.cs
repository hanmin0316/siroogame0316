using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 64종 스킬에 pixelfx 이펙트를 덧입혀요. 원래 코드 이펙트(SkillEffects64)는 그대로 두고,
    /// 시전할 때(cast) 또는 맞는 순간(hit)에 스프라이트 시트 이펙트를 한두 개 더 터뜨려요.
    /// 고르는 기준: 스킬 이름과 모양이 비슷한 것, 등급이 높을수록 크고 화려한 것.
    /// 스킬 → 이펙트 표는 아래 Table 에서 바꿔요. 이펙트 이름은 Resources/Fx/PixelFx 파일 이름이에요.
    /// </summary>
    public static class PixelFxSkills
    {
        /// <summary>이펙트가 나오는 자리.</summary>
        public enum At
        {
            Caster,      // 시전자 발밑
            CasterBody,  // 시전자 몸 가운데
            Target,      // 대상 발밑 (넓은 스킬이면 적 무리 가운데)
            TargetBody,  // 대상 몸 가운데
            Party,       // 살아 있는 아군 모두의 발밑 (아군 전체 스킬이 아니면 시전자만)
            Enemies,     // 적 여러 명의 발밑 (가까운 순서로 최대 4명)
            EnemiesBody, // 적 여러 명의 몸 가운데
        }

        public class Cue
        {
            public string fx;
            public At at;
            public bool onHit;        // true: 맞는 순간, false: 시전하자마자
            public float scale = 1f;
            public float dx, dy;      // pixelfx 픽셀 단위 (dx 는 앞쪽이 +, dy 는 위쪽이 +)
            public float delay;
            public float hold;        // 반복 이펙트를 보여 줄 시간
            public int repeat = 1;
            public float every = 0.12f;
            public float spread;      // 반복할 때 흩어지는 거리 (칸)
            public bool floor;        // 캐릭터 뒤 바닥에 깔기
            public bool follow;       // 대상을 따라다니기 (보호막·후광)
            public bool fit;          // 캐릭터 키에 맞춰 크기 조절 (몸에 붙는 이펙트)
        }

        static Cue Cast(string fx, At at = At.Caster, float scale = 1f, float hold = 0f, bool follow = false, bool floor = false,
            float dx = 0f, float dy = 0f, float delay = 0f)
            => new Cue { fx = fx, at = at, scale = scale, hold = hold, follow = follow, floor = floor, dx = dx, dy = dy, delay = delay,
                fit = at == At.Caster || at == At.CasterBody || at == At.Party };

        static Cue Hit(string fx, At at = At.Target, float scale = 1f, float dx = 0f, float dy = 0f, float delay = 0f,
            int repeat = 1, float every = 0.12f, float spread = 0f, float hold = 0f, bool floor = false, bool fit = false)
            => new Cue { fx = fx, at = at, onHit = true, scale = scale, dx = dx, dy = dy, delay = delay, repeat = repeat, every = every,
                spread = spread, hold = hold, floor = floor, fit = fit };

        static Cue[] L(params Cue[] cues) => cues;

        /// <summary>쇼케이스 id (SkillEffects64.DemoId) → 덧입힐 이펙트.</summary>
        public static readonly Dictionary<string, Cue[]> Table = new Dictionary<string, Cue[]>
        {
            // ---------------- 기사 ----------------
            { "k_basic_1",  L(Hit("blunt-hit", At.TargetBody)) },                                        // 방패 강타
            { "k_basic_2",  L(Cast("exclamation")) },             // 도발
            { "k_low_1",    L(Hit("sword-slash", dx: -46f)) },                                            // 베기
            { "k_low_2",    L(Cast("shield-block")) },                                                    // 방패 막기
            { "k_low_3",    L(Hit("hit-spark", At.TargetBody, scale: 1.2f), Hit("blunt-hit", At.TargetBody, delay: 0.08f)) }, // 돌진
            { "k_mid_1",    L(Cast("spin-slash", scale: 1.1f)) },                                         // 회오리 베기
            { "k_mid_2",    L(Hit("thrust", dx: -100f)) },                                                // 질풍 찌르기
            { "k_mid_3",    L(Cast("force-field", hold: 1.4f, follow: true)) },                           // 철벽
            { "k_high_1",   L(Hit("double-slash", dx: -50f), Hit("double-slash", dx: -44f, delay: 0.25f, scale: 1.15f)) }, // 연속 베기
            { "k_high_2",   L(Cast("blessing", At.Party), Cast("divine-shield", At.Party, hold: 1.4f, follow: true)) }, // 빛의 방패
            { "k_high_3",   L(Cast("thunderclap", scale: 0.8f)) }, // 전투의 함성
            { "k_top_1",    L(Hit("heavy-cleave", dx: -70f, scale: 1.15f), Hit("fire-ring", scale: 0.8f, delay: 0.3f, floor: true)) }, // 화염 일격
            { "k_top_2",    L(Cast("divine-shield", At.Party, hold: 1.8f, follow: true), Cast("rune-circle-gold", floor: true, hold: 1.6f, scale: 1.2f)) }, // 수호의 성채
            { "k_top_3",    L(Hit("ground-slam", scale: 0.9f)) },                                         // 대지 폭발
            { "k_mythic_1", L(Cast("holy-pillar", scale: 0.9f), Cast("feather-burst", At.CasterBody, delay: 0.5f)) }, // 수호신 강림
            { "k_mythic_2", L(Hit("plasma-explosion-gold", At.TargetBody, scale: 0.95f), Hit("feather-burst", At.TargetBody, delay: 0.2f)) }, // 성광 폭발

            // ---------------- 마법사 ----------------
            { "m_basic_1",  L(Hit("small-explosion", scale: 0.5f)) },                                     // 파이어볼
            { "m_basic_2",  L(Cast("mana-burst", scale: 0.6f)) },                                                       // 순간이동
            { "m_low_1",    L(Hit("hit-spark-fire", At.TargetBody, repeat: 3, every: 0.12f, spread: 0.3f)) }, // 불화살 (3발)
            { "m_low_2",    L(Hit("mana-burst", scale: 0.8f)) },                  // 비전 폭발
            { "m_low_3",    L(Cast("divine-shield-arcane", hold: 1.4f, follow: true)) },                  // 마나 보호막
            { "m_mid_1",    L(Hit("small-explosion", scale: 0.75f)) },                                    // 파이어볼 (강화)
            { "m_mid_2",    L(Hit("lightning-strike", scale: 0.75f)) },                                   // 번개
            { "m_mid_3",    L(Hit("snowflake-burst")) },                          // 서리 결정
            { "m_high_1",   L(Hit("meteor", scale: 0.8f)) },                                    // 메테오
            { "m_high_2",   L(Hit("zap-hit", At.EnemiesBody, every: 0.15f), Hit("thunderclap", scale: 0.7f, delay: 0.1f)) }, // 연쇄 번개
            { "m_high_3",   L(Hit("magic-circle-cast", scale: 0.85f)) },                    // 비전 폭풍
            { "m_top_1",    L(Hit("blizzard-vortex", scale: 1.3f, hold: 1.8f)) },                          // 눈보라
            { "m_top_2",    L(Hit("fire-tornado", scale: 1.2f, hold: 1.8f)) },                             // 화염 소용돌이
            { "m_top_3",    L(Hit("wave-crash", scale: 1.0f)) },                                          // 해일 소용돌이
            { "m_mythic_1", L(Hit("black-hole", scale: 0.9f, hold: 2.2f, dy: -45f)) },       // 은하 소용돌이
            { "m_mythic_2", L(Hit("big-explosion", scale: 0.65f), Hit("plasma-explosion", At.TargetBody, scale: 0.7f, delay: 0.1f)) }, // 초신성

            // ---------------- 궁수 ----------------
            { "a_basic_1",  L(Hit("hit-spark", At.TargetBody, repeat: 2, every: 0.12f, spread: 0.2f)) },   // 더블 샷
            { "a_basic_2",  L(Hit("crit-hit", At.TargetBody, scale: 0.7f)) },                                    // 매의 눈
            { "a_low_1",    L(Hit("crit-hit", At.TargetBody)) },                                 // 조준 사격
            { "a_low_2",    L(Hit("thrust", dx: -100f, scale: 1.1f)) },                                   // 관통 화살
            { "a_low_3",    L(Cast("leaf-storm", hold: 1.0f, follow: true)) },                                 // 질주
            { "a_mid_1",    L(Hit("hit-spark", At.TargetBody, repeat: 3, every: 0.1f, spread: 0.3f)) },    // 삼연발
            { "a_mid_2",    L(Hit("acid-splash", At.Enemies, scale: 0.7f, every: 0.1f)) }, // 독화살
            { "a_mid_3",    L(Hit("thorns", dx: -60f)) },                                                 // 가시 덫
            { "a_high_1",   L(Hit("hit-spark", At.EnemiesBody, repeat: 3, every: 0.1f, spread: 0.6f)) },   // 화살비
            { "a_high_2",   L(Hit("tornado", scale: 0.9f, hold: 1.6f)) },                                 // 회오리 화살
            { "a_high_3",   L(Cast("sunburst", At.CasterBody, dy: 40f, hold: 1.2f), Hit("crit-hit", At.TargetBody, scale: 0.8f)) },                                                        // 매의 눈 (각성)
            { "a_top_1",    L(Hit("flame-pillar", scale: 0.75f)) },                                       // 화염 화살
            { "a_top_2",    L(Hit("zap-hit", At.TargetBody), Hit("lightning-strike", scale: 0.55f)) }, // 번개 화살
            { "a_top_3",    L(Hit("hit-spark-fire", At.EnemiesBody, repeat: 4, every: 0.09f, spread: 0.4f), Hit("burning", At.Enemies, hold: 1.4f, fit: true)) }, // 불꽃 연사
            { "a_mythic_1", L(Hit("meteor-star", scale: 0.85f)) },                              // 유성 화살
            { "a_mythic_2", L(Hit("star-fall", scale: 1.1f)) },                                           // 별빛 화살

            // ---------------- 성직자 ----------------
            { "c_basic_1",  L(Cast("healing-bloom", At.Party, scale: 0.6f)) },                                                  // 성스러운 치유
            { "c_basic_2",  L(Cast("shield-block", At.Party)) },                                          // 보호막
            { "c_low_1",    L(Cast("healing-bloom", At.Party, scale: 0.7f), Cast("halo", At.Party, follow: true, hold: 1.0f)) },                                                  // 치유
            { "c_low_2",    L(Cast("blessing", At.Party)) },                                              // 축복
            { "c_low_3",    L(Cast("healing-bloom", scale: 0.8f), Cast("halo", follow: true, hold: 1.4f)) }, // 기도
            { "c_mid_1",    L(Cast("heal-aoe", floor: true, scale: 1.2f), Cast("healing-bloom", At.Party, scale: 0.6f, delay: 0.3f)) }, // 집단 치유
            { "c_mid_2",    L(Cast("divine-shield", At.Party, hold: 1.6f, follow: true)) },               // 신성한 방패
            { "c_mid_3",    L(Hit("smite", scale: 0.7f)) },                                               // 성스러운 빛
            { "c_high_1",   L(Cast("holy-pillar", scale: 0.7f), Cast("halo", At.Party, follow: true, hold: 1.6f, delay: 0.4f)) },                                       // 부활
            { "c_high_2",   L(Hit("holy-pillar", scale: 0.8f)) },                                         // 빛의 기둥
            { "c_high_3",   L(Cast("halo", At.Party, follow: true, hold: 1.6f), Cast("blessing", At.Party)) }, // 수호의 가호
            { "c_top_1",    L(Hit("sunburst", At.TargetBody, dy: 90f, hold: 1.4f), Hit("smite", scale: 0.8f, delay: 0.3f)) }, // 천상의 문
            { "c_top_2",    L(Cast("leaf-storm", At.Party, hold: 1.6f, follow: true), Cast("healing-bloom", At.Party, scale: 0.6f, delay: 0.4f)) }, // 정화의 바람
            { "c_top_3",    L(Cast("feather-burst", At.CasterBody, scale: 0.8f, dy: 30f), Cast("halo", At.Party, follow: true, hold: 1.6f)) }, // 천사의 날개
            { "c_mythic_1", L(Hit("sunburst", At.TargetBody, dy: 100f, hold: 1.6f, scale: 1.2f), Hit("holy-pillar", delay: 0.2f)) }, // 천상의 눈
            { "c_mythic_2", L(Cast("rune-circle-gold", floor: true, hold: 2.2f, scale: 1.6f), Cast("heal-aoe", floor: true, scale: 1.3f, delay: 0.3f)) }, // 성역
        };

        /// <summary>
        /// 스킬의 pixelfx 이펙트를 걸어 둬요. 시전 이펙트는 바로, 맞는 이펙트는 fx.Fire() 순간에 나와요.
        /// SkillEffects64.Play 보다 먼저 불러야 해요 (맞는 순간 알림을 먼저 걸어 둬야 해서).
        /// </summary>
        public static void Play(string skillId, FxSkillContext fx, Unit caster, Unit target, Vector3 anchor, bool party,
            List<Unit> allies, List<Unit> enemies)
        {
            string id = SkillEffects64.DemoId(skillId);
            if (id == null || caster == null || !Table.TryGetValue(id, out var cues)) return;

            // 대상 발밑: 넓은 스킬은 무리 가운데(anchor), 아니면 대상. 몸 가운데 → 발밑 차이는 대상 기준
            Vector3 bodyToFeet = target != null ? target.Feet - target.Center : Vector3.down * 0.6f;
            bool flip = anchor.x < caster.transform.position.x;
            var allyList = allies != null ? new List<Unit>(allies) : new List<Unit>();
            var enemyList = enemies != null ? new List<Unit>(enemies) : new List<Unit>();
            Vector3 from = caster.transform.position;
            enemyList.Sort((a, b) => (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));
            if (enemyList.Count > 4) enemyList.RemoveRange(4, enemyList.Count - 4);

            foreach (var cue in cues)
            {
                var c = cue;
                if (c.onHit) fx.onImpactFx += () => Spawn(c, caster, anchor, bodyToFeet, flip, party, allyList, enemyList);
                else Spawn(c, caster, anchor, bodyToFeet, flip, party, allyList, enemyList);
            }
        }

        static void Spawn(Cue c, Unit caster, Vector3 anchor, Vector3 bodyToFeet, bool flip, bool party, List<Unit> allies, List<Unit> enemies)
        {
            // 자리마다 (위치, 따라갈 유닛)
            var spots = new List<(Vector3 pos, Unit unit)>();
            switch (c.at)
            {
                case At.Caster: if (caster != null) spots.Add((caster.Feet, caster)); break;
                case At.CasterBody: if (caster != null) spots.Add((caster.Center, caster)); break;
                case At.Target: spots.Add((anchor + bodyToFeet, null)); break;
                case At.TargetBody: spots.Add((anchor, null)); break;
                case At.Party:
                    if (party)
                    {
                        foreach (var u in allies)
                            if (u != null && u.IsAlive) spots.Add((u.Feet, u));
                    }
                    else if (caster != null)
                    {
                        spots.Add((caster.Feet, caster));
                    }
                    break;
                case At.Enemies:
                case At.EnemiesBody:
                    foreach (var u in enemies)
                        if (u != null && u.IsAlive) spots.Add((c.at == At.Enemies ? u.Feet : u.Center, u));
                    if (spots.Count == 0) spots.Add((c.at == At.Enemies ? anchor + bodyToFeet : anchor, null));
                    break;
            }

            int i = 0;
            foreach (var spot in spots)
            {
                float stagger = c.at == At.Enemies || c.at == At.EnemiesBody ? i * c.every : 0f;
                for (int r = 0; r < Mathf.Max(1, c.repeat); r++)
                {
                    float wait = c.delay + stagger + r * c.every;
                    var s = spot;
                    void Go()
                    {
                        float scale = c.scale;
                        if (c.fit && s.unit != null)
                        {
                            float height = s.unit.Head.y - s.unit.Feet.y;
                            scale *= Mathf.Clamp(height / (38f / PixelFx.PixelsPerUnit), 0.7f, 1.6f);
                        }
                        float px = scale / PixelFx.PixelsPerUnit;
                        Vector3 pos = s.pos + new Vector3((flip ? -c.dx : c.dx) * px, c.dy * px, 0f);
                        if (c.spread > 0f) pos += (Vector3)(Random.insideUnitCircle * c.spread);
                        Transform follow = c.follow && s.unit != null && s.unit.IsAlive ? s.unit.transform : null;
                        PixelFx.Play(c.fx, pos, scale, flip, c.hold, c.floor ? PixelFx.FloorOrder : PixelFx.FrontOrder, follow);
                    }
                    if (wait <= 0f) Go();
                    else FxSystem.I.After(wait, Go);
                }
                i++;
            }
        }
    }
}
