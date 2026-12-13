using System;
using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 스킬 이펙트 한 번에 필요한 정보: 시전자·대상 위치(캔버스 px), 맞는 순간에 부를 일.
    /// 쇼케이스의 triggerHit 이 처음 불리는 순간 onImpact (실제 피해·회복·버프)를 넣어요.
    /// </summary>
    public class FxSkillContext
    {
        public float cx, cy, tx, ty, angleToTarget;
        public float width = 760f, height = 560f;   // 쇼케이스 화면 크기 (성역 마법진 크기용)
        public float fieldCx, fieldCy;              // 전장 가운데 (성역)
        public Unit caster;
        public Action onImpact;
        /// <summary>맞는 순간 함께 터질 pixelfx 이펙트 (PixelFxSkills 가 걸어요).</summary>
        public Action onImpactFx;
        bool fired;

        public void Hit(string text, string color, bool heal = false, float shake = 6f)
        {
            if (shake > 0f) CritFx.Shake(shake / FxSystem.PxPerUnit * 0.8f);
            if (heal && caster != null) caster.Glow(0.6f);
            // 숫자 없는 글자(GUARD UP, TAUNT! …)만 띄워요. 피해 숫자는 게임이 실제 값으로 띄워요
            if (!string.IsNullOrEmpty(text) && text.IndexOfAny("0123456789".ToCharArray()) < 0)
            {
                Vector3 at = heal ? FxSystem.ToWorld(cx, cy - 70) : FxSystem.ToWorld(tx, ty - 70);
                DamagePopup.Show(at, text, FxColor.Parse(color));
            }
            Fire();
        }

        /// <summary>실제 효과를 아직 안 넣었으면 지금 넣어요 (한 번만).</summary>
        public void Fire()
        {
            if (fired) return;
            fired = true;
            onImpactFx?.Invoke();
            onImpact?.Invoke();
        }
    }

    /// <summary>
    /// 64종 스킬 이펙트 (보내 준 "RPG 64종 스킬 이펙트 쇼케이스"를 그대로 옮겼어요).
    /// 쇼케이스 id: {k 기사 | m 마법사 | a 궁수 | c 성직자}_{basic 기본 | low 하급 | mid 중급 | high 상급 | top 최상급 | mythic 신화}_{순서}
    /// 게임 스킬 id 와의 연결은 DemoId 에서 해요.
    /// </summary>
    public static class SkillEffects64
    {
        const float PI = Mathf.PI;
        static readonly string[] GradeNames = { "low", "mid", "high", "top", "mythic" };

        /// <summary>게임 스킬 id → 쇼케이스 id. knight_skill1 → k_basic_1, mage_sk_21 → m_high_2.</summary>
        public static string DemoId(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return null;
            int u = skillId.IndexOf('_');
            if (u <= 0) return null;
            string hero = skillId.Substring(0, u), rest = skillId.Substring(u + 1);
            string prefix;
            switch (hero)
            {
                case "knight": prefix = "k"; break;
                case "mage": prefix = "m"; break;
                case "archer": prefix = "a"; break;
                case "priest": case "cleric": prefix = "c"; break;
                default: return null;
            }
            if (rest.StartsWith("skill") && rest.Length > 5) return prefix + "_basic_" + rest.Substring(5);
            if (rest.StartsWith("sk_") && rest.Length >= 5)
            {
                int g = rest[3] - '0', i = rest[4] - '0';
                if (g >= 0 && g < GradeNames.Length && i >= 0) return prefix + "_" + GradeNames[g] + "_" + (i + 1);
            }
            return null;
        }

        // ---------- 쇼케이스와 같은 이름의 도우미 ----------
        static FxSystem Fx => FxSystem.I;
        static float rand(float min, float max) => UnityEngine.Random.Range(min, max);
        static float lerp(float a, float b, float t) => a + (b - a) * t;
        static Color Rgba(float r, float g, float b, float a) => FxColor.Rgba(r, g, b, a);
        static void addEffect(float duration, Action<FxCtx, float> draw) => Fx.AddEffect(duration, draw);
        static void addProjectile(FxProjectile p) => Fx.AddProjectile(p);
        static void spawnParticles(float x, float y, int count, PO o) => Fx.SpawnParticles(x, y, count, o);
        static void triggerFlash(string css, float alpha) => Fx.Flash(css, alpha);
        static void setTimeout(Action a, float ms) => Fx.After(ms / 1000f, a);
        static string[] C(params string[] colors) => colors;

        /// <summary>쇼케이스 효과음 → 게임 효과음.</summary>
        static void Sound(string type)
        {
            switch (type)
            {
                case "slash": AudioManager.Sfx("slash", 0.6f, 0.05f); break;
                case "arrow": AudioManager.Sfx("bow", 0.6f, 0.05f); break;
                case "shield": case "metal": AudioManager.Sfx("hit", 0.6f, 0.05f); break;
                case "explosion": case "heavy": AudioManager.Sfx("crit", 0.7f, 0.05f); break;
                case "magic": case "lightning": AudioManager.Sfx("magic", 0.6f, 0.05f); break;
                case "holy": AudioManager.Sfx("heal_cast", 0.6f, 0.05f); break;
                case "heal": AudioManager.Sfx("heal", 0.6f, 0.05f); break;
            }
        }

        /// <summary>이펙트를 재생해요. 표에 없는 스킬이면 false.</summary>
        public static bool Play(string skillId, FxSkillContext k)
        {
            string id = DemoId(skillId);
            if (id == null) return false;
            float cx = k.cx, cy = k.cy, tx = k.tx, ty = k.ty;
            float angleToTarget = Mathf.Atan2(ty - cy, tx - cx);
            k.angleToTarget = angleToTarget;
            float width = k.width, height = k.height;

            switch (id)
            {
                // =========================================================================
                // [기사 (KNIGHT) - 16종]
                // =========================================================================
                case "k_basic_1": // 방패 강타
                {
                    Sound("shield");
                    addEffect(0.55f, (ctx, p) =>
                    {
                        float ease = 1 - Mathf.Pow(1 - p, 3);
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.strokeStyle = Rgba(251, 191, 36, 1 - p);
                        ctx.lineWidth = 6 * (1 - p);
                        ctx.beginPath();
                        ctx.arc(0, 0, 20 + ease * 75, 0, PI * 2);
                        ctx.stroke();
                        // 방패 문양 투영
                        ctx.globalAlpha = Mathf.Sin(p * PI);
                        ctx.fillStyle = Rgba(245, 158, 11, 0.25f);
                        ctx.strokeStyle = "#fde047";
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.moveTo(-26, -32);
                        ctx.lineTo(26, -32);
                        ctx.lineTo(26, 4);
                        ctx.quadraticCurveTo(26, 28, 0, 40);
                        ctx.quadraticCurveTo(-26, 28, -26, 4);
                        ctx.closePath();
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 22, new PO { colors = C("#fde047", "#f59e0b", "#ffffff"), speedMin = 2, speedMax = 8, shape = "spark" });
                    k.Hit("1,240", "#fbbf24", false, 7);
                    break;
                }

                case "k_basic_2": // 도발
                {
                    Sound("heavy");
                    addEffect(0.75f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        for (int i = 0; i < 2; i++)
                        {
                            float rp = Mathf.Max(0, Mathf.Min(1, p * 1.2f - i * 0.2f));
                            ctx.strokeStyle = Rgba(239, 68, 68, 1 - rp);
                            ctx.lineWidth = 5 * (1 - rp);
                            ctx.beginPath();
                            ctx.arc(0, 0, 25 + rp * 160, 0, PI * 2);
                            ctx.stroke();
                        }
                        // 머리 위 분노 마크 (#)
                        float bounce = Mathf.Sin(p * PI * 3) * 4;
                        ctx.translate(0, -68 + bounce);
                        ctx.strokeStyle = Rgba(248, 113, 113, 1 - p * 0.6f);
                        ctx.lineWidth = 3.5f;
                        ctx.beginPath();
                        ctx.moveTo(-10, -4); ctx.lineTo(10, -4);
                        ctx.moveTo(-10, 4); ctx.lineTo(10, 4);
                        ctx.moveTo(-4, -10); ctx.lineTo(-4, 10);
                        ctx.moveTo(4, -10); ctx.lineTo(4, 10);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 24, new PO { colors = C("#ef4444", "#f87171", "#fca5a5"), speedMin = 2, speedMax = 6 });
                    k.Hit("TAUNT!", "#f87171", true, 4);
                    break;
                }

                case "k_low_1": // 베기
                {
                    Sound("slash");
                    addEffect(0.38f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.rotate(angleToTarget);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(226, 232, 240, alpha);
                        ctx.lineWidth = 14 * (1 - p * 0.5f);
                        ctx.lineCap = "round";
                        ctx.beginPath();
                        ctx.arc(-25, 0, 75, -PI * 0.42f, PI * 0.42f);
                        ctx.stroke();
                        ctx.strokeStyle = Rgba(56, 189, 248, alpha);
                        ctx.lineWidth = 5;
                        ctx.beginPath();
                        ctx.arc(-20, 0, 82, -PI * 0.38f, PI * 0.38f);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 18, new PO { colors = C("#ffffff", "#bae6fd", "#94a3b8"), speedMin = 3, speedMax = 9, shape = "spark" });
                    k.Hit("2,480", "#e2e8f0", false, 5);
                    break;
                }

                case "k_low_2": // 방패 막기
                {
                    Sound("shield");
                    addEffect(0.85f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx + 28, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = p < 0.8f ? 1 : (1 - p) / 0.2f;
                        var grad = ctx.createRadialGradient(0, 0, 10, 0, 0, 65);
                        grad.addColorStop(0, Rgba(59, 130, 246, 0.1f * alpha));
                        grad.addColorStop(1, Rgba(96, 165, 250, 0.65f * alpha));
                        ctx.fillStyle = grad;
                        ctx.strokeStyle = Rgba(147, 197, 253, alpha);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.arc(0, 0, 62, -PI * 0.48f, PI * 0.48f);
                        ctx.closePath();
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx + 45, cy, 18, new PO { colors = C("#60a5fa", "#93c5fd", "#ffffff"), speedMin = 1, speedMax = 4 });
                    k.Hit("GUARD UP", "#60a5fa", true, 0);
                    break;
                }

                case "k_low_3": // 돌진
                {
                    Sound("slash");
                    float startX = cx, startY = cy;
                    float endX = tx - Mathf.Cos(angleToTarget) * 55;
                    float endY = ty - Mathf.Sin(angleToTarget) * 55;
                    addEffect(0.45f, (ctx, p) =>
                    {
                        float ease = 1 - Mathf.Pow(1 - p, 3);
                        float curX = lerp(startX, endX, ease);
                        float curY = lerp(startY, endY, ease);
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        ctx.strokeStyle = Rgba(56, 189, 248, 1 - p);
                        ctx.lineWidth = 18 * (1 - p);
                        ctx.beginPath();
                        ctx.moveTo(startX, startY);
                        ctx.lineTo(curX, curY);
                        ctx.stroke();
                        // 잔상 대신 머리 쪽 빛
                        ctx.fillStyle = Rgba(186, 230, 253, 0.6f * (1 - p));
                        ctx.beginPath();
                        ctx.arc(curX, curY, 22, 0, PI * 2);
                        ctx.fill();
                        ctx.restore();
                    });
                    spawnParticles(endX, endY, 24, new PO { colors = C("#38bdf8", "#bae6fd", "#ffffff"), speedMin = 2, speedMax = 8 });
                    k.Hit("2,950", "#38bdf8", false, 8);
                    break;
                }

                case "k_mid_1": // 회오리 베기
                {
                    Sound("slash");
                    addEffect(0.65f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float rot = p * PI * 5;
                        float alpha = Mathf.Sin(p * PI);
                        for (int i = 0; i < 3; i++)
                        {
                            ctx.save();
                            ctx.rotate(rot + (i * PI * 2) / 3);
                            ctx.strokeStyle = Rgba(56, 189, 248, alpha * 0.85f);
                            ctx.lineWidth = 10 - i * 2;
                            ctx.beginPath();
                            ctx.arc(0, 0, 65 + i * 24, 0, PI * 1.35f);
                            ctx.stroke();
                            ctx.restore();
                        }
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 35, new PO { colors = C("#38bdf8", "#e0f2fe", "#ffffff"), speedMin = 3, speedMax = 10, shape = "spark" });
                    k.Hit("4,620", "#38bdf8", false, 7);
                    break;
                }

                case "k_mid_2": // 질풍 찌르기
                {
                    Sound("slash");
                    addEffect(0.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        var grad = ctx.createLinearGradient(cx, cy, tx + 90, ty);
                        grad.addColorStop(0, Rgba(16, 185, 129, 0));
                        grad.addColorStop(0.5f, Rgba(52, 211, 153, alpha));
                        grad.addColorStop(1, Rgba(255, 255, 255, alpha));
                        ctx.strokeStyle = grad;
                        ctx.lineWidth = 22 * (1 - p * 0.4f);
                        ctx.beginPath();
                        ctx.moveTo(cx, cy);
                        ctx.lineTo(tx + Mathf.Cos(angleToTarget) * 110, ty + Mathf.Sin(angleToTarget) * 110);
                        ctx.stroke();
                        // 원뿔형 바람 충격파
                        ctx.translate(tx, ty);
                        ctx.rotate(angleToTarget);
                        ctx.strokeStyle = Rgba(167, 243, 208, alpha);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.moveTo(40, 0);
                        ctx.lineTo(-35, -35 * (1 + p));
                        ctx.moveTo(40, 0);
                        ctx.lineTo(-35, 35 * (1 + p));
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 30, new PO { colors = C("#10b981", "#6ee7b7", "#ffffff"), speedMin = 4, speedMax = 12, shape = "spark" });
                    k.Hit("5,180!", "#34d399", false, 8);
                    break;
                }

                case "k_mid_3": // 철벽
                {
                    Sound("metal");
                    addEffect(1.0f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        float alpha = p < 0.8f ? 1 : (1 - p) / 0.2f;
                        ctx.strokeStyle = Rgba(148, 163, 184, alpha);
                        ctx.fillStyle = Rgba(71, 85, 105, 0.28f * alpha);
                        ctx.lineWidth = 3.5f;
                        const float r = 68;
                        ctx.beginPath();
                        for (int i = 0; i < 6; i++)
                        {
                            float a = (i * PI) / 3 - PI / 6;
                            float px = Mathf.Cos(a) * r, py = Mathf.Sin(a) * r;
                            if (i == 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
                        }
                        ctx.closePath();
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 28, new PO { colors = C("#cbd5e1", "#94a3b8", "#38bdf8"), speedMin = 1, speedMax = 5, shape = "shard" });
                    k.Hit("IRON WALL", "#94a3b8", true, 0);
                    break;
                }

                case "k_high_1": // 연속 베기
                {
                    Sound("slash");
                    float[] slashA = { -0.7f, 0.7f, -0.2f, 1.2f, 0f };
                    float[] slashDelay = { 0f, 0.1f, 0.2f, 0.3f, 0.4f };
                    for (int idx0 = 0; idx0 < 5; idx0++)
                    {
                        int idx = idx0;
                        float sa = slashA[idx], sd = slashDelay[idx];
                        addEffect(0.55f, (ctx, p) =>
                        {
                            if (p < sd) return;
                            float lp = (p - sd) / (1 - sd);
                            ctx.save();
                            ctx.translate(tx + rand(-12, 12), ty + rand(-12, 12));
                            ctx.rotate(sa);
                            ctx.globalCompositeOperation = "lighter";
                            float alpha = Mathf.Sin(lp * PI);
                            ctx.strokeStyle = idx == 4 ? Rgba(251, 191, 36, alpha) : Rgba(192, 132, 252, alpha);
                            ctx.lineWidth = idx == 4 ? 14 : 9;
                            ctx.beginPath();
                            ctx.moveTo(-95, 0);
                            ctx.lineTo(95, 0);
                            ctx.stroke();
                            ctx.restore();
                        });
                    }
                    spawnParticles(tx, ty, 45, new PO { colors = C("#c084fc", "#fbbf24", "#ffffff"), speedMin = 3, speedMax = 12, shape = "spark" });
                    k.Hit("9,840!", "#c084fc", false, 11);
                    break;
                }

                case "k_high_2": // 빛의 방패
                {
                    Sound("holy");
                    addEffect(1.0f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        var grad = ctx.createLinearGradient(0, -260, 0, 50);
                        grad.addColorStop(0, Rgba(253, 224, 71, 0));
                        grad.addColorStop(0.5f, Rgba(253, 224, 71, 0.35f * alpha));
                        grad.addColorStop(1, Rgba(254, 240, 138, 0.65f * alpha));
                        ctx.fillStyle = grad;
                        ctx.fillRect(-45, -260, 90, 310);
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.arc(0, 0, 68, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 36, new PO { colors = C("#fde047", "#fbbf24", "#ffffff"), speedMin = 1, speedMax = 5, gravity = -0.05f });
                    k.Hit("HOLY AEGIS", "#fde047", true, 0);
                    break;
                }

                case "k_high_3": // 전투의 함성
                {
                    Sound("heavy");
                    triggerFlash("#f59e0b", 0.25f);
                    addEffect(0.85f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        for (int i = 0; i < 3; i++)
                        {
                            float rp = Mathf.Max(0, Mathf.Min(1, p * 1.3f - i * 0.15f));
                            ctx.strokeStyle = i % 2 == 0 ? Rgba(239, 68, 68, 1 - rp) : Rgba(251, 191, 36, 1 - rp);
                            ctx.lineWidth = 8 * (1 - rp);
                            ctx.beginPath();
                            ctx.ellipse(0, 15, 30 + rp * 210, 14 + rp * 85, 0, 0, PI * 2);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 48, new PO { colors = C("#ef4444", "#fbbf24", "#ffffff"), speedMin = 2, speedMax = 9, gravity = -0.15f });
                    k.Hit("WAR CRY!", "#fbbf24", true, 10);
                    break;
                }

                case "k_top_1": // 화염 일격
                {
                    Sound("explosion");
                    triggerFlash("#f97316", 0.35f);
                    addEffect(0.9f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        var grad = ctx.createLinearGradient(0, -180, 0, 50);
                        grad.addColorStop(0, Rgba(251, 146, 60, alpha));
                        grad.addColorStop(0.6f, Rgba(239, 68, 68, alpha));
                        grad.addColorStop(1, Rgba(254, 240, 138, alpha));
                        ctx.fillStyle = grad;
                        ctx.beginPath();
                        ctx.moveTo(0, -190 * (1 - p * 0.3f));
                        ctx.quadraticCurveTo(55, -50, 18, 45);
                        ctx.lineTo(-18, 45);
                        ctx.quadraticCurveTo(-55, -50, 0, -190 * (1 - p * 0.3f));
                        ctx.fill();
                        // 지면 용암 균열
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.lineWidth = 4;
                        for (int i = -2; i <= 2; i++)
                        {
                            ctx.beginPath();
                            ctx.moveTo(0, 25);
                            ctx.lineTo(i * 45, 35 + Mathf.Abs(i) * 12);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 65, new PO { colors = C("#f97316", "#ef4444", "#fde047"), speedMin = 3, speedMax = 13, gravity = -0.08f });
                    k.Hit("18,450!", "#fb923c", false, 15);
                    break;
                }

                case "k_top_2": // 수호의 성채
                {
                    Sound("shield");
                    addEffect(1.25f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.fillStyle = Rgba(245, 158, 11, 0.22f * alpha);
                        ctx.lineWidth = 3;
                        for (int i = -2; i <= 2; i++)
                        {
                            float bx = i * 32;
                            float bh = 95 - Mathf.Abs(i) * 12;
                            ctx.fillRect(bx - 12, 35 - bh, 24, bh);
                            ctx.strokeRect(bx - 12, 35 - bh, 24, bh);
                        }
                        ctx.beginPath();
                        ctx.ellipse(0, 35, 110, 32, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 50, new PO { colors = C("#fbbf24", "#fde047", "#ffffff"), speedMin = 1, speedMax = 6, gravity = -0.08f });
                    k.Hit("CITADEL GUARD", "#fbbf24", true, 6);
                    break;
                }

                case "k_top_3": // 대지 폭발
                {
                    Sound("explosion");
                    triggerFlash("#d97706", 0.3f);
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 25);
                        float alpha = 1 - p;
                        ctx.globalCompositeOperation = "lighter";
                        for (int i = -2; i <= 2; i++)
                        {
                            float h = (140 - Mathf.Abs(i) * 28) * Mathf.Sin(Mathf.Min(1, p * 2) * (PI / 2));
                            ctx.fillStyle = Rgba(234, 88, 12, alpha * 0.8f);
                            ctx.fillRect(i * 34 - 10, -h, 20, h);
                        }
                        ctx.globalCompositeOperation = "source-over";
                        ctx.fillStyle = Rgba(120, 113, 108, alpha);
                        for (int i = 0; i < 8; i++)
                        {
                            float rx = (i - 3.5f) * 26;
                            float ry = -Mathf.Sin(p * PI) * (90 + (i % 3) * 35);
                            ctx.fillRect(rx - 8, ry - 8, 16, 16);
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty + 20, 65, new PO { colors = C("#f97316", "#a8a29e", "#fde047"), speedMin = 3, speedMax = 14, gravity = 0.25f, shape = "shard" });
                    k.Hit("21,300!", "#f59e0b", false, 16);
                    break;
                }

                case "k_mythic_1": // 수호신 강림
                {
                    Sound("holy");
                    Sound("explosion");
                    triggerFlash("#fef08a", 0.55f);
                    addEffect(1.4f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = p < 0.75f ? 1 : (1 - p) / 0.25f;
                        var beamGrad = ctx.createLinearGradient(0, -400, 0, 40);
                        beamGrad.addColorStop(0, Rgba(253, 224, 71, 0));
                        beamGrad.addColorStop(0.5f, Rgba(253, 224, 71, 0.45f * alpha));
                        beamGrad.addColorStop(1, Rgba(255, 255, 255, 0.85f * alpha));
                        ctx.fillStyle = beamGrad;
                        ctx.fillRect(-85, -400, 170, 440);
                        // 거대한 빛의 수호신 실루엣 & 대검 강림
                        float dropY = -180 * Mathf.Pow(1 - Mathf.Min(1, p * 2.5f), 2);
                        ctx.save();
                        ctx.translate(0, dropY);
                        ctx.fillStyle = Rgba(254, 240, 138, 0.4f * alpha);
                        ctx.beginPath();
                        ctx.moveTo(0, -110);
                        ctx.quadraticCurveTo(-150, -180, -120, -40);
                        ctx.quadraticCurveTo(-60, -60, 0, -70);
                        ctx.quadraticCurveTo(60, -60, 120, -40);
                        ctx.quadraticCurveTo(150, -180, 0, -110);
                        ctx.fill();
                        // 심판의 대검
                        ctx.fillStyle = Rgba(255, 255, 255, 0.95f * alpha);
                        ctx.beginPath();
                        ctx.moveTo(0, 35);
                        ctx.lineTo(16, -150);
                        ctx.lineTo(0, -190);
                        ctx.lineTo(-16, -150);
                        ctx.closePath();
                        ctx.fill();
                        ctx.fillRect(-45, -145, 90, 10);
                        ctx.restore();
                        // 지면 성광 폭발 링
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.lineWidth = 8 * alpha;
                        ctx.beginPath();
                        ctx.ellipse(0, 25, 40 + p * 240, 18 + p * 90, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 110, new PO { colors = C("#fef08a", "#fbbf24", "#ffffff", "#f43f5e"), speedMin = 3, speedMax = 16, shape = "spark" });
                    k.Hit("64,999!!", "#fde047", false, 22);
                    break;
                }

                case "k_mythic_2": // 성광 폭발
                {
                    Sound("explosion");
                    triggerFlash("#ffffff", 0.7f);
                    addEffect(1.3f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float ease = 1 - Mathf.Pow(1 - p, 3);
                        float alpha = 1 - p;
                        float radius = 30 + ease * 270;
                        var grad = ctx.createRadialGradient(0, 0, 10, 0, 0, radius);
                        grad.addColorStop(0, Rgba(255, 255, 255, alpha));
                        grad.addColorStop(0.45f, Rgba(254, 240, 138, alpha * 0.85f));
                        grad.addColorStop(0.8f, Rgba(245, 158, 11, alpha * 0.5f));
                        grad.addColorStop(1, Rgba(245, 158, 11, 0));
                        ctx.fillStyle = grad;
                        ctx.beginPath();
                        ctx.arc(0, 0, radius, 0, PI * 2);
                        ctx.fill();
                        // 십자 섬광
                        ctx.strokeStyle = Rgba(255, 255, 255, alpha);
                        ctx.lineWidth = 12 * alpha;
                        ctx.beginPath();
                        ctx.moveTo(-radius * 1.3f, 0); ctx.lineTo(radius * 1.3f, 0);
                        ctx.moveTo(0, -radius * 1.3f); ctx.lineTo(0, radius * 1.3f);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 120, new PO { colors = C("#ffffff", "#fef08a", "#fbbf24", "#38bdf8"), speedMin = 4, speedMax = 18 });
                    k.Hit("77,777!!", "#ffffff", false, 24);
                    break;
                }

                // =========================================================================
                // [마법사 (MAGE) - 16종]
                // =========================================================================
                case "m_basic_1": // 파이어볼
                {
                    Sound("magic");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy - 10, tx = tx, ty = ty, speed = 15,
                        onTick = pr => spawnParticles(pr.x, pr.y, 2, new PO { colors = C("#f97316", "#fde047"), speedMin = 0.5f, speedMax = 2.5f, sizeMax = 5 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.globalCompositeOperation = "lighter";
                            var g = ctx.createRadialGradient(pr.x, pr.y, 2, pr.x, pr.y, 20);
                            g.addColorStop(0, "#ffffff");
                            g.addColorStop(0.4f, "#fb923c");
                            g.addColorStop(1, Rgba(239, 68, 68, 0));
                            ctx.fillStyle = g;
                            ctx.beginPath();
                            ctx.arc(pr.x, pr.y, 20, 0, PI * 2);
                            ctx.fill();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("explosion");
                            spawnParticles(tx, ty, 30, new PO { colors = C("#f97316", "#ef4444", "#fde047"), speedMin = 2, speedMax = 9 });
                            k.Hit("1,580", "#fb923c", false, 6);
                        }
                    });
                    break;
                }

                case "m_basic_2": // 순간이동
                {
                    Sound("magic");
                    float destX = Mathf.Max(cx - 400, Mathf.Min(cx + 200, cx - 85)); // 게임에서는 제자리 근처로 (쇼케이스: 대상 앞)
                    float destY = cy;
                    spawnParticles(cx, cy, 32, new PO { colors = C("#a855f7", "#e879f9", "#38bdf8"), speedMin = 2, speedMax = 7 });
                    addEffect(0.5f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        float[,] pts = { { cx, cy, (1 - p) * 55 }, { destX, destY, p * 55 } };
                        for (int i = 0; i < 2; i++)
                        {
                            ctx.strokeStyle = Rgba(192, 132, 252, Mathf.Sin(p * PI));
                            ctx.lineWidth = 4;
                            ctx.beginPath();
                            ctx.arc(pts[i, 0], pts[i, 1], Mathf.Max(2, pts[i, 2]), 0, PI * 2);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    setTimeout(() =>
                    {
                        spawnParticles(destX, destY, 32, new PO { colors = C("#a855f7", "#e879f9", "#ffffff"), speedMin = 2, speedMax = 7 });
                        k.Hit("BLINK", "#e879f9", true, 0);
                    }, 180);
                    break;
                }

                case "m_low_1": // 불화살 (3발)
                {
                    for (int i0 = 0; i0 < 3; i0++)
                    {
                        int i = i0;
                        setTimeout(() =>
                        {
                            Sound("arrow");
                            float offsetY = (i - 1) * 18;
                            addProjectile(new FxProjectile
                            {
                                x = cx, y = cy + offsetY, tx = tx, ty = ty + offsetY * 0.4f, speed = 20,
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.translate(pr.x, pr.y);
                                    ctx.rotate(Mathf.Atan2(pr.ty - pr.y, pr.tx - pr.x));
                                    ctx.globalCompositeOperation = "lighter";
                                    ctx.fillStyle = "#fde047";
                                    ctx.beginPath();
                                    ctx.moveTo(22, 0); ctx.lineTo(-18, -6); ctx.lineTo(-12, 0); ctx.lineTo(-18, 6);
                                    ctx.closePath();
                                    ctx.fill();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    spawnParticles(tx, ty, 14, new PO { colors = C("#f97316", "#fde047"), speedMin = 2, speedMax = 7 });
                                    k.Hit("1,120", "#fb923c", false, 3);
                                }
                            });
                        }, i * 110);
                    }
                    break;
                }

                case "m_low_2": // 비전 폭발
                {
                    Sound("magic");
                    addEffect(0.65f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        float r = 20 + p * 110;
                        ctx.strokeStyle = Rgba(192, 132, 252, alpha);
                        ctx.lineWidth = 5 * alpha;
                        ctx.beginPath();
                        ctx.arc(0, 0, r, 0, PI * 2);
                        ctx.stroke();
                        // 비전 삼각형 룬
                        ctx.rotate(p * 2);
                        ctx.beginPath();
                        for (int i = 0; i < 3; i++)
                        {
                            float a = (i * PI * 2) / 3;
                            float px = Mathf.Cos(a) * r * 0.8f, py = Mathf.Sin(a) * r * 0.8f;
                            if (i == 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
                        }
                        ctx.closePath();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 35, new PO { colors = C("#a855f7", "#e879f9", "#ffffff"), speedMin = 2, speedMax = 9 });
                    k.Hit("3,140", "#c084fc", false, 6);
                    break;
                }

                case "m_low_3": // 마나 보호막
                {
                    Sound("magic");
                    addEffect(1.1f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = p < 0.8f ? 1 : (1 - p) / 0.2f;
                        var grad = ctx.createRadialGradient(0, 0, 15, 0, 0, 64);
                        grad.addColorStop(0, Rgba(14, 165, 233, 0.1f * alpha));
                        grad.addColorStop(0.8f, Rgba(56, 189, 248, 0.45f * alpha));
                        grad.addColorStop(1, Rgba(186, 230, 253, 0.8f * alpha));
                        ctx.fillStyle = grad;
                        ctx.beginPath();
                        ctx.arc(0, 0, 64, 0, PI * 2);
                        ctx.fill();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 24, new PO { colors = C("#38bdf8", "#7dd3fc", "#ffffff"), speedMin = 1, speedMax = 4 });
                    k.Hit("MANA SHIELD", "#38bdf8", true, 0);
                    break;
                }

                case "m_mid_1": // 파이어볼 (강화)
                {
                    Sound("magic");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy - 15, tx = tx, ty = ty, speed = 14,
                        onTick = pr => spawnParticles(pr.x, pr.y, 4, new PO { colors = C("#ef4444", "#f97316", "#fde047"), speedMin = 1, speedMax = 4, sizeMax = 8 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.globalCompositeOperation = "lighter";
                            var g = ctx.createRadialGradient(pr.x, pr.y, 4, pr.x, pr.y, 34);
                            g.addColorStop(0, "#ffffff");
                            g.addColorStop(0.4f, "#f97316");
                            g.addColorStop(1, Rgba(220, 38, 38, 0));
                            ctx.fillStyle = g;
                            ctx.beginPath();
                            ctx.arc(pr.x, pr.y, 34, 0, PI * 2);
                            ctx.fill();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("explosion");
                            triggerFlash("#f97316", 0.28f);
                            addEffect(1.0f, (ctx, p) =>
                            {
                                ctx.save();
                                ctx.translate(tx, ty + 22);
                                ctx.globalCompositeOperation = "lighter";
                                ctx.fillStyle = Rgba(239, 68, 68, (1 - p) * 0.5f);
                                ctx.beginPath();
                                ctx.ellipse(0, 0, 95, 32, 0, 0, PI * 2);
                                ctx.fill();
                                ctx.restore();
                            });
                            spawnParticles(tx, ty, 55, new PO { colors = C("#ef4444", "#f97316", "#fde047"), speedMin = 3, speedMax = 12 });
                            k.Hit("5,890!", "#f97316", false, 11);
                        }
                    });
                    break;
                }

                case "m_mid_2": // 번개
                {
                    Sound("lightning");
                    triggerFlash("#bae6fd", 0.35f);
                    var pts = new System.Collections.Generic.List<Vector2>();
                    float curY = ty - 340, curX = tx;
                    while (curY < ty)
                    {
                        pts.Add(new Vector2(curX, curY));
                        curY += 35;
                        curX = tx + rand(-24, 24);
                    }
                    pts.Add(new Vector2(tx, ty));
                    addEffect(0.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        ctx.strokeStyle = Rgba(56, 189, 248, alpha);
                        ctx.lineWidth = 12 * alpha;
                        ctx.beginPath();
                        for (int i = 0; i < pts.Count; i++) { if (i == 0) ctx.moveTo(pts[i].x, pts[i].y); else ctx.lineTo(pts[i].x, pts[i].y); }
                        ctx.stroke();
                        ctx.strokeStyle = Rgba(255, 255, 255, alpha);
                        ctx.lineWidth = 4 * alpha;
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 40, new PO { colors = C("#38bdf8", "#fde047", "#ffffff"), speedMin = 3, speedMax = 12, shape = "spark" });
                    k.Hit("6,420!", "#38bdf8", false, 10);
                    break;
                }

                case "m_mid_3": // 서리 결정
                {
                    Sound("magic");
                    float[,] crystals = { { -45, 65, 14 }, { -18, 95, 18 }, { 12, 110, 20 }, { 42, 70, 15 } };
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 20);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = p < 0.7f ? 1 : (1 - p) / 0.3f;
                        float grow = Mathf.Min(1, p * 3);
                        for (int i = 0; i < 4; i++)
                        {
                            float x = crystals[i, 0], h = crystals[i, 1], w = crystals[i, 2];
                            ctx.fillStyle = Rgba(125, 211, 252, 0.7f * alpha);
                            ctx.strokeStyle = Rgba(255, 255, 255, alpha);
                            ctx.lineWidth = 2;
                            ctx.beginPath();
                            ctx.moveTo(x - w, 0);
                            ctx.lineTo(x, -h * grow);
                            ctx.lineTo(x + w, 0);
                            ctx.closePath();
                            ctx.fill();
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 45, new PO { colors = C("#7dd3fc", "#e0f2fe", "#ffffff"), speedMin = 2, speedMax = 9, shape = "shard" });
                    k.Hit("5,740", "#7dd3fc", false, 7);
                    break;
                }

                case "m_high_1": // 메테오
                {
                    Sound("magic");
                    addProjectile(new FxProjectile
                    {
                        x = tx - 260, y = ty - 380, tx = tx, ty = ty, speed = 18,
                        onTick = pr => spawnParticles(pr.x, pr.y, 6, new PO { colors = C("#ef4444", "#f97316", "#fde047"), speedMin = 1, speedMax = 5, sizeMax = 12 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.globalCompositeOperation = "lighter";
                            var g = ctx.createRadialGradient(pr.x, pr.y, 8, pr.x, pr.y, 58);
                            g.addColorStop(0, "#ffffff");
                            g.addColorStop(0.35f, "#fb923c");
                            g.addColorStop(0.75f, "#dc2626");
                            g.addColorStop(1, Rgba(220, 38, 38, 0));
                            ctx.fillStyle = g;
                            ctx.beginPath();
                            ctx.arc(pr.x, pr.y, 58, 0, PI * 2);
                            ctx.fill();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("explosion");
                            triggerFlash("#f97316", 0.5f);
                            addEffect(1.0f, (ctx, p) =>
                            {
                                ctx.save();
                                ctx.translate(tx, ty);
                                ctx.globalCompositeOperation = "lighter";
                                ctx.strokeStyle = Rgba(251, 146, 60, 1 - p);
                                ctx.lineWidth = 10 * (1 - p);
                                ctx.beginPath();
                                ctx.ellipse(0, 20, 30 + p * 220, 12 + p * 85, 0, 0, PI * 2);
                                ctx.stroke();
                                ctx.restore();
                            });
                            spawnParticles(tx, ty, 90, new PO { colors = C("#ef4444", "#f97316", "#fde047", "#ffffff"), speedMin = 3, speedMax = 16 });
                            k.Hit("16,800!", "#f97316", false, 18);
                        }
                    });
                    break;
                }

                case "m_high_2": // 연쇄 번개
                {
                    Sound("lightning");
                    triggerFlash("#38bdf8", 0.25f);
                    Vector2[] nodes =
                    {
                        new Vector2(cx + 25, cy - 10),
                        new Vector2(lerp(cx, tx, 0.35f), lerp(cy, ty, 0.35f) - 65),
                        new Vector2(lerp(cx, tx, 0.68f), lerp(cy, ty, 0.68f) + 55),
                        new Vector2(tx, ty),
                        new Vector2(tx + 75, ty - 50),
                        new Vector2(tx - 45, ty + 45),
                    };
                    addEffect(0.55f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        ctx.strokeStyle = Rgba(56, 189, 248, alpha);
                        ctx.lineWidth = 7 * alpha;
                        ctx.beginPath();
                        for (int i = 0; i < nodes.Length; i++)
                        {
                            float jx = nodes[i].x + rand(-8, 8), jy = nodes[i].y + rand(-8, 8);
                            if (i == 0) ctx.moveTo(jx, jy); else ctx.lineTo(jx, jy);
                        }
                        ctx.stroke();
                        ctx.strokeStyle = Rgba(255, 255, 255, alpha);
                        ctx.lineWidth = 2.5f * alpha;
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 50, new PO { colors = C("#38bdf8", "#fde047", "#ffffff"), speedMin = 3, speedMax = 12, shape = "spark" });
                    k.Hit("13,450!", "#38bdf8", false, 11);
                    break;
                }

                case "m_high_3": // 비전 폭풍
                {
                    Sound("magic");
                    addEffect(1.2f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty - 220);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(232, 121, 249, alpha);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.ellipse(0, 0, 140, 42, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    for (int i0 = 0; i0 < 12; i0++)
                    {
                        int i = i0;
                        setTimeout(() =>
                        {
                            float ox = tx + rand(-100, 100);
                            float oy = ty + rand(-30, 30);
                            addProjectile(new FxProjectile
                            {
                                x = ox + rand(-30, 30), y = ty - 220, tx = ox, ty = oy, speed = 20,
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.globalCompositeOperation = "lighter";
                                    ctx.fillStyle = "#f0abfc";
                                    ctx.beginPath();
                                    ctx.arc(pr.x, pr.y, 9, 0, PI * 2);
                                    ctx.fill();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    spawnParticles(ox, oy, 12, new PO { colors = C("#c084fc", "#f472b6", "#ffffff"), speedMin = 2, speedMax = 7 });
                                    if (i % 3 == 0) k.Hit("3,420", "#e879f9", false, 4);
                                }
                            });
                        }, i * 70);
                    }
                    break;
                }

                case "m_top_1": // 눈보라
                {
                    Sound("magic");
                    addEffect(1.35f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(125, 211, 252, alpha);
                        ctx.fillStyle = Rgba(56, 189, 248, 0.18f * alpha);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.ellipse(0, 22, 165, 52, 0, 0, PI * 2);
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    for (int i0 = 0; i0 < 16; i0++)
                    {
                        int i = i0;
                        setTimeout(() =>
                        {
                            float ox = tx + rand(-130, 130);
                            float oy = ty + rand(-25, 25);
                            spawnParticles(ox, oy - 160, 4, new PO
                            {
                                colors = C("#e0f2fe", "#7dd3fc", "#ffffff"),
                                speedMin = 6, speedMax = 12,
                                angleMin = PI * 0.45f, angleMax = PI * 0.65f,
                                shape = "shard"
                            });
                            if (i % 4 == 0)
                            {
                                spawnParticles(ox, oy, 10, new PO { colors = C("#bae6fd", "#ffffff"), speedMin = 2, speedMax = 6 });
                                k.Hit("4,890", "#7dd3fc", false, 4);
                            }
                        }, i * 65);
                    }
                    break;
                }

                case "m_top_2": // 화염 소용돌이
                {
                    Sound("explosion");
                    addEffect(1.35f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 25);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        const int layers = 14;
                        for (int i = 0; i < layers; i++)
                        {
                            float ratio = i / (float)layers;
                            float y = -ratio * 240;
                            float r = 28 + ratio * 75 + Mathf.Sin(p * 18 + i) * 12;
                            ctx.strokeStyle = i % 2 == 0 ? Rgba(249, 115, 22, alpha * 0.85f) : Rgba(253, 224, 71, alpha * 0.85f);
                            ctx.lineWidth = 8;
                            ctx.beginPath();
                            ctx.ellipse(Mathf.Sin(p * 15 + i) * 14, y, r, r * 0.28f, 0, 0, PI * 2);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 75, new PO { colors = C("#f97316", "#ef4444", "#fde047"), speedMin = 2, speedMax = 11, gravity = -0.22f });
                    k.Hit("24,600!", "#fb923c", false, 14);
                    break;
                }

                case "m_top_3": // 해일 소용돌이
                {
                    Sound("magic");
                    addEffect(1.35f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 25);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        for (int i = 0; i < 14; i++)
                        {
                            float ratio = i / 14f;
                            float y = -ratio * 230;
                            float r = 32 + ratio * 80 + Mathf.Cos(p * 16 + i) * 12;
                            ctx.strokeStyle = i % 2 == 0 ? Rgba(14, 165, 233, alpha * 0.85f) : Rgba(186, 230, 253, alpha * 0.85f);
                            ctx.lineWidth = 9;
                            ctx.beginPath();
                            ctx.ellipse(Mathf.Cos(p * 14 + i) * 14, y, r, r * 0.3f, 0, 0, PI * 2);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 75, new PO { colors = C("#0ea5e9", "#38bdf8", "#e0f2fe", "#ffffff"), speedMin = 3, speedMax = 12, gravity = 0.12f });
                    k.Hit("23,900!", "#38bdf8", false, 13);
                    break;
                }

                case "m_mythic_1": // 은하 소용돌이
                {
                    // 뒤에 깔리는 보라 은하(pixelfx black-hole)에 맞춰, 기울어진 원반 위로 별이 돌며 빨려 들고(0~0.68)
                    // → 가운데로 접혀 들고 → 별빛 고리가 퍼져요. 두꺼운 흰 팔·검은 원은 없애서 캐릭터·숫자를 가리지 않게.
                    Sound("magic");
                    triggerFlash("#7c3aed", 0.25f);
                    const float dur = 1.9f, burstAt = 0.68f, tilt = 0.42f;
                    float gx = tx, gy = ty - 20; // 은하(black-hole) 가운데와 맞춤

                    // 나선 팔 별 (3개 팔 × 34개)
                    const int arms = 3, perArm = 34;
                    var starT = new float[arms * perArm];
                    var starJit = new float[arms * perArm];
                    var starSize = new float[arms * perArm];
                    for (int i = 0; i < starT.Length; i++)
                    {
                        starT[i] = (i % perArm) / (float)perArm + rand(0f, 0.02f);
                        starJit[i] = rand(-0.22f, 0.22f);
                        starSize[i] = rand(2f, 5f);
                    }
                    // 바깥에서 빨려 드는 별
                    const int fallN = 28;
                    var fallA = new float[fallN];
                    var fallR = new float[fallN];
                    var fallD = new float[fallN];
                    for (int i = 0; i < fallN; i++)
                    {
                        fallA[i] = rand(0f, PI * 2);
                        fallR[i] = rand(210f, 300f);
                        fallD[i] = rand(0f, 0.25f);
                    }

                    addEffect(dur, (ctx, p) =>
                    {
                        float grow = 1 - Mathf.Pow(1 - Mathf.Clamp01(p / 0.22f), 3);
                        float fold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(burstAt - 0.12f, burstAt, p));
                        float s = grow * (1 - fold * 0.9f);
                        float fade = p < burstAt ? 1f : 0f;
                        float spin = p * PI * 2.2f + fold * PI * 2.5f;

                        ctx.save();
                        ctx.translate(gx, gy);
                        ctx.globalCompositeOperation = "lighter";

                        if (fade > 0)
                        {
                            // 은은한 성운 (가운데는 비워서 은하 중심이 보이게)
                            ctx.save();
                            ctx.scale(1, tilt);
                            float R = 150 * s;
                            var neb = ctx.createRadialGradient(0, 0, 0, 0, 0, Mathf.Max(1, R));
                            neb.addColorStop(0, Rgba(124, 58, 237, 0));
                            neb.addColorStop(0.3f, Rgba(147, 51, 234, 0.16f));
                            neb.addColorStop(0.7f, Rgba(37, 99, 235, 0.10f));
                            neb.addColorStop(1, Rgba(37, 99, 235, 0));
                            ctx.fillStyle = neb;
                            ctx.beginPath();
                            ctx.arc(0, 0, Mathf.Max(1, R), 0, PI * 2);
                            ctx.fill();

                            // 나선 팔 먼지 띠
                            for (int arm = 0; arm < arms; arm++)
                            {
                                ctx.strokeStyle = Rgba(167, 139, 250, 0.12f);
                                ctx.lineWidth = 12 * s;
                                ctx.beginPath();
                                for (int j = 0; j <= 20; j++)
                                {
                                    float t = j / 20f;
                                    float r = (30 + t * 112) * s;
                                    float a = spin + arm * PI * 2 / arms + t * 2.8f;
                                    if (j == 0) ctx.moveTo(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                                    else ctx.lineTo(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                                }
                                ctx.stroke();
                            }
                            ctx.restore();

                            // 나선 팔 별 (네모난 픽셀 별, 기울기는 위치에만 적용)
                            for (int i = 0; i < starT.Length; i++)
                            {
                                int arm = i / perArm;
                                float t = starT[i];
                                float r = (30 + t * 112) * s;
                                float a = spin + arm * PI * 2 / arms + t * 2.8f + starJit[i] * (0.4f + t);
                                float x = Mathf.Cos(a) * r, y = Mathf.Sin(a) * r * tilt;
                                Color c = t < 0.2f ? Rgba(255, 240, 255, 1) : t < 0.6f ? Rgba(216, 180, 254, 1) : Rgba(125, 211, 252, 1);
                                float tw = 0.65f + 0.35f * Mathf.Sin(p * 40 + i * 1.7f);
                                c.a = (0.9f - t * 0.5f) * tw;
                                ctx.fillStyle = c;
                                float sz = starSize[i] * (0.5f + s * 0.4f);
                                ctx.fillRect(x - sz / 2, y - sz / 2, sz, sz);
                            }

                            // 빨려 드는 별 줄기
                            for (int i = 0; i < fallN; i++)
                            {
                                float q = Mathf.Clamp01((p - fallD[i]) / 0.42f);
                                if (q <= 0 || q >= 1) continue;
                                float e = q * q;
                                float r0 = fallR[i] * (1 - e), r1 = fallR[i] * (1 - Mathf.Max(0, e - 0.07f));
                                float a0 = fallA[i] + e * 2.2f, a1 = fallA[i] + Mathf.Max(0, e - 0.07f) * 2.2f;
                                ctx.strokeStyle = Rgba(196, 181, 253, Mathf.Sin(q * PI) * 0.8f);
                                ctx.lineWidth = 2;
                                ctx.beginPath();
                                ctx.moveTo(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1 * tilt);
                                ctx.lineTo(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0 * tilt);
                                ctx.stroke();
                            }

                            // 은하 중심 둘레 강착 고리 (안은 비움)
                            ctx.save();
                            ctx.scale(1, tilt);
                            ctx.strokeStyle = Rgba(240, 171, 252, 0.55f + 0.25f * Mathf.Sin(p * 30));
                            ctx.lineWidth = 3;
                            ctx.beginPath();
                            ctx.arc(0, 0, Mathf.Max(4, 30 * s), 0, PI * 2);
                            ctx.stroke();
                            ctx.restore();
                        }
                        else
                        {
                            // 폭발: 별빛 고리 두 겹 + 하얀 섬광
                            float q = (p - burstAt) / (1 - burstAt);
                            float e = 1 - Mathf.Pow(1 - q, 3);
                            float al = 1 - q;
                            ctx.save();
                            ctx.scale(1, tilt);
                            ctx.strokeStyle = Rgba(240, 171, 252, al);
                            ctx.lineWidth = 14 * al + 2;
                            ctx.beginPath();
                            ctx.arc(0, 0, 30 + e * 190, 0, PI * 2);
                            ctx.stroke();
                            ctx.strokeStyle = Rgba(125, 211, 252, al * 0.8f);
                            ctx.lineWidth = 8 * al + 1;
                            ctx.beginPath();
                            ctx.arc(0, 0, 20 + e * 130, 0, PI * 2);
                            ctx.stroke();
                            ctx.restore();

                            float fr = 24 + e * 50;
                            var flash = ctx.createRadialGradient(0, 0, 0, 0, 0, fr);
                            flash.addColorStop(0, Rgba(255, 255, 255, al * 0.8f));
                            flash.addColorStop(0.4f, Rgba(232, 121, 249, al * 0.7f));
                            flash.addColorStop(1, Rgba(124, 58, 237, 0));
                            ctx.fillStyle = flash;
                            ctx.beginPath();
                            ctx.arc(0, 0, fr, 0, PI * 2);
                            ctx.fill();

                            // 위아래로 뻗는 빛줄기
                            ctx.fillStyle = Rgba(255, 255, 255, al * 0.7f);
                            float w = 4 * al + 1, h = 40 + e * 90;
                            ctx.fillRect(-w / 2, -h, w, h * 2);
                            ctx.fillRect(-h * 1.3f, -w / 2, h * 2.6f, w);
                        }
                        ctx.restore();
                    });
                    k.Hit("88,400!!", "#e879f9", false, 10);
                    setTimeout(() =>
                    {
                        Sound("explosion");
                        triggerFlash("#e9d5ff", 0.4f);
                        CritFx.Shake(14f / FxSystem.PxPerUnit * 0.8f);
                        spawnParticles(gx, gy, 90, new PO { colors = C("#c084fc", "#38bdf8", "#f0abfc", "#ffffff"), speedMin = 4, speedMax = 16, shape = "spark" });
                        spawnParticles(gx, gy, 40, new PO { colors = C("#ffffff", "#e9d5ff"), speedMin = 1, speedMax = 6, sizeMin = 2, sizeMax = 4, lifeMin = 0.6f, lifeMax = 1.2f, shape = "cross" });
                    }, dur * burstAt * 1000);
                    break;
                }

                case "m_mythic_2": // 초신성
                {
                    Sound("explosion");
                    triggerFlash("#ffffff", 0.8f);
                    addEffect(1.5f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty - 20);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        float r = 20 + Mathf.Pow(p, 0.7f) * 320;
                        var grad = ctx.createRadialGradient(0, 0, 5, 0, 0, r);
                        grad.addColorStop(0, Rgba(255, 255, 255, alpha));
                        grad.addColorStop(0.3f, Rgba(253, 224, 71, alpha * 0.9f));
                        grad.addColorStop(0.6f, Rgba(244, 63, 94, alpha * 0.75f));
                        grad.addColorStop(0.85f, Rgba(56, 189, 248, alpha * 0.5f));
                        grad.addColorStop(1, Rgba(168, 85, 247, 0));
                        ctx.fillStyle = grad;
                        ctx.beginPath();
                        ctx.arc(0, 0, r, 0, PI * 2);
                        ctx.fill();
                        ctx.strokeStyle = Rgba(255, 255, 255, alpha);
                        ctx.lineWidth = 10 * alpha;
                        ctx.beginPath();
                        ctx.arc(0, 0, r * 0.85f, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty - 20, 140, new PO { colors = C("#ffffff", "#fde047", "#f43f5e", "#38bdf8", "#a855f7"), speedMin = 4, speedMax = 20 });
                    k.Hit("99,999!!", "#ffffff", false, 26);
                    break;
                }

                // =========================================================================
                // [궁수 (ARCHER) - 16종]
                // =========================================================================
                case "a_basic_1": // 더블 샷
                {
                    float[] delays = { 0, 110 };
                    for (int idx0 = 0; idx0 < 2; idx0++)
                    {
                        int idx = idx0;
                        setTimeout(() =>
                        {
                            Sound("arrow");
                            addProjectile(new FxProjectile
                            {
                                x = cx, y = cy - 8 + idx * 10, tx = tx, ty = ty - 8 + idx * 10, speed = 22,
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.translate(pr.x, pr.y);
                                    ctx.rotate(Mathf.Atan2(pr.ty - pr.y, pr.tx - pr.x));
                                    ctx.strokeStyle = "#6ee7b7";
                                    ctx.lineWidth = 3.5f;
                                    ctx.beginPath();
                                    ctx.moveTo(-24, 0); ctx.lineTo(18, 0);
                                    ctx.stroke();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    spawnParticles(tx, ty, 12, new PO { colors = C("#34d399", "#ffffff"), speedMin = 2, speedMax = 7 });
                                    k.Hit("1,320", "#34d399", false, 4);
                                }
                            });
                        }, delays[idx]);
                    }
                    break;
                }

                case "a_basic_2": // 매의 눈
                {
                    Sound("holy");
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy - 72);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.moveTo(-26, 0);
                        ctx.quadraticCurveTo(0, -18, 26, 0);
                        ctx.quadraticCurveTo(0, 18, -26, 0);
                        ctx.stroke();
                        ctx.fillStyle = Rgba(253, 224, 71, alpha);
                        ctx.beginPath();
                        ctx.arc(0, 0, 6, 0, PI * 2);
                        ctx.fill();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 20, new PO { colors = C("#fbbf24", "#fde047"), speedMin = 1, speedMax = 4, gravity = -0.06f });
                    k.Hit("CRIT UP", "#fbbf24", true, 0);
                    break;
                }

                case "a_low_1": // 조준 사격
                {
                    Sound("magic");
                    addEffect(0.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        float alpha = 1 - p;
                        ctx.strokeStyle = Rgba(244, 63, 94, alpha);
                        ctx.lineWidth = 2.5f;
                        float r = 42 * (1 - p * 0.5f);
                        ctx.beginPath();
                        ctx.arc(0, 0, r, 0, PI * 2);
                        ctx.moveTo(-r - 10, 0); ctx.lineTo(r + 10, 0);
                        ctx.moveTo(0, -r - 10); ctx.lineTo(0, r + 10);
                        ctx.stroke();
                        ctx.restore();
                    });
                    setTimeout(() =>
                    {
                        Sound("arrow");
                        addEffect(0.3f, (ctx, p) =>
                        {
                            ctx.save();
                            ctx.globalCompositeOperation = "lighter";
                            ctx.strokeStyle = Rgba(253, 224, 71, 1 - p);
                            ctx.lineWidth = 6 * (1 - p);
                            ctx.beginPath();
                            ctx.moveTo(cx, cy);
                            ctx.lineTo(tx, ty);
                            ctx.stroke();
                            ctx.restore();
                        });
                        spawnParticles(tx, ty, 28, new PO { colors = C("#fde047", "#f43f5e", "#ffffff"), speedMin = 3, speedMax = 11, shape = "spark" });
                        k.Hit("3,680!", "#fde047", false, 8);
                    }, 220);
                    break;
                }

                case "a_low_2": // 관통 화살
                {
                    Sound("arrow");
                    float farX = tx + Mathf.Cos(angleToTarget) * 180;
                    float farY = ty + Mathf.Sin(angleToTarget) * 180;
                    bool passed = false;
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy, tx = farX, ty = farY, speed = 26,
                        onTick = pr =>
                        {
                            spawnParticles(pr.x, pr.y, 2, new PO { colors = C("#34d399", "#a7f3d0"), speedMin = 1, speedMax = 3 });
                            // 대상을 지나가는 순간 맞아요 (화살은 화면 끝까지 계속 날아가요)
                            if (!passed && (pr.x - cx) * (tx - cx) + (pr.y - cy) * (ty - cy) >= (tx - cx) * (tx - cx) + (ty - cy) * (ty - cy))
                            {
                                passed = true;
                                spawnParticles(tx, ty, 24, new PO { colors = C("#10b981", "#6ee7b7", "#ffffff"), speedMin = 3, speedMax = 10 });
                                k.Hit("3,120", "#34d399", false, 6);
                            }
                        },
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.translate(pr.x, pr.y);
                            ctx.rotate(angleToTarget);
                            ctx.globalCompositeOperation = "lighter";
                            ctx.strokeStyle = "#ffffff";
                            ctx.lineWidth = 4;
                            ctx.beginPath();
                            ctx.moveTo(-32, 0); ctx.lineTo(24, 0);
                            ctx.stroke();
                            ctx.strokeStyle = "#34d399";
                            ctx.lineWidth = 2.5f;
                            ctx.beginPath();
                            ctx.ellipse(0, 0, 8, 22, 0, 0, PI * 2);
                            ctx.stroke();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            if (passed) return;
                            passed = true;
                            spawnParticles(tx, ty, 24, new PO { colors = C("#10b981", "#6ee7b7", "#ffffff"), speedMin = 3, speedMax = 10 });
                            k.Hit("3,120", "#34d399", false, 6);
                        }
                    });
                    break;
                }

                case "a_low_3": // 질주
                {
                    Sound("slash");
                    addEffect(0.55f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy + 25);
                        ctx.globalCompositeOperation = "lighter";
                        ctx.strokeStyle = Rgba(52, 211, 153, 1 - p);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.ellipse(0, 0, 20 + p * 85, 8 + p * 30, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy + 20, 24, new PO { colors = C("#34d399", "#a7f3d0", "#ffffff"), speedMin = 2, speedMax = 7 });
                    k.Hit("SPEED UP", "#34d399", true, 0);
                    break;
                }

                case "a_mid_1": // 삼연발
                {
                    Sound("arrow");
                    float[] offsets = { -0.18f, 0f, 0.18f };
                    float dist = Mathf.Sqrt((tx - cx) * (tx - cx) + (ty - cy) * (ty - cy));
                    foreach (float offsetAngle in offsets)
                    {
                        float a = angleToTarget + offsetAngle;
                        float destX = cx + Mathf.Cos(a) * dist;
                        float destY = cy + Mathf.Sin(a) * dist;
                        addProjectile(new FxProjectile
                        {
                            x = cx, y = cy, tx = destX, ty = destY, speed = 21,
                            draw = (ctx, pr) =>
                            {
                                ctx.save();
                                ctx.translate(pr.x, pr.y);
                                ctx.rotate(a);
                                ctx.strokeStyle = "#bef264";
                                ctx.lineWidth = 4;
                                ctx.beginPath();
                                ctx.moveTo(-26, 0); ctx.lineTo(20, 0);
                                ctx.stroke();
                                ctx.restore();
                            },
                            onHit = () =>
                            {
                                spawnParticles(destX, destY, 15, new PO { colors = C("#a3e635", "#fef08a"), speedMin = 2, speedMax = 8 });
                                k.Hit("2,150", "#a3e635", false, 4);
                            }
                        });
                    }
                    break;
                }

                case "a_mid_2": // 독화살
                {
                    Sound("arrow");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy, tx = tx, ty = ty, speed = 19,
                        onTick = pr => spawnParticles(pr.x, pr.y, 2, new PO { colors = C("#a855f7", "#84cc16"), speedMin = 1, speedMax = 3 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.translate(pr.x, pr.y);
                            ctx.rotate(angleToTarget);
                            ctx.strokeStyle = "#c084fc";
                            ctx.lineWidth = 4.5f;
                            ctx.beginPath();
                            ctx.moveTo(-26, 0); ctx.lineTo(20, 0);
                            ctx.stroke();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("magic");
                            addEffect(1.1f, (ctx, p) =>
                            {
                                ctx.save();
                                ctx.translate(tx, ty + 15);
                                ctx.globalCompositeOperation = "lighter";
                                float alpha = Mathf.Sin(p * PI) * 0.65f;
                                ctx.fillStyle = Rgba(132, 204, 22, alpha);
                                ctx.beginPath();
                                ctx.ellipse(0, 0, 85, 36, 0, 0, PI * 2);
                                ctx.fill();
                                ctx.restore();
                            });
                            spawnParticles(tx, ty, 45, new PO { colors = C("#a855f7", "#84cc16", "#bef264"), speedMin = 1, speedMax = 7, gravity = -0.08f });
                            k.Hit("POISON 4,950", "#a3e635", false, 6);
                        }
                    });
                    break;
                }

                case "a_mid_3": // 가시 덫
                {
                    Sound("metal");
                    float[] spikeX = { -40, -20, 0, 20, 40 };
                    addEffect(1.0f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 25);
                        float alpha = p < 0.75f ? 1 : (1 - p) / 0.25f;
                        float pop = Mathf.Min(1, p * 5);
                        ctx.strokeStyle = Rgba(203, 213, 225, alpha);
                        ctx.fillStyle = Rgba(100, 116, 139, alpha);
                        ctx.lineWidth = 2;
                        for (int idx = 0; idx < spikeX.Length; idx++)
                        {
                            float sx = spikeX[idx];
                            float h = (38 + (idx % 2) * 14) * pop;
                            ctx.beginPath();
                            ctx.moveTo(sx - 8, 0);
                            ctx.lineTo(sx, -h);
                            ctx.lineTo(sx + 8, 0);
                            ctx.closePath();
                            ctx.fill();
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty + 20, 30, new PO { colors = C("#cbd5e1", "#f87171", "#ffffff"), speedMin = 2, speedMax = 8, shape = "shard" });
                    k.Hit("TRAP 5,320!", "#f87171", false, 8);
                    break;
                }

                case "a_high_1": // 화살비
                {
                    Sound("arrow");
                    for (int i0 = 0; i0 < 18; i0++)
                    {
                        int i = i0;
                        setTimeout(() =>
                        {
                            float ox = tx + rand(-110, 110);
                            float oy = ty + rand(-25, 25);
                            addProjectile(new FxProjectile
                            {
                                x = ox - 45, y = oy - 320, tx = ox, ty = oy, speed = 26,
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.translate(pr.x, pr.y);
                                    ctx.rotate(Mathf.Atan2(320, 45));
                                    ctx.strokeStyle = "#6ee7b7";
                                    ctx.lineWidth = 3;
                                    ctx.beginPath();
                                    ctx.moveTo(-22, 0); ctx.lineTo(14, 0);
                                    ctx.stroke();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    spawnParticles(ox, oy, 8, new PO { colors = C("#34d399", "#ffffff"), speedMin = 2, speedMax = 6 });
                                    if (i % 4 == 0) k.Hit("2,840", "#34d399", false, 4);
                                }
                            });
                        }, i * 45);
                    }
                    break;
                }

                case "a_high_2": // 회오리 화살
                {
                    Sound("arrow");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy, tx = tx, ty = ty, speed = 18,
                        onTick = pr => spawnParticles(pr.x, pr.y, 4, new PO { colors = C("#10b981", "#a7f3d0", "#ffffff"), speedMin = 2, speedMax = 6 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.translate(pr.x, pr.y);
                            ctx.rotate(angleToTarget);
                            ctx.globalCompositeOperation = "lighter";
                            ctx.strokeStyle = "#34d399";
                            ctx.lineWidth = 4;
                            ctx.beginPath();
                            ctx.ellipse(0, 0, 14, 34, 0, 0, PI * 2);
                            ctx.stroke();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("magic");
                            addEffect(0.95f, (ctx, p) =>
                            {
                                ctx.save();
                                ctx.translate(tx, ty + 20);
                                ctx.globalCompositeOperation = "lighter";
                                float alpha = 1 - p;
                                for (int i = 0; i < 8; i++)
                                {
                                    float y = -i * 22;
                                    float r = 24 + i * 11;
                                    ctx.strokeStyle = Rgba(52, 211, 153, alpha);
                                    ctx.lineWidth = 5;
                                    ctx.beginPath();
                                    ctx.ellipse(Mathf.Sin(p * 18 + i) * 10, y, r, r * 0.3f, 0, 0, PI * 2);
                                    ctx.stroke();
                                }
                                ctx.restore();
                            });
                            spawnParticles(tx, ty, 50, new PO { colors = C("#10b981", "#6ee7b7", "#ffffff"), speedMin = 3, speedMax = 11, gravity = -0.15f });
                            k.Hit("14,200!", "#34d399", false, 11);
                        }
                    });
                    break;
                }

                case "a_high_3": // 매의 눈 (각성)
                {
                    Sound("holy");
                    addEffect(1.15f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy - 40 - p * 90);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        float wingSpan = 90 + Mathf.Sin(p * PI * 3) * 25;
                        ctx.fillStyle = Rgba(251, 191, 36, 0.55f * alpha);
                        ctx.beginPath();
                        ctx.moveTo(0, -18);
                        ctx.quadraticCurveTo(-wingSpan * 0.6f, -55, -wingSpan, -10);
                        ctx.quadraticCurveTo(-wingSpan * 0.5f, 5, 0, 15);
                        ctx.quadraticCurveTo(wingSpan * 0.5f, 5, wingSpan, -10);
                        ctx.quadraticCurveTo(wingSpan * 0.6f, -55, 0, -18);
                        ctx.fill();
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha * 0.7f);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.arc(0, 0, p * 260, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy - 50, 42, new PO { colors = C("#fbbf24", "#fde047", "#ffffff"), speedMin = 2, speedMax = 8 });
                    k.Hit("EAGLE EYE MAX", "#fde047", true, 4);
                    break;
                }

                case "a_top_1": // 화염 화살
                {
                    Sound("arrow");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy, tx = tx, ty = ty, speed = 21,
                        onTick = pr => spawnParticles(pr.x, pr.y, 4, new PO { colors = C("#f97316", "#ef4444", "#fde047"), speedMin = 1, speedMax = 4 }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.translate(pr.x, pr.y);
                            ctx.rotate(angleToTarget);
                            ctx.globalCompositeOperation = "lighter";
                            ctx.fillStyle = "#fde047";
                            ctx.beginPath();
                            ctx.moveTo(28, 0); ctx.lineTo(-24, -10); ctx.lineTo(-14, 0); ctx.lineTo(-24, 10);
                            ctx.closePath();
                            ctx.fill();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("explosion");
                            triggerFlash("#f97316", 0.35f);
                            spawnParticles(tx, ty, 65, new PO { colors = C("#ef4444", "#f97316", "#fde047"), speedMin = 3, speedMax = 14 });
                            k.Hit("22,400!", "#fb923c", false, 14);
                        }
                    });
                    break;
                }

                case "a_top_2": // 번개 화살
                {
                    Sound("arrow");
                    addProjectile(new FxProjectile
                    {
                        x = cx, y = cy, tx = tx, ty = ty, speed = 25,
                        onTick = pr => spawnParticles(pr.x, pr.y, 3, new PO { colors = C("#38bdf8", "#fde047"), speedMin = 1, speedMax = 4, shape = "spark" }),
                        draw = (ctx, pr) =>
                        {
                            ctx.save();
                            ctx.translate(pr.x, pr.y);
                            ctx.rotate(angleToTarget);
                            ctx.globalCompositeOperation = "lighter";
                            ctx.strokeStyle = "#ffffff";
                            ctx.lineWidth = 5;
                            ctx.beginPath();
                            ctx.moveTo(-30, 0); ctx.lineTo(25, 0);
                            ctx.stroke();
                            ctx.restore();
                        },
                        onHit = () =>
                        {
                            Sound("lightning");
                            triggerFlash("#38bdf8", 0.4f);
                            addEffect(0.45f, (ctx, p) =>
                            {
                                ctx.save();
                                ctx.globalCompositeOperation = "lighter";
                                ctx.strokeStyle = Rgba(56, 189, 248, 1 - p);
                                ctx.lineWidth = 14 * (1 - p);
                                ctx.beginPath();
                                ctx.moveTo(tx + 20, ty - 340);
                                ctx.lineTo(tx - 15, ty - 170);
                                ctx.lineTo(tx + 12, ty - 80);
                                ctx.lineTo(tx, ty);
                                ctx.stroke();
                                ctx.restore();
                            });
                            spawnParticles(tx, ty, 60, new PO { colors = C("#38bdf8", "#fde047", "#ffffff"), speedMin = 3, speedMax = 14, shape = "spark" });
                            k.Hit("24,150!", "#38bdf8", false, 15);
                        }
                    });
                    break;
                }

                case "a_top_3": // 불꽃 연사
                {
                    for (int i0 = 0; i0 < 10; i0++)
                    {
                        setTimeout(() =>
                        {
                            Sound("arrow");
                            float oy = rand(-22, 22);
                            addProjectile(new FxProjectile
                            {
                                x = cx, y = cy + oy * 0.5f, tx = tx, ty = ty + oy, speed = 25,
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.translate(pr.x, pr.y);
                                    ctx.rotate(Mathf.Atan2(pr.ty - pr.y, pr.tx - pr.x));
                                    ctx.globalCompositeOperation = "lighter";
                                    ctx.strokeStyle = "#fde047";
                                    ctx.lineWidth = 4;
                                    ctx.beginPath();
                                    ctx.moveTo(-22, 0); ctx.lineTo(18, 0);
                                    ctx.stroke();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    spawnParticles(tx, ty + oy, 14, new PO { colors = C("#f97316", "#fde047", "#ffffff"), speedMin = 2, speedMax = 9, shape = "spark" });
                                    k.Hit("2,790", "#fb923c", false, 4);
                                }
                            });
                        }, i0 * 55);
                    }
                    break;
                }

                case "a_mythic_1": // 유성 화살
                {
                    Sound("arrow");
                    addEffect(0.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.globalCompositeOperation = "lighter";
                        ctx.strokeStyle = Rgba(253, 224, 71, 1 - p);
                        ctx.lineWidth = 6;
                        ctx.beginPath();
                        ctx.moveTo(cx, cy);
                        ctx.lineTo(cx + 60, cy - 380 * p);
                        ctx.stroke();
                        ctx.restore();
                    });
                    for (int i0 = 0; i0 < 9; i0++)
                    {
                        setTimeout(() =>
                        {
                            float ox = tx + rand(-110, 110);
                            float oy = ty + rand(-30, 30);
                            addProjectile(new FxProjectile
                            {
                                x = ox - 140, y = oy - 360, tx = ox, ty = oy, speed = 24,
                                onTick = pr => spawnParticles(pr.x, pr.y, 3, new PO { colors = C("#fbbf24", "#f43f5e", "#38bdf8"), speedMin = 1, speedMax = 4 }),
                                draw = (ctx, pr) =>
                                {
                                    ctx.save();
                                    ctx.globalCompositeOperation = "lighter";
                                    var g = ctx.createRadialGradient(pr.x, pr.y, 3, pr.x, pr.y, 26);
                                    g.addColorStop(0, "#ffffff");
                                    g.addColorStop(0.5f, "#fbbf24");
                                    g.addColorStop(1, Rgba(244, 63, 94, 0));
                                    ctx.fillStyle = g;
                                    ctx.beginPath();
                                    ctx.arc(pr.x, pr.y, 26, 0, PI * 2);
                                    ctx.fill();
                                    ctx.restore();
                                },
                                onHit = () =>
                                {
                                    Sound("explosion");
                                    spawnParticles(ox, oy, 26, new PO { colors = C("#fde047", "#f43f5e", "#38bdf8"), speedMin = 3, speedMax = 12 });
                                    k.Hit("9,850!", "#fde047", false, 8);
                                }
                            });
                        }, 300 + i0 * 85);
                    }
                    break;
                }

                case "a_mythic_2": // 별빛 화살
                {
                    Sound("holy");
                    addEffect(0.7f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(125, 211, 252, alpha);
                        ctx.lineWidth = 2.5f;
                        ctx.beginPath();
                        ctx.arc(0, 0, 75, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    setTimeout(() =>
                    {
                        Sound("explosion");
                        triggerFlash("#e0f2fe", 0.65f);
                        addEffect(0.75f, (ctx, p) =>
                        {
                            ctx.save();
                            ctx.globalCompositeOperation = "lighter";
                            float alpha = 1 - p;
                            var grad = ctx.createLinearGradient(cx, cy, tx + 160, ty);
                            grad.addColorStop(0, Rgba(56, 189, 248, alpha));
                            grad.addColorStop(0.5f, Rgba(255, 255, 255, alpha));
                            grad.addColorStop(1, Rgba(253, 224, 71, alpha));
                            ctx.strokeStyle = grad;
                            ctx.lineWidth = 46 * alpha;
                            ctx.beginPath();
                            ctx.moveTo(cx, cy);
                            ctx.lineTo(tx + Mathf.Cos(angleToTarget) * 180, ty + Mathf.Sin(angleToTarget) * 180);
                            ctx.stroke();
                            ctx.restore();
                        });
                        spawnParticles(tx, ty, 120, new PO { colors = C("#ffffff", "#38bdf8", "#fde047", "#e879f9"), speedMin = 4, speedMax = 18, shape = "spark" });
                        k.Hit("92,500!!", "#7dd3fc", false, 24);
                    }, 260);
                    break;
                }

                // =========================================================================
                // [성직자 (CLERIC) - 16종]
                // =========================================================================
                case "c_basic_1": // 성스러운 치유
                {
                    Sound("heal");
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy + 25);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        ctx.strokeStyle = Rgba(110, 231, 183, alpha);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.ellipse(0, -p * 65, 45, 16, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 28, new PO { colors = C("#6ee7b7", "#fde047", "#ffffff"), speedMin = 1, speedMax = 4, gravity = -0.1f, shape = "cross" });
                    k.Hit("+1,850 HP", "#6ee7b7", true, 0);
                    break;
                }

                case "c_basic_2": // 보호막
                {
                    Sound("holy");
                    addEffect(1.1f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = p < 0.8f ? 1 : (1 - p) / 0.2f;
                        var grad = ctx.createRadialGradient(0, 0, 10, 0, 0, 62);
                        grad.addColorStop(0, Rgba(253, 224, 71, 0.08f * alpha));
                        grad.addColorStop(1, Rgba(253, 224, 71, 0.55f * alpha));
                        ctx.fillStyle = grad;
                        ctx.strokeStyle = Rgba(254, 240, 138, alpha);
                        ctx.lineWidth = 3;
                        ctx.beginPath();
                        ctx.arc(0, 0, 62, 0, PI * 2);
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 20, new PO { colors = C("#fde047", "#ffffff"), speedMin = 1, speedMax = 3.5f });
                    k.Hit("BARRIER", "#fde047", true, 0);
                    break;
                }

                case "c_low_1": // 치유
                {
                    Sound("heal");
                    spawnParticles(cx, cy - 90, 24, new PO
                    {
                        colors = C("#6ee7b7", "#fef08a", "#ffffff"),
                        speedMin = 2, speedMax = 5,
                        angleMin = PI * 0.35f, angleMax = PI * 0.65f,
                        shape = "cross"
                    });
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy + 20);
                        ctx.globalCompositeOperation = "lighter";
                        ctx.strokeStyle = Rgba(52, 211, 153, 1 - p);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.ellipse(0, -p * 80, 52 * (1 - p * 0.3f), 18, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    k.Hit("+3,420 HP", "#34d399", true, 0);
                    break;
                }

                case "c_low_2": // 축복
                {
                    Sound("holy");
                    addEffect(1.15f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy - 68);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.fillStyle = Rgba(251, 191, 36, 0.45f * alpha);
                        ctx.lineWidth = 2.5f;
                        ctx.beginPath();
                        ctx.moveTo(-22, 8);
                        ctx.lineTo(-24, -10);
                        ctx.lineTo(-10, 0);
                        ctx.lineTo(0, -14);
                        ctx.lineTo(10, 0);
                        ctx.lineTo(24, -10);
                        ctx.lineTo(22, 8);
                        ctx.closePath();
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 28, new PO { colors = C("#fde047", "#fbbf24", "#ffffff"), speedMin = 1, speedMax = 4.5f, gravity = -0.07f });
                    k.Hit("BLESSING!", "#fde047", true, 0);
                    break;
                }

                case "c_low_3": // 기도
                {
                    Sound("heal");
                    addEffect(1.1f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        var grad = ctx.createLinearGradient(0, -240, 0, 40);
                        grad.addColorStop(0, Rgba(255, 255, 255, 0));
                        grad.addColorStop(0.5f, Rgba(254, 240, 138, 0.35f * alpha));
                        grad.addColorStop(1, Rgba(255, 255, 255, 0.65f * alpha));
                        ctx.fillStyle = grad;
                        ctx.fillRect(-35, -240, 70, 280);
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 26, new PO { colors = C("#fef08a", "#ffffff"), speedMin = 1, speedMax = 3.5f, gravity = -0.08f });
                    k.Hit("MP REGEN", "#fef08a", true, 0);
                    break;
                }

                case "c_mid_1": // 집단 치유
                {
                    Sound("heal");
                    addEffect(1.1f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy + 25);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        ctx.strokeStyle = Rgba(110, 231, 183, alpha);
                        ctx.lineWidth = 6 * alpha;
                        ctx.beginPath();
                        ctx.ellipse(0, 0, 30 + p * 230, 12 + p * 85, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 55, new PO { colors = C("#6ee7b7", "#fde047", "#ffffff"), speedMin = 2, speedMax = 9, gravity = -0.1f, shape = "cross" });
                    k.Hit("+6,840 ALL", "#6ee7b7", true, 0);
                    break;
                }

                case "c_mid_2": // 신성한 방패
                {
                    Sound("holy");
                    addEffect(1.2f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.rotate(p * PI * 2);
                        ctx.strokeStyle = Rgba(251, 191, 36, alpha);
                        ctx.lineWidth = 3.5f;
                        for (int kk = 0; kk < 2; kk++)
                        {
                            ctx.save();
                            ctx.rotate((kk * PI) / 3);
                            ctx.beginPath();
                            for (int i = 0; i < 3; i++)
                            {
                                float a = (i * PI * 2) / 3;
                                float px = Mathf.Cos(a) * 68, py = Mathf.Sin(a) * 68;
                                if (i == 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
                            }
                            ctx.closePath();
                            ctx.stroke();
                            ctx.restore();
                        }
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 35, new PO { colors = C("#fbbf24", "#fef08a", "#ffffff"), speedMin = 1.5f, speedMax = 5 });
                    k.Hit("DIVINE SHIELD", "#fbbf24", true, 0);
                    break;
                }

                case "c_mid_3": // 성스러운 빛
                {
                    Sound("holy");
                    triggerFlash("#fef08a", 0.25f);
                    addEffect(0.85f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        var grad = ctx.createLinearGradient(0, -320, 0, 30);
                        grad.addColorStop(0, Rgba(253, 224, 71, 0));
                        grad.addColorStop(0.5f, Rgba(253, 224, 71, 0.65f * alpha));
                        grad.addColorStop(1, Rgba(255, 255, 255, 0.9f * alpha));
                        ctx.fillStyle = grad;
                        ctx.fillRect(-36 * (1 - p * 0.3f), -320, 72 * (1 - p * 0.3f), 350);
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 45, new PO { colors = C("#fde047", "#ffffff", "#fbbf24"), speedMin = 2, speedMax = 10 });
                    k.Hit("6,920!", "#fde047", false, 8);
                    break;
                }

                case "c_high_1": // 부활
                {
                    Sound("heal");
                    Sound("holy");
                    addEffect(1.4f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        var grad = ctx.createLinearGradient(0, -280, 0, 35);
                        grad.addColorStop(0, Rgba(253, 224, 71, 0));
                        grad.addColorStop(1, Rgba(253, 224, 71, 0.6f * alpha));
                        ctx.fillStyle = grad;
                        ctx.fillRect(-48, -280, 96, 315);
                        ctx.strokeStyle = Rgba(254, 240, 138, alpha);
                        ctx.lineWidth = 3.5f;
                        ctx.beginPath();
                        ctx.ellipse(0, 28, 82, 26, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 55, new PO { colors = C("#ffffff", "#fef08a", "#fde047"), speedMin = 1.5f, speedMax = 6, gravity = -0.1f, shape = "feather" });
                    k.Hit("RESURRECTION!", "#fef08a", true, 0);
                    break;
                }

                case "c_high_2": // 빛의 기둥
                {
                    Sound("explosion");
                    triggerFlash("#fef08a", 0.45f);
                    addEffect(0.95f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = 1 - p;
                        float w = 84 * (1 - p * 0.4f);
                        var grad = ctx.createLinearGradient(0, -380, 0, 35);
                        grad.addColorStop(0, Rgba(255, 255, 255, 0));
                        grad.addColorStop(0.3f, Rgba(253, 224, 71, 0.8f * alpha));
                        grad.addColorStop(1, Rgba(255, 255, 255, alpha));
                        ctx.fillStyle = grad;
                        ctx.fillRect(-w / 2, -380, w, 415);
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.lineWidth = 6 * alpha;
                        ctx.beginPath();
                        ctx.ellipse(0, 25, 25 + p * 170, 10 + p * 65, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 70, new PO { colors = C("#ffffff", "#fde047", "#fbbf24"), speedMin = 3, speedMax = 14 });
                    k.Hit("17,650!", "#fde047", false, 15);
                    break;
                }

                case "c_high_3": // 수호의 가호
                {
                    Sound("holy");
                    addEffect(1.25f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.fillStyle = Rgba(251, 191, 36, 0.18f * alpha);
                        ctx.lineWidth = 3.5f;
                        ctx.beginPath();
                        ctx.arc(0, 0, 78, 0, PI * 2);
                        ctx.fill();
                        ctx.stroke();
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 45, new PO { colors = C("#fde047", "#6ee7b7", "#ffffff"), speedMin = 1.5f, speedMax = 6, shape = "cross" });
                    k.Hit("AEGIS BLESS", "#fde047", true, 0);
                    break;
                }

                case "c_top_1": // 천상의 문
                {
                    Sound("holy");
                    triggerFlash("#fef08a", 0.45f);
                    addEffect(1.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty - 230);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        float openW = Mathf.Sin(Mathf.Min(1, p * 2) * (PI / 2)) * 55;
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.lineWidth = 5;
                        ctx.strokeRect(-70, -60, 140, 95);
                        var beam = ctx.createLinearGradient(0, 0, 0, 270);
                        beam.addColorStop(0, Rgba(255, 255, 255, 0.9f * alpha));
                        beam.addColorStop(1, Rgba(253, 224, 71, 0));
                        ctx.fillStyle = beam;
                        ctx.beginPath();
                        ctx.moveTo(-openW, 20);
                        ctx.lineTo(openW, 20);
                        ctx.lineTo(openW * 2.4f, 270);
                        ctx.lineTo(-openW * 2.4f, 270);
                        ctx.closePath();
                        ctx.fill();
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 80, new PO { colors = C("#ffffff", "#fde047", "#fbbf24"), speedMin = 2, speedMax = 12, shape = "feather" });
                    k.Hit("26,800!", "#fde047", false, 15);
                    break;
                }

                case "c_top_2": // 정화의 바람
                {
                    Sound("heal");
                    addEffect(1.35f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty + 25);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        for (int i = 0; i < 12; i++)
                        {
                            float y = -i * 20;
                            float r = 30 + i * 12;
                            ctx.strokeStyle = i % 2 == 0 ? Rgba(110, 231, 183, alpha) : Rgba(255, 255, 255, alpha);
                            ctx.lineWidth = 7;
                            ctx.beginPath();
                            ctx.ellipse(Mathf.Sin(p * 14 + i) * 12, y, r, r * 0.28f, 0, 0, PI * 2);
                            ctx.stroke();
                        }
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 70, new PO { colors = C("#6ee7b7", "#ffffff", "#fef08a"), speedMin = 2, speedMax = 10, gravity = -0.18f, shape = "feather" });
                    k.Hit("PURIFY 22,500!", "#6ee7b7", false, 11);
                    break;
                }

                case "c_top_3": // 천사의 날개
                {
                    Sound("holy");
                    triggerFlash("#ffffff", 0.35f);
                    addEffect(1.45f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(cx, cy - 15);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        float spread = Mathf.Sin(Mathf.Min(1, p * 2.2f) * (PI / 2));
                        for (int d = 0; d < 2; d++)
                        {
                            float dir = d == 0 ? -1 : 1;
                            ctx.save();
                            ctx.scale(dir * Mathf.Max(0.01f, spread), 1);
                            var grad = ctx.createLinearGradient(0, 0, 145, -80);
                            grad.addColorStop(0, Rgba(253, 224, 71, 0.85f * alpha));
                            grad.addColorStop(1, Rgba(255, 255, 255, 0.9f * alpha));
                            ctx.fillStyle = grad;
                            ctx.beginPath();
                            ctx.moveTo(10, 0);
                            ctx.quadraticCurveTo(85, -110, 155, -55);
                            ctx.quadraticCurveTo(125, -15, 140, 10);
                            ctx.quadraticCurveTo(95, 10, 110, 35);
                            ctx.quadraticCurveTo(55, 25, 10, 15);
                            ctx.closePath();
                            ctx.fill();
                            ctx.restore();
                        }
                        ctx.restore();
                    });
                    spawnParticles(cx, cy, 75, new PO { colors = C("#ffffff", "#fef08a", "#fde047"), speedMin = 1.5f, speedMax = 7, gravity = -0.06f, shape = "feather" });
                    k.Hit("SERAPHIM FORM", "#fef08a", true, 5);
                    break;
                }

                case "c_mythic_1": // 천상의 눈
                {
                    Sound("holy");
                    Sound("explosion");
                    triggerFlash("#fef08a", 0.65f);
                    addEffect(1.55f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(tx, ty - 235);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.moveTo(-95, 0);
                        ctx.quadraticCurveTo(0, -52, 95, 0);
                        ctx.quadraticCurveTo(0, 52, -95, 0);
                        ctx.stroke();
                        ctx.fillStyle = Rgba(255, 255, 255, alpha);
                        ctx.beginPath();
                        ctx.arc(0, 0, 20, 0, PI * 2);
                        ctx.fill();
                        var beamGrad = ctx.createLinearGradient(0, 0, 0, 265);
                        beamGrad.addColorStop(0, Rgba(255, 255, 255, 0.95f * alpha));
                        beamGrad.addColorStop(0.6f, Rgba(253, 224, 71, 0.8f * alpha));
                        beamGrad.addColorStop(1, Rgba(253, 224, 71, 0));
                        ctx.fillStyle = beamGrad;
                        ctx.fillRect(-38, 0, 76, 265);
                        ctx.restore();
                    });
                    spawnParticles(tx, ty, 115, new PO { colors = C("#ffffff", "#fde047", "#fbbf24", "#38bdf8"), speedMin = 3, speedMax = 17 });
                    k.Hit("85,000!!", "#fde047", false, 22);
                    break;
                }

                case "c_mythic_2": // 성역
                {
                    Sound("heal");
                    Sound("holy");
                    triggerFlash("#ffffff", 0.55f);
                    float fcx = k.fieldCx, fcy = k.fieldCy;
                    addEffect(1.75f, (ctx, p) =>
                    {
                        ctx.save();
                        ctx.translate(fcx, fcy);
                        ctx.globalCompositeOperation = "lighter";
                        float alpha = Mathf.Sin(p * PI);
                        ctx.strokeStyle = Rgba(253, 224, 71, alpha);
                        ctx.lineWidth = 4;
                        ctx.beginPath();
                        ctx.ellipse(0, 0, width * 0.42f, height * 0.24f, 0, 0, PI * 2);
                        ctx.stroke();
                        ctx.beginPath();
                        ctx.ellipse(0, 0, width * 0.32f, height * 0.18f, 0, 0, PI * 2);
                        ctx.stroke();
                        for (int i = 0; i < 6; i++)
                        {
                            float a = p * 1.5f + (i * PI * 2) / 6;
                            float px = Mathf.Cos(a) * width * 0.36f;
                            float py = Mathf.Sin(a) * height * 0.2f;
                            var g = ctx.createLinearGradient(px, py - 240, px, py);
                            g.addColorStop(0, Rgba(253, 224, 71, 0));
                            g.addColorStop(1, Rgba(254, 240, 138, 0.55f * alpha));
                            ctx.fillStyle = g;
                            ctx.fillRect(px - 14, py - 240, 28, 240);
                        }
                        ctx.restore();
                    });
                    spawnParticles(fcx, fcy - height * 0.03f, 130, new PO { colors = C("#ffffff", "#fef08a", "#6ee7b7", "#fde047"), speedMin = 2, speedMax = 12, gravity = -0.1f, shape = "feather" });
                    k.Hit("SANCTUARY!", "#fef08a", true, 14);
                    break;
                }

                default:
                    return false;
            }
            return true;
        }
    }
}
