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
    /// 스킬 공통 연출: 머리 위 스킬 이름. 스킬마다 다른 이펙트는 SkillEffects64 (보내 준 64종 쇼케이스)에 있어요.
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
    }
}
