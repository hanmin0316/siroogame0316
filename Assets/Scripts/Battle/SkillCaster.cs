using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 영웅이 전투 중에 스킬을 자동으로 써요. 스킬 칸마다 따로 쿨타임이 돌아요.
    ///   스킬 = 장비 창 스킬 칸에 낀 뽑은 스킬 (Lv.1부터) 또는 배운 기본 스킬 (EquipmentManager.BattleSkills).
    ///   공격 스킬은 적이 있을 때, 회복은 다친 아군이 있을 때, 보호막·함성은 싸우는 중에 써요.
    /// </summary>
    public class SkillCaster : MonoBehaviour
    {
        Unit unit;
        BattleManager battle;
        string heroId;
        readonly List<BattleSkill> skills = new List<BattleSkill>();
        readonly List<float> timers = new List<float>();

        public void Init(Unit owner, BattleManager manager, string hero)
        {
            unit = owner;
            battle = manager;
            heroId = hero;
        }

        /// <summary>스킬 목록을 바꿔요 (장착·레벨업 뒤). 이미 돌던 쿨타임은 칸마다 이어가요.</summary>
        public void SetSkills(List<BattleSkill> list)
        {
            var old = new Dictionary<int, float>();
            for (int i = 0; i < skills.Count; i++) old[skills[i].slot] = timers[i];
            skills.Clear();
            timers.Clear();
            foreach (var s in list)
            {
                skills.Add(s);
                timers.Add(old.TryGetValue(s.slot, out var t) ? Mathf.Min(t, s.cooldown) : FirstDelay(s));
            }
        }

        /// <summary>판이 시작될 때: 첫 스킬은 조금 기다렸다가 (칸 1 먼저, 칸 2 는 조금 뒤).</summary>
        public void ResetTimers()
        {
            for (int i = 0; i < skills.Count; i++) timers[i] = FirstDelay(skills[i]);
        }

        static float FirstDelay(BattleSkill s) => 2.5f + s.slot * 2.5f;

        void Update()
        {
            if (unit == null || battle == null || !battle.IsRunning || !unit.IsAlive) return;
            for (int i = 0; i < skills.Count; i++)
            {
                timers[i] -= Time.deltaTime;
                if (timers[i] > 0f) continue;
                if (TryCast(skills[i])) timers[i] = skills[i].cooldown;
                else timers[i] = 0.5f; // 쓸 상황이 아니면 잠깐 뒤에 다시 봐요
                break; // 한 번에 하나만
            }
        }

        bool TryCast(BattleSkill skill)
        {
            var spec = skill.spec;
            var enemies = battle.LiveEnemies(unit);
            var allies = battle.LiveAllies(unit);
            if (enemies.Count == 0) return false; // 싸울 적이 없으면 아껴요
            Unit nearest = Nearest(enemies, unit.transform.position);

            if (spec.kind == SkillKind.Heal)
            {
                bool hurt = false;
                foreach (var a in allies) if (a.HpRatio < 0.9f) hurt = true;
                if (!hurt && !(spec.revive && battle.HasFallenAlly(unit))) return false;
            }
            else if (!spec.IsSupport)
            {
                // 공격 스킬: 너무 멀면 조금 더 다가간 뒤에 (화면 밖 적 방지)
                if (Vector2.Distance(unit.transform.position, nearest.transform.position) > 9f) return false;
            }

            Color gradeColor = GradeColor(skill.grade);
            bool big = skill.grade >= GachaGrade.Top;
            SkillFx.Banner(unit, skill.displayName, skill.fromGacha ? gradeColor : Color.Lerp(spec.color, Color.white, 0.3f), big);
            SkillFx.CastFlash(unit, spec.color);
            unit.Glow(0.5f);
            AudioManager.Sfx(heroId + "_skill" + (skill.slot + 1), 0.9f, 0.05f);
            Vector3 aim = nearest.Center;
            unit.PlaySkillMotion(aim, () => Fire(skill, nearest));
            return true;
        }

        void Fire(BattleSkill skill, Unit first)
        {
            if (unit == null || !unit.IsAlive) return;
            var spec = skill.spec;
            double atk = unit.CurrentAttack;
            double total = atk * skill.power;
            bool crit = skill.grade >= GachaGrade.Top; // 최상급·신화 스킬 숫자는 치명타처럼 크게
            var enemies = battle.LiveEnemies(unit);
            Unit target = first != null && first.IsAlive ? first : Nearest(enemies, unit.transform.position);
            Color c = spec.color;

            switch (spec.kind)
            {
                case SkillKind.Strike:
                    if (target == null) return;
                    SkillFx.Run(SkillFx.Strike(unit, target, c, spec.hits, i => Hit(target, total / spec.hits, crit && i == spec.hits - 1)));
                    break;

                case SkillKind.Missile:
                {
                    bool arrow = heroId == "archer";
                    var targets = ByDistance(enemies, unit.transform.position);
                    double each = total / spec.hits;
                    SkillFx.Run(SkillFx.Missiles(unit, targets, c, spec.hits, arrow, t => Hit(t, each, crit)));
                    break;
                }

                case SkillKind.Blast:
                {
                    if (target == null) return;
                    if (spec.allEnemies)
                    {
                        // 초신성: 적 한가운데서 화면을 덮는 폭발
                        Vector3 mid = Middle(enemies);
                        SkillFx.Run(SkillFx.Blast(mid, c, spec.radius, () =>
                        {
                            CritFx.Play();
                            foreach (var e in battle.LiveEnemies(unit)) Hit(e, total, crit);
                        }));
                    }
                    else
                    {
                        Vector3 at = target.Center;
                        SkillFx.Run(SkillFx.Blast(at, c, spec.radius, () => HitArea(at, spec.radius, total, crit)));
                    }
                    break;
                }

                case SkillKind.Meteor:
                {
                    if (target == null) return;
                    double each = total / spec.hits;
                    SkillFx.Run(SkillFx.Meteor(target.Center, c, spec.radius, spec.hits, at => HitArea(at, spec.radius, each, true)));
                    break;
                }

                case SkillKind.Bolt:
                {
                    var targets = ByDistance(enemies, unit.transform.position);
                    int n = Mathf.Min(spec.hits, targets.Count);
                    // 한 마리만 맞으면 그 한 마리에게 다 (연쇄 번개는 나눠서)
                    double each = spec.hits > 1 ? total * 0.75 : total;
                    SkillFx.Run(Chain(targets, n, c, each, crit));
                    break;
                }

                case SkillKind.Rain:
                {
                    if (target == null) return;
                    bool arrow = heroId == "archer";
                    Vector3 center = Middle(enemies);
                    double each = total * 1.4 / spec.hits;
                    SkillFx.Run(SkillFx.Rain(center, c, spec.radius, spec.hits, arrow, at => HitArea(at, 0.9f, each, false)));
                    break;
                }

                case SkillKind.Beam:
                {
                    if (target == null) return;
                    float y = target.Center.y;
                    float width = spec.radius >= 1.4f ? 1.2f : 0.7f;
                    SkillFx.Run(SkillFx.BeamLine(unit, y, width, c, () =>
                    {
                        foreach (var e in battle.LiveEnemies(unit))
                            if (Mathf.Abs(e.Center.y - y) <= width + 0.4f && e.transform.position.x >= unit.transform.position.x - 0.5f)
                                Hit(e, total, crit);
                    }));
                    break;
                }

                case SkillKind.Pillar:
                {
                    var list = spec.allEnemies ? enemies : new List<Unit> { target };
                    double each = spec.allEnemies ? total * 0.8 : total;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var e = list[i];
                        if (e == null) continue;
                        SkillFx.Run(Delayed(i * 0.08f, SkillFx.Pillar(e.Center, c, spec.radius, () => Hit(e, each, crit))));
                    }
                    if (skill.grade == GachaGrade.Myth) CritFx.Play();
                    break;
                }

                case SkillKind.Vortex:
                {
                    if (target == null) return;
                    Vector3 at = target.Center;
                    double each = total / spec.hits;
                    SkillFx.Run(SkillFx.Vortex(at, c, spec.radius, spec.hits, i => HitArea(at, spec.radius, each, crit && i == spec.hits - 1)));
                    break;
                }

                case SkillKind.Whirl:
                {
                    double each = total / spec.hits;
                    SkillFx.Run(SkillFx.Whirl(unit, c, spec.radius, spec.hits, i => HitArea(unit.Center, spec.radius, each, crit && i == spec.hits - 1)));
                    break;
                }

                case SkillKind.Poison:
                {
                    var list = spec.allEnemies ? AreaOf(target != null ? target.Center : unit.Center, spec.radius) : new List<Unit> { target };
                    foreach (var e in list)
                    {
                        if (e == null) continue;
                        Projectile.Spawn(unit.Muzzle, e, c, 13f, null, ProjectileStyle.Arrow, false);
                        SkillFx.PoisonCloud(e.Center, c, spec.radius * 0.6f + 0.6f, 3f);
                        SkillFx.Run(PoisonTicks(e, total * 0.25, 5, c));
                    }
                    break;
                }

                case SkillKind.Heal:
                {
                    // 힐러 공격력 = 회복량. 파티면 모두, 아니면 가장 다친 한 명에게 두 배
                    double amount = atk * skill.power * (spec.party ? 0.5 : 1.0);
                    var allies = battle.LiveAllies(unit);
                    if (spec.revive)
                        foreach (var fallen in battle.FallenAllies(unit))
                            if (fallen.Revive(0.3f + 0.05f * skill.level)) SkillFx.HealGlow(fallen, c);
                    if (spec.party)
                    {
                        foreach (var a in battle.LiveAllies(unit)) { a.Heal(amount); SkillFx.HealGlow(a, c); }
                    }
                    else
                    {
                        Unit low = null;
                        foreach (var a in allies) if (low == null || a.HpRatio < low.HpRatio) low = a;
                        if (low != null) { low.Heal(amount); SkillFx.HealGlow(low, c); }
                    }
                    break;
                }

                case SkillKind.Shield:
                case SkillKind.Rally:
                {
                    bool shield = spec.kind == SkillKind.Shield;
                    var list = spec.party ? battle.LiveAllies(unit) : new List<Unit> { unit };
                    foreach (var a in list)
                    {
                        if (shield) a.AddGuard(skill.buff, skill.buffSeconds, c);
                        else a.AddRally(skill.buff, skill.buffSeconds, c);
                        SkillFx.BuffFlash(a, c, shield);
                    }
                    if (skill.grade == GachaGrade.Myth && !shield)
                    {
                        // 수호신 강림: 하늘에서 빛이 내려와 적 모두에게 피해까지
                        foreach (var e in enemies)
                        {
                            var t = e;
                            SkillFx.Run(SkillFx.Pillar(t.Center, c, 1.8f, () => Hit(t, total * 0.6, true)));
                        }
                        CritFx.Play();
                    }
                    break;
                }
            }
        }

        // ---------- 피해 ----------

        void Hit(Unit target, double amount, bool crit)
        {
            if (target == null || !target.IsAlive) return;
            target.TakeDamage(amount, crit);
        }

        void HitArea(Vector3 at, float radius, double amount, bool crit)
        {
            foreach (var e in AreaOf(at, radius)) Hit(e, amount, crit);
        }

        List<Unit> AreaOf(Vector3 at, float radius)
        {
            var list = new List<Unit>();
            foreach (var e in battle.LiveEnemies(unit))
            {
                Vector2 d = e.Center - at;
                d.y *= 1.6f; // 바닥은 위아래로 납작하게 봐요
                if (d.magnitude <= radius + 0.35f * e.transform.localScale.x) list.Add(e);
            }
            return list;
        }

        System.Collections.IEnumerator Chain(List<Unit> targets, int n, Color c, double each, bool crit)
        {
            for (int i = 0; i < n; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                SkillFx.Lightning(t.Center, c);
                Hit(t, each, crit);
                yield return new WaitForSeconds(0.1f);
            }
        }

        System.Collections.IEnumerator PoisonTicks(Unit target, double perTick, int ticks, Color c)
        {
            for (int i = 0; i < ticks; i++)
            {
                yield return new WaitForSeconds(0.6f);
                if (target == null || !target.IsAlive) yield break;
                FxPiece.Spawn(SpriteFactory.Glow, target.Center, new Color(c.r, c.g, c.b, 0.6f), 0.3f, 0.5f, 1.2f);
                Hit(target, perTick, false);
            }
        }

        static System.Collections.IEnumerator Delayed(float seconds, System.Collections.IEnumerator then)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            yield return then;
        }

        // ---------- 도움 ----------

        static Unit Nearest(List<Unit> list, Vector3 from)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var u in list)
            {
                float d = ((Vector2)(u.transform.position - from)).sqrMagnitude;
                if (d < bestD) { bestD = d; best = u; }
            }
            return best;
        }

        static List<Unit> ByDistance(List<Unit> list, Vector3 from)
        {
            var sorted = new List<Unit>(list);
            sorted.Sort((a, b) => ((Vector2)(a.transform.position - from)).sqrMagnitude.CompareTo(((Vector2)(b.transform.position - from)).sqrMagnitude));
            return sorted;
        }

        static Vector3 Middle(List<Unit> list)
        {
            if (list.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            foreach (var u in list) sum += u.Center;
            return sum / list.Count;
        }

        static Color GradeColor(GachaGrade grade)
        {
            switch (grade)
            {
                case GachaGrade.Mid: return new Color(0.45f, 0.95f, 0.5f);
                case GachaGrade.High: return new Color(0.45f, 0.75f, 1f);
                case GachaGrade.Top: return new Color(0.85f, 0.55f, 1f);
                case GachaGrade.Myth: return new Color(1f, 0.6f, 0.2f);
                default: return new Color(0.95f, 0.95f, 0.95f);
            }
        }
    }
}
