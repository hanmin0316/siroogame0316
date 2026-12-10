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
        Heal    // 초록 회복 빛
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

        /// <param name="critical">치명타: 투사체가 더 크고 노랗게 빛나며, 맞으면 크게 터져요.</param>
        public static void Spawn(Vector3 from, Unit target, Color color, float speed, Action onHit,
            ProjectileStyle style = ProjectileStyle.Orb, bool critical = false)
        {
            if (critical) color = Color.Lerp(color, new Color(1f, 0.85f, 0.3f), 0.6f);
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
                default:
                    sr.sprite = SpriteFactory.Circle;
                    sr.color = color;
                    go.transform.localScale = Vector3.one * 0.25f;
                    break;
            }
            p.crit = critical;
            if (critical) go.transform.localScale *= 1.6f;
            p.FaceTarget();
        }

        void FaceTarget()
        {
            if (style != ProjectileStyle.Arrow || target == null) return;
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
            if (glow != null) glow.localScale = Vector3.one * (2.2f + Mathf.Sin(age * 30f) * 0.35f);
            Vector3 dest = target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, dest, speed * Time.deltaTime);
            FaceTarget();
            if ((transform.position - dest).sqrMagnitude < 0.04f)
            {
                if (crit) AttackEffects.CritBurst(dest, color);
                else if (style != ProjectileStyle.Heal) AttackEffects.HitBurst(dest, Color.Lerp(color, Color.white, 0.5f));
                onHit?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
