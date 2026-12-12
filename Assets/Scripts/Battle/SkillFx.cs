using System;
using System.Collections;
using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 스킬 이펙트 조각 하나: 그림, 움직임, 커지기, 회전, 사라지기. 시간이 지나면 스스로 없어져요.
    /// 모든 스킬 이펙트는 이 조각을 여러 개 겹쳐서 만들어요 (그림 파일 없이 코드로).
    /// </summary>
    public class FxPiece : MonoBehaviour
    {
        public SpriteRenderer sr;
        public Vector3 velocity;
        public Vector3 gravity;
        public float spin;
        public Vector2 startScale = Vector2.one, endScale = Vector2.one;
        public float duration = 0.4f;
        public float fadeFrom = 0f;     // 0~1: 이 시점부터 흐려져요
        public Transform follow;        // 따라다닐 대상 (오라)
        public Vector3 followOffset;
        float life;
        Color baseColor;

        public static FxPiece Spawn(Sprite sprite, Vector3 position, Color color, float duration, Vector2 startScale, Vector2 endScale, int order = 1700)
        {
            var go = new GameObject("Fx");
            go.transform.position = position;
            var p = go.AddComponent<FxPiece>();
            p.sr = go.AddComponent<SpriteRenderer>();
            p.sr.sprite = sprite;
            p.sr.color = color;
            p.sr.sortingOrder = order;
            p.baseColor = color;
            p.duration = Mathf.Max(0.01f, duration);
            p.startScale = startScale;
            p.endScale = endScale;
            go.transform.localScale = new Vector3(startScale.x, startScale.y, 1f);
            return p;
        }

        public static FxPiece Spawn(Sprite sprite, Vector3 position, Color color, float duration, float startScale, float endScale, int order = 1700)
            => Spawn(sprite, position, color, duration, Vector2.one * startScale, Vector2.one * endScale, order);

        void Update()
        {
            life += Time.deltaTime;
            float k = Mathf.Clamp01(life / duration);
            velocity += gravity * Time.deltaTime;
            if (follow != null) transform.position = follow.position + followOffset;
            else transform.position += velocity * Time.deltaTime;
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            float e = 1f - (1f - k) * (1f - k); // 처음에 빨리, 끝에 천천히
            var sc = Vector2.Lerp(startScale, endScale, e);
            transform.localScale = new Vector3(sc.x, sc.y, 1f);
            var c = baseColor;
            c.a = baseColor.a * (k <= fadeFrom ? 1f : 1f - (k - fadeFrom) / Mathf.Max(0.0001f, 1f - fadeFrom));
            sr.color = c;
            if (life >= duration) Destroy(gameObject);
        }
    }

    /// <summary>보호막(파란 고리)·함성(붉은 불꽃) 오라: 버프가 이어지는 동안 영웅을 따라다녀요.</summary>
    public class SkillAura : MonoBehaviour
    {
        Unit owner;
        SpriteRenderer ring, glow;
        Color color;
        bool shield;
        float t;
        float ending = -1f;

        public static SkillAura Attach(Unit unit, Color color, bool shield)
        {
            var go = new GameObject(shield ? "ShieldAura" : "RallyAura");
            var a = go.AddComponent<SkillAura>();
            a.owner = unit;
            a.shield = shield;
            a.glow = MakeChild(go.transform, SpriteFactory.Glow, 1650);
            a.ring = MakeChild(go.transform, shield ? SpriteFactory.Ring : SpriteFactory.Glow, 1651);
            a.Refresh(color);
            return a;
        }

        static SpriteRenderer MakeChild(Transform parent, Sprite sprite, int order)
        {
            var sr = new GameObject("Part").AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.transform.SetParent(parent, false);
            return sr;
        }

        public void Refresh(Color c)
        {
            color = c;
            ending = -1f;
        }

        public void End()
        {
            if (this != null && ending < 0f) ending = 0f;
        }

        void Update()
        {
            if (owner == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float alpha = 1f;
            if (ending >= 0f)
            {
                ending += Time.deltaTime;
                alpha = 1f - ending / 0.3f;
                if (alpha <= 0f) { Destroy(gameObject); return; }
            }
            float size = 1.5f * Mathf.Max(0.6f, owner.transform.localScale.y);
            transform.position = owner.Center;
            float pulse = 1f + Mathf.Sin(t * 6f) * 0.06f;
            if (shield)
            {
                ring.transform.localScale = Vector3.one * size * pulse;
                ring.color = new Color(color.r, color.g, color.b, 0.85f * alpha);
                glow.transform.localScale = Vector3.one * size * 1.05f;
                glow.color = new Color(color.r, color.g, color.b, 0.28f * alpha);
            }
            else
            {
                // 함성: 발밑에서 위로 일렁이는 붉은 빛 + 가끔 불티
                glow.transform.localScale = new Vector3(size * 0.9f, size * 1.25f * pulse, 1f);
                glow.color = new Color(color.r, color.g, color.b, 0.35f * alpha);
                ring.transform.localScale = new Vector3(size * 0.5f, size * 0.7f, 1f);
                ring.color = new Color(1f, 1f, 1f, 0.2f * alpha);
                if (ending < 0f && UnityEngine.Random.value < Time.deltaTime * 8f)
                {
                    var spark = FxPiece.Spawn(SpriteFactory.Circle, owner.Center + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), -0.3f, 0f),
                        color, 0.6f, 0.14f, 0.04f, 1652);
                    spark.velocity = new Vector3(0f, UnityEngine.Random.Range(1.2f, 2f), 0f);
                }
            }
        }
    }

    /// <summary>
    /// 스킬 이펙트 모음. 스킬 종류(SkillKind)마다 모양이 달라요.
    /// 피해·회복은 이펙트가 맞는 순간에 onHit 으로 넣어요.
    /// </summary>
    public class SkillFx : MonoBehaviour
    {
        static SkillFx runner;

        static SkillFx Runner
        {
            get
            {
                if (runner == null) runner = new GameObject("SkillFx").AddComponent<SkillFx>();
                return runner;
            }
        }

        public static void Run(IEnumerator routine) => Runner.StartCoroutine(routine);

        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Bright(Color c, float k = 0.55f) => Color.Lerp(c, Color.white, k);

        // ---------- 공통 ----------

        /// <summary>스킬 이름이 영웅 머리 위에 크게 떠올라요 (등급 색).</summary>
        public static void Banner(Unit caster, string name, Color color, bool big)
        {
            int size = big ? 64 : 52;
            var tm = DamagePopup.CreateText(name + "!", size, color);
            tm.transform.position = caster.transform.position + Vector3.up * (1.3f * caster.transform.localScale.y + 0.3f);
            tm.GetComponent<MeshRenderer>().sortingOrder = 2003;
            var shadow = DamagePopup.CreateText(tm.text, size, new Color(0.17f, 0.11f, 0.18f, 1f));
            shadow.transform.SetParent(tm.transform, false);
            shadow.transform.localPosition = new Vector3(0.06f, -0.06f, 0f);
            shadow.GetComponent<MeshRenderer>().sortingOrder = 2002;
            Run(BannerRoutine(tm, shadow, big));
        }

        static IEnumerator BannerRoutine(TextMesh tm, TextMesh shadow, bool big)
        {
            float t = 0f, dur = big ? 1.4f : 1.1f;
            Vector3 start = tm.transform.position;
            while (t < dur && tm != null)
            {
                t += Time.deltaTime;
                float pop = t < 0.12f ? Mathf.Lerp(0.3f, 1.35f, t / 0.12f) : Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((t - 0.12f) / 0.15f));
                tm.transform.localScale = Vector3.one * pop;
                tm.transform.position = start + Vector3.up * t * 0.4f;
                float a = Mathf.Clamp01((dur - t) / 0.35f);
                tm.color = A(tm.color, a);
                shadow.color = A(shadow.color, a);
                yield return null;
            }
            if (tm != null) Destroy(tm.gameObject);
        }

        /// <summary>시전: 발밑 마법진 고리 + 몸에서 빛이 퍼져요.</summary>
        public static void CastFlash(Unit caster, Color color)
        {
            Vector3 feet = caster.transform.position + Vector3.down * 0.45f * caster.transform.localScale.y;
            var circle = FxPiece.Spawn(SpriteFactory.Ring, feet, A(color, 0.9f), 0.5f, new Vector2(0.4f, 0.16f), new Vector2(2.2f, 0.8f), 90);
            circle.fadeFrom = 0.4f;
            FxPiece.Spawn(SpriteFactory.Glow, caster.Center, A(Bright(color, 0.3f), 0.8f), 0.35f, 0.6f, 2.2f);
        }

        /// <summary>충격파 고리 + 가운데 빛 + 사방 불꽃.</summary>
        public static void Burst(Vector3 at, Color color, float radius, int sparks = 10)
        {
            FxPiece.Spawn(SpriteFactory.Glow, at, A(Bright(color, 0.35f), 0.95f), 0.35f, radius * 0.6f, radius * 2.2f);
            var ring = FxPiece.Spawn(SpriteFactory.Ring, at, A(color, 0.95f), 0.45f, radius * 0.3f, radius * 2.1f, 1710);
            ring.fadeFrom = 0.3f;
            FxPiece.Spawn(SpriteFactory.Circle, at, A(Color.white, 0.9f), 0.15f, radius * 0.5f, radius * 0.9f, 1711);
            for (int i = 0; i < sparks; i++)
            {
                float ang = i * Mathf.PI * 2f / sparks + UnityEngine.Random.Range(-0.25f, 0.25f);
                var s = FxPiece.Spawn(SpriteFactory.Circle, at, Bright(color, 0.2f), 0.45f, 0.24f, 0.04f, 1712);
                s.velocity = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(2.5f, 4.5f) * Mathf.Max(0.8f, radius * 0.6f);
            }
        }

        // ---------- 종류별 이펙트 ----------

        /// <summary>베기 여러 번: 대상에 X자·초승달 베기가 번갈아 생기고 마지막에 터져요.</summary>
        public static IEnumerator Strike(Unit caster, Unit target, Color color, int hits, Action<int> onHit)
        {
            for (int i = 0; i < hits; i++)
            {
                if (target == null || !target.IsAlive) yield break;
                Vector3 at = target.Center;
                float side = at.x >= caster.transform.position.x ? 1f : -1f;
                float ang = (i % 2 == 0 ? -30f : 50f) + UnityEngine.Random.Range(-15f, 15f);
                var slash = FxPiece.Spawn(SpriteFactory.Slash, at + new Vector3(-0.1f * side, 0.1f, 0f), A(Bright(color, 0.2f), 1f), 0.22f, 0.8f, 1.9f, 1800);
                slash.transform.rotation = Quaternion.Euler(0f, 0f, side > 0f ? ang : 180f - ang);
                slash.sr.flipY = (i % 2 == 1) ^ (side < 0f);
                slash.spin = -300f * side;
                FxPiece.Spawn(SpriteFactory.Glow, at, A(color, 0.7f), 0.2f, 0.5f, 1.3f);
                onHit(i);
                yield return new WaitForSeconds(0.09f);
            }
            if (target != null) Burst(target.Center, color, 0.9f, 8);
        }

        /// <summary>마법탄·화살 여러 발 (발마다 가까운 적들에게 나눠서), 맞은 자리에서 작게 터져요.</summary>
        public static IEnumerator Missiles(Unit caster, List<Unit> targets, Color color, int count, bool arrow, Action<Unit> onHit)
        {
            for (int i = 0; i < count; i++)
            {
                if (caster == null || !caster.IsAlive || targets.Count == 0) yield break;
                var target = targets[i % targets.Count];
                if (target == null || !target.IsAlive) continue;
                var t = target;
                Projectile.Spawn(caster.Muzzle, t, Bright(color, 0.1f), arrow ? 15f : 11f, () =>
                {
                    Burst(t.Center, color, 0.6f, 6);
                    onHit(t);
                }, arrow ? ProjectileStyle.Arrow : ProjectileStyle.Magic, true);
                yield return new WaitForSeconds(count > 3 ? 0.07f : 0.12f);
            }
        }

        /// <summary>폭발: 모이는 빛 → 큰 충격파.</summary>
        public static IEnumerator Blast(Vector3 at, Color color, float radius, Action onHit)
        {
            var charge = FxPiece.Spawn(SpriteFactory.Glow, at, A(color, 0.6f), 0.25f, radius * 1.8f, radius * 0.3f);
            charge.fadeFrom = 0.8f;
            yield return new WaitForSeconds(0.22f);
            Burst(at, color, radius, 14);
            onHit();
        }

        /// <summary>메테오: 하늘에서 비스듬히 떨어지는 불덩이(꼬리 포함) → 큰 폭발. count 개가 조금씩 다른 자리에.</summary>
        public static IEnumerator Meteor(Vector3 at, Color color, float radius, int count, Action<Vector3> onHit)
        {
            for (int n = 0; n < count; n++)
            {
                Vector3 land = at + (count > 1 ? new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(-0.8f, 0.8f), 0f) : Vector3.zero);
                Run(OneMeteor(land, color, radius, onHit));
                yield return new WaitForSeconds(0.18f);
            }
        }

        static IEnumerator OneMeteor(Vector3 land, Color color, float radius, Action<Vector3> onHit)
        {
            // 떨어질 자리 표시 (붉은 고리)
            var mark = FxPiece.Spawn(SpriteFactory.Ring, land, A(color, 0.7f), 0.45f, new Vector2(radius * 1.6f, radius * 0.6f), new Vector2(radius * 1.2f, radius * 0.45f), 95);
            mark.fadeFrom = 0.9f;
            Vector3 from = land + new Vector3(-3.5f, 7f, 0f);
            var rock = FxPiece.Spawn(SpriteFactory.Circle, from, Bright(color, 0.5f), 0.45f, 0.7f, 0.9f, 1760);
            var glow = FxPiece.Spawn(SpriteFactory.Glow, from, A(color, 0.9f), 0.45f, 1.8f, 2.2f, 1759);
            float t = 0f;
            const float fall = 0.4f;
            while (t < fall)
            {
                t += Time.deltaTime;
                Vector3 p = Vector3.Lerp(from, land, t / fall);
                if (rock != null) rock.transform.position = p;
                if (glow != null) glow.transform.position = p;
                var trail = FxPiece.Spawn(SpriteFactory.Glow, p, A(color, 0.6f), 0.3f, 1.0f, 0.2f, 1758);
                trail.velocity = new Vector3(-1f, 2f, 0f);
                yield return null;
            }
            if (rock != null) Destroy(rock.gameObject);
            if (glow != null) Destroy(glow.gameObject);
            Burst(land, color, radius, 16);
            // 땅에 남는 불길
            for (int i = 0; i < 6; i++)
            {
                var f = FxPiece.Spawn(SpriteFactory.Glow, land + new Vector3(UnityEngine.Random.Range(-radius, radius) * 0.6f, UnityEngine.Random.Range(-0.3f, 0.3f), 0f),
                    A(color, 0.8f), 0.7f, new Vector2(0.5f, 0.8f), new Vector2(0.3f, 1.6f), 1705);
                f.velocity = Vector3.up * 0.8f;
            }
            CritFx.Play();
            onHit(land);
        }

        /// <summary>번개: 하늘에서 꺾이며 내리치는 빛줄기 + 맞은 자리 섬광.</summary>
        public static void Lightning(Vector3 at, Color color)
        {
            Vector3 top = at + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 7f, 0f);
            Vector3 prev = top;
            const int segments = 7;
            for (int i = 1; i <= segments; i++)
            {
                Vector3 p = Vector3.Lerp(top, at, i / (float)segments);
                if (i < segments) p.x += UnityEngine.Random.Range(-0.45f, 0.45f);
                Segment(prev, p, Bright(color, 0.5f), 0.22f, 0.25f);
                Segment(prev, p, A(color, 0.6f), 0.6f, 0.3f);
                prev = p;
            }
            FxPiece.Spawn(SpriteFactory.Glow, at, A(Bright(color, 0.4f), 1f), 0.3f, 1.2f, 2.6f);
            var ring = FxPiece.Spawn(SpriteFactory.Ring, at, A(color, 0.9f), 0.3f, 0.3f, 1.8f, 1710);
            ring.fadeFrom = 0.3f;
        }

        /// <summary>두 점을 잇는 빛 막대 (번개·빔 조각).</summary>
        static FxPiece Segment(Vector3 a, Vector3 b, Color color, float width, float duration, int order = 1790)
        {
            Vector3 d = b - a;
            var seg = FxPiece.Spawn(SpriteFactory.Beam, (a + b) * 0.5f, color, duration,
                new Vector2(d.magnitude / 0.125f, width), new Vector2(d.magnitude / 0.125f, width * 0.2f), order);
            seg.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return seg;
        }

        /// <summary>쏟아지기: 넓은 곳에 화살·얼음 조각이 비처럼 떨어져요. 한 조각이 떨어질 때마다 onDrop(자리).</summary>
        public static IEnumerator Rain(Vector3 center, Color color, float radius, int drops, bool arrow, Action<Vector3> onDrop)
        {
            // 하늘이 잠깐 어두워진 듯한 그림자 고리
            var shade = FxPiece.Spawn(SpriteFactory.Glow, center, A(color, 0.35f), 0.4f + drops * 0.06f, radius * 2.4f, radius * 2.6f, 80);
            shade.fadeFrom = 0.7f;
            for (int i = 0; i < drops; i++)
            {
                Vector3 land = center + new Vector3(UnityEngine.Random.Range(-radius, radius), UnityEngine.Random.Range(-radius, radius) * 0.6f, 0f);
                Run(OneDrop(land, color, arrow, onDrop));
                yield return new WaitForSeconds(0.05f);
            }
        }

        static IEnumerator OneDrop(Vector3 land, Color color, bool arrow, Action<Vector3> onDrop)
        {
            Vector3 from = land + new Vector3(-1.2f, 5f, 0f);
            Vector3 d = land - from;
            var piece = FxPiece.Spawn(arrow ? SpriteFactory.Beam : SpriteFactory.Glow, from, arrow ? Bright(color, 0.3f) : A(Bright(color, 0.2f), 1f), 0.5f,
                arrow ? new Vector2(5f, 0.18f) : new Vector2(0.5f, 0.9f), arrow ? new Vector2(5f, 0.18f) : new Vector2(0.5f, 0.9f), 1770);
            piece.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + (arrow ? 0f : 90f));
            float t = 0f;
            const float fall = 0.25f;
            while (t < fall && piece != null)
            {
                t += Time.deltaTime;
                piece.transform.position = Vector3.Lerp(from, land, t / fall);
                yield return null;
            }
            if (piece != null) Destroy(piece.gameObject);
            FxPiece.Spawn(SpriteFactory.Glow, land, A(color, 0.85f), 0.25f, 0.4f, 1.1f);
            var r = FxPiece.Spawn(SpriteFactory.Ring, land, A(color, 0.8f), 0.25f, new Vector2(0.2f, 0.1f), new Vector2(0.9f, 0.4f), 1706);
            r.fadeFrom = 0.3f;
            onDrop(land);
        }

        /// <summary>빛줄기: 시전자 앞에서 화면 끝까지 쭉 뻗는 굵은 빔 (그 줄의 적 모두).</summary>
        public static IEnumerator BeamLine(Unit caster, float y, float width, Color color, Action onHit)
        {
            Vector3 from = caster.Muzzle;
            Vector3 to = new Vector3(from.x + 14f, y, 0f);
            FxPiece.Spawn(SpriteFactory.Glow, from, A(Bright(color, 0.3f), 1f), 0.25f, 0.4f, 1.6f, 1795);
            yield return new WaitForSeconds(0.12f);
            var core = Segment(from, to, Bright(color, 0.7f), width * 0.45f, 0.45f, 1796);
            core.startScale = new Vector2(core.startScale.x, width * 0.5f);
            Segment(from, to, A(color, 0.85f), width * 1.3f, 0.5f, 1794);
            // 빔을 따라 흩어지는 빛 알갱이
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / 14f);
                var s = FxPiece.Spawn(SpriteFactory.Circle, p, Bright(color, 0.4f), 0.4f, 0.2f, 0.04f, 1797);
                s.velocity = new Vector3(UnityEngine.Random.Range(0.5f, 2f), UnityEngine.Random.Range(-1.5f, 1.5f), 0f);
            }
            onHit();
        }

        /// <summary>빛기둥: 하늘에서 내려오는 세로 빛 + 바닥 고리.</summary>
        public static IEnumerator Pillar(Vector3 at, Color color, float radius, Action onHit)
        {
            Vector3 ground = at + Vector3.down * 0.4f;
            var mark = FxPiece.Spawn(SpriteFactory.Ring, ground, A(color, 0.9f), 0.35f, new Vector2(radius * 0.4f, radius * 0.15f), new Vector2(radius * 1.6f, radius * 0.6f), 95);
            mark.fadeFrom = 0.8f;
            yield return new WaitForSeconds(0.18f);
            Vector3 sky = at + Vector3.up * 8f;
            var pillar = Segment(sky, ground, A(Bright(color, 0.4f), 0.95f), radius * 0.9f, 0.6f, 1785);
            pillar.fadeFrom = 0.4f;
            var outer = Segment(sky, ground, A(color, 0.5f), radius * 1.8f, 0.7f, 1784);
            outer.endScale = new Vector2(outer.endScale.x, radius * 0.4f);
            Burst(at, color, radius * 0.8f, 10);
            for (int i = 0; i < 8; i++)
            {
                var s = FxPiece.Spawn(SpriteFactory.Circle, ground + new Vector3(UnityEngine.Random.Range(-radius, radius) * 0.4f, 0f, 0f), Bright(color, 0.5f), 0.8f, 0.18f, 0.05f, 1786);
                s.velocity = Vector3.up * UnityEngine.Random.Range(2f, 4f);
            }
            onHit();
        }

        /// <summary>소용돌이: 대상 자리에서 빛 알갱이가 빙글빙글 돌며 ticks 번 피해.</summary>
        public static IEnumerator Vortex(Vector3 at, Color color, float radius, int ticks, Action<int> onTick)
        {
            var core = FxPiece.Spawn(SpriteFactory.Glow, at, A(color, 0.75f), 0.35f * ticks + 0.4f, radius * 0.6f, radius * 2.2f, 1700);
            core.fadeFrom = 0.75f;
            core.spin = 400f;
            for (int arm = 0; arm < 3; arm++)
            {
                var ring = FxPiece.Spawn(SpriteFactory.Ring, at, A(Bright(color, 0.2f), 0.7f), 0.35f * ticks + 0.4f,
                    new Vector2(radius * (0.8f + arm * 0.5f), radius * (0.4f + arm * 0.25f)), new Vector2(radius * (1.4f + arm * 0.5f), radius * (0.6f + arm * 0.25f)), 1701 + arm);
                ring.fadeFrom = 0.7f;
            }
            Run(VortexParticles(at, color, radius, 0.35f * ticks + 0.3f));
            for (int i = 0; i < ticks; i++)
            {
                yield return new WaitForSeconds(0.35f);
                FxPiece.Spawn(SpriteFactory.Glow, at, A(Bright(color, 0.4f), 0.6f), 0.2f, radius * 0.6f, radius * 1.6f, 1705);
                onTick(i);
            }
        }

        static IEnumerator VortexParticles(Vector3 at, Color color, float radius, float seconds)
        {
            float t = 0f;
            var bits = new List<FxPiece>();
            var angles = new List<float>();
            var dist = new List<float>();
            for (int i = 0; i < 16; i++)
            {
                var b = FxPiece.Spawn(SpriteFactory.Circle, at, Bright(color, i % 2 == 0 ? 0.6f : 0.1f), seconds, 0.22f, 0.12f, 1708);
                bits.Add(b);
                angles.Add(i * Mathf.PI * 2f / 16f);
                dist.Add(radius * UnityEngine.Random.Range(0.4f, 1.1f));
            }
            while (t < seconds)
            {
                t += Time.deltaTime;
                for (int i = 0; i < bits.Count; i++)
                {
                    if (bits[i] == null) continue;
                    angles[i] += Time.deltaTime * (7f - dist[i] * 1.5f);
                    float r = dist[i] * (1f - 0.5f * t / seconds);
                    bits[i].transform.position = at + new Vector3(Mathf.Cos(angles[i]) * r, Mathf.Sin(angles[i]) * r * 0.5f + t * 0.4f, 0f);
                }
                yield return null;
            }
        }

        /// <summary>회전 베기: 시전자 둘레로 초승달 베기가 한 바퀴 돌고 충격파.</summary>
        public static IEnumerator Whirl(Unit caster, Color color, float radius, int spins, Action<int> onHit)
        {
            for (int s = 0; s < spins; s++)
            {
                if (caster == null || !caster.IsAlive) yield break;
                Vector3 c = caster.Center;
                for (int i = 0; i < 6; i++)
                {
                    float ang = i * 60f + s * 30f;
                    Vector3 p = c + Quaternion.Euler(0f, 0f, ang) * Vector3.right * radius * 0.55f;
                    var slash = FxPiece.Spawn(SpriteFactory.Slash, p, A(Bright(color, 0.2f), 0.95f), 0.3f, radius * 0.5f, radius * 0.8f, 1790);
                    slash.transform.rotation = Quaternion.Euler(0f, 0f, ang + 90f);
                    slash.spin = -500f;
                }
                var ring = FxPiece.Spawn(SpriteFactory.Ring, c, A(color, 0.9f), 0.35f, radius * 0.5f, radius * 2.1f, 1791);
                ring.fadeFrom = 0.3f;
                onHit(s);
                yield return new WaitForSeconds(0.22f);
            }
        }

        /// <summary>독: 초록 구름이 몇 초 동안 머물며 거품이 올라와요.</summary>
        public static void PoisonCloud(Vector3 at, Color color, float radius, float seconds)
        {
            var cloud = FxPiece.Spawn(SpriteFactory.Glow, at, A(color, 0.55f), seconds, radius * 1.4f, radius * 1.8f, 1690);
            cloud.fadeFrom = 0.75f;
            Run(Bubbles(at, color, radius, seconds));
        }

        static IEnumerator Bubbles(Vector3 at, Color color, float radius, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += 0.12f;
                var b = FxPiece.Spawn(SpriteFactory.Ring, at + new Vector3(UnityEngine.Random.Range(-radius, radius) * 0.5f, UnityEngine.Random.Range(-0.3f, 0.2f), 0f),
                    Bright(color, 0.2f), 0.6f, 0.12f, 0.35f, 1691);
                b.velocity = Vector3.up * UnityEngine.Random.Range(0.6f, 1.2f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        /// <summary>회복: 아군 발밑에서 빛기둥처럼 초록 빛이 솟고 십자 반짝이.</summary>
        public static void HealGlow(Unit ally, Color color)
        {
            Vector3 c = ally.Center;
            var col = FxPiece.Spawn(SpriteFactory.Glow, c, A(color, 0.7f), 0.6f, new Vector2(1.0f, 0.8f), new Vector2(0.7f, 2.8f), 1720);
            col.fadeFrom = 0.4f;
            var ring = FxPiece.Spawn(SpriteFactory.Ring, ally.transform.position + Vector3.down * 0.4f, A(color, 0.9f), 0.5f,
                new Vector2(0.4f, 0.16f), new Vector2(1.8f, 0.7f), 95);
            ring.fadeFrom = 0.3f;
            for (int i = 0; i < 6; i++)
            {
                var plus = FxPiece.Spawn(SpriteFactory.Star, c + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(-0.3f, 0.3f), 0f),
                    Bright(color, 0.3f), 0.8f, 0.3f, 0.1f, 1721);
                plus.velocity = Vector3.up * UnityEngine.Random.Range(1f, 2f);
                plus.spin = 120f;
            }
        }

        /// <summary>보호막·함성을 걸 때 한 번 번쩍.</summary>
        public static void BuffFlash(Unit ally, Color color, bool shield)
        {
            var ring = FxPiece.Spawn(shield ? SpriteFactory.Ring : SpriteFactory.Glow, ally.Center, A(color, 0.95f), 0.4f,
                shield ? 2.6f : 0.6f, shield ? 1.4f : 2.4f, 1722);
            ring.fadeFrom = 0.3f;
            for (int i = 0; i < 5; i++)
            {
                var s = FxPiece.Spawn(SpriteFactory.Star, ally.Center + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, 0f), Bright(color, 0.3f), 0.7f, 0.3f, 0.08f, 1723);
                s.velocity = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(1.2f, 2.2f), 0f);
            }
        }
    }
}
