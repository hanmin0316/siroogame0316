using System;
using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    public enum ProjectileStyle
    {
        Orb,    // 작은 구슬
        Arrow,  // 화살 (날아가는 방향으로 회전)
        Magic,  // 빛나는 마법탄
        Heal,   // 초록 회복 빛
        Arcane, // 마법사 평타: 보라 구슬 + 주황 불꽃 겉불, 불씨 꼬리 → 보라 마나 폭발 + 불꽃 튐
        Holy    // 성직자 평타: 길쭉한 흰 빛살 + 금빛 후광, 반짝이 꼬리 → 금빛 십자 반짝임 (치명타는 금빛 별 터짐)
    }

    /// <summary>원거리 공격용 투사체. 대상에 닿으면 onHit 실행.</summary>
    public class Projectile : MonoBehaviour
    {
        Unit target;
        float speed;
        Action onHit;
        ProjectileStyle style;
        Transform glow;
        Color color;
        float age;

        bool crit;
        float trailTimer, startX;
        int trailCount;

        static readonly Color ArcaneCore = new Color(0.86f, 0.62f, 1f);
        static readonly Color ArcanePurple = new Color(0.62f, 0.3f, 1f);
        static readonly Color ArcaneFire = new Color(1f, 0.55f, 0.18f);
        static readonly Color HolyGold = new Color(1f, 0.84f, 0.35f);
        static readonly Color HolyWhite = new Color(1f, 0.98f, 0.88f);

        /// <param name="critical">치명타: 투사체가 더 크고 노랗게 빛나며, 맞으면 크게 터져요.</param>
        public static void Spawn(Vector3 from, Unit target, Color color, float speed, Action onHit,
            ProjectileStyle style = ProjectileStyle.Orb, bool critical = false)
        {
            // 마법사·성직자 평타는 자기 색이 정해져 있어요 (치명타는 크기·터짐으로 구분)
            if (critical && style != ProjectileStyle.Arcane && style != ProjectileStyle.Holy)
                color = Color.Lerp(color, new Color(1f, 0.85f, 0.3f), 0.6f);
            var go = new GameObject("Projectile");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1500;
            var p = go.AddComponent<Projectile>();
            p.target = target;
            p.speed = speed;
            p.onHit = onHit;
            p.style = style;
            p.color = color;

            switch (style)
            {
                case ProjectileStyle.Arrow:
                    // 화살대 (갈색) + 화살촉 (흰색)
                    sr.sprite = SpriteFactory.Square;
                    sr.color = Theme.Hex(0x8B5A3C);
                    go.transform.localScale = new Vector3(0.6f, 0.07f, 1f);
                    var tip = new GameObject("Tip").AddComponent<SpriteRenderer>();
                    tip.sprite = SpriteFactory.Square;
                    tip.color = Theme.Cream;
                    tip.sortingOrder = 1501;
                    tip.transform.SetParent(go.transform, false);
                    tip.transform.localPosition = new Vector3(0.5f, 0f, 0f);
                    tip.transform.localScale = new Vector3(0.22f, 2.2f, 1f);
                    tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
                case ProjectileStyle.Magic:
                case ProjectileStyle.Heal:
                    sr.sprite = SpriteFactory.Circle;
                    sr.color = Color.Lerp(color, Color.white, 0.6f);
                    go.transform.localScale = Vector3.one * 0.26f;
                    var g = new GameObject("Glow").AddComponent<SpriteRenderer>();
                    g.sprite = SpriteFactory.Circle;
                    var gc = color;
                    gc.a = 0.4f;
                    g.color = gc;
                    g.sortingOrder = 1499;
                    g.transform.SetParent(go.transform, false);
                    g.transform.localScale = Vector3.one * 2.2f;
                    p.glow = g.transform;
                    break;
                case ProjectileStyle.Arcane:
                    // 보라 알맹이 + 주황 불꽃 겉불 + 옅은 보라 기운
                    p.color = ArcanePurple;
                    sr.sprite = SpriteFactory.Circle;
                    sr.color = ArcaneCore;
                    go.transform.localScale = Vector3.one * 0.24f;
                    var flame = Child(go, "Flame", new Color(ArcaneFire.r, ArcaneFire.g, ArcaneFire.b, 0.55f), 1499, Vector3.one * 1.8f);
                    Child(go, "Aura", new Color(ArcanePurple.r, ArcanePurple.g, ArcanePurple.b, 0.3f), 1498, Vector3.one * 2.8f);
                    p.glow = flame;
                    break;
                case ProjectileStyle.Holy:
                    // 날아가는 방향으로 길쭉한 흰 빛살 + 금빛 후광
                    p.color = HolyGold;
                    sr.sprite = SpriteFactory.Circle;
                    sr.color = HolyWhite;
                    go.transform.localScale = new Vector3(0.5f, 0.13f, 1f);
                    p.glow = Child(go, "Glow", new Color(HolyGold.r, HolyGold.g, HolyGold.b, 0.5f), 1499, new Vector3(1.35f, 2.6f, 1f));
                    break;
                default:
                    sr.sprite = SpriteFactory.Circle;
                    sr.color = color;
                    go.transform.localScale = Vector3.one * 0.25f;
                    break;
            }
            p.crit = critical;
            p.startX = from.x;
            if (critical) go.transform.localScale *= 1.6f;
            p.FaceTarget();
        }

        static Transform Child(GameObject parent, string name, Color color, int order, Vector3 scale)
        {
            var c = new GameObject(name).AddComponent<SpriteRenderer>();
            c.sprite = SpriteFactory.Circle;
            c.color = color;
            c.sortingOrder = order;
            c.transform.SetParent(parent.transform, false);
            c.transform.localScale = scale;
            return c.transform;
        }

        void FaceTarget()
        {
            if ((style != ProjectileStyle.Arrow && style != ProjectileStyle.Holy) || target == null) return;
            Vector3 d = target.transform.position - transform.position;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            if (target == null || !target.IsAlive)
            {
                Destroy(gameObject);
                return;
            }
            age += Time.deltaTime;
            if (glow != null)
            {
                float pulse = Mathf.Sin(age * 30f);
                if (style == ProjectileStyle.Arcane) glow.localScale = Vector3.one * (1.8f + pulse * 0.3f);
                else if (style == ProjectileStyle.Holy) glow.localScale = new Vector3(1.35f, 2.6f + pulse * 0.4f, 1f);
                else glow.localScale = Vector3.one * (2.2f + pulse * 0.35f);
            }
            Trail();
            Vector3 dest = target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, dest, speed * Time.deltaTime);
            FaceTarget();
            if ((transform.position - dest).sqrMagnitude < 0.04f)
            {
                if (style == ProjectileStyle.Arcane) AttackEffects.ArcaneImpact(dest, dest.x - startX, crit);
                else if (style == ProjectileStyle.Holy) AttackEffects.HolyImpact(dest, dest.x - startX, crit);
                else if (crit) AttackEffects.CritBurst(dest, color);
                else if (style != ProjectileStyle.Heal) AttackEffects.HitBurst(dest, Color.Lerp(color, Color.white, 0.5f));
                onHit?.Invoke();
                Destroy(gameObject);
            }
        }

        /// <summary>마법사·성직자 탄이 지나간 자리에 꼬리를 남겨요 (불씨 / 반짝이).</summary>
        void Trail()
        {
            if (style != ProjectileStyle.Arcane && style != ProjectileStyle.Holy) return;
            trailTimer -= Time.deltaTime;
            if (trailTimer > 0f) return;
            trailTimer = style == ProjectileStyle.Arcane ? 0.025f : 0.035f;
            trailCount++;
            float big = crit ? 1.4f : 1f;
            if (style == ProjectileStyle.Arcane)
                AttackEffects.Ember(transform.position, trailCount % 3 == 0 ? ArcanePurple : ArcaneFire, big);
            else
                AttackEffects.HolySpark(transform.position, trailCount % 2 == 0 ? HolyGold : HolyWhite, big);
        }
    }
}
