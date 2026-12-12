using System;
using System.Collections.Generic;
using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>투사체 하나 (캔버스 px 좌표).</summary>
    public class FxProjectile
    {
        public float x, y, tx, ty;
        public float speed = 14f;                 // 60fps 기준 한 프레임에 움직이는 px
        public Action<FxCtx, FxProjectile> draw;
        public Action<FxProjectile> onTick;
        public Action onHit;
    }

    /// <summary>입자 옵션 (쇼케이스의 spawnParticles 옵션과 같아요).</summary>
    public class PO
    {
        public string color = "#fbbf24";
        public string[] colors;
        public float speedMin = 1, speedMax = 6;
        public float sizeMin = 2, sizeMax = 6;
        public float lifeMin = 0.4f, lifeMax = 0.9f;
        public float gravity = 0f;
        public float drag = 0.96f;
        public float angleMin = 0f, angleMax = Mathf.PI * 2f;
        public string shape = "circle";            // circle | spark | cross | feather | shard
        public string blend = "lighter";
    }

    /// <summary>
    /// 스킬 이펙트 실행기: 그리기 이펙트(addEffect), 투사체, 입자, 화면 번쩍임, 지연 실행.
    /// 쇼케이스의 update/render 를 그대로 옮겼어요. 시간은 게임 시간(배속 반영)으로 흘러요.
    /// </summary>
    public class FxSystem : MonoBehaviour
    {
        /// <summary>월드 1칸 = 몇 px. 쇼케이스의 캐릭터(약 70px)가 게임 캐릭터 크기와 비슷해지도록.</summary>
        public const float PxPerUnit = 60f;

        static FxSystem instance;

        public static FxSystem I
        {
            get
            {
                if (instance == null) instance = new GameObject("SkillFxCanvas").AddComponent<FxSystem>();
                return instance;
            }
        }

        class Effect { public float t, duration; public Action<FxCtx, float> draw; public Action<float> update; }
        class Particle
        {
            public float x, y, vx, vy, size, life, maxLife, gravity, drag, rot, vRot;
            public Color color;
            public string shape;
            public bool additive;
        }
        class Delay { public float t; public Action action; }

        readonly List<Effect> effects = new List<Effect>();
        readonly List<FxProjectile> projectiles = new List<FxProjectile>();
        readonly List<Particle> particles = new List<Particle>();
        readonly List<Delay> delays = new List<Delay>();
        float flashAlpha;
        Color flashColor = Color.white;

        readonly FxCtx ctx = new FxCtx();
        Mesh additiveMesh, normalMesh;

        void Awake()
        {
            additiveMesh = MakeLayer("Additive", 1760, true);
            normalMesh = MakeLayer("Normal", 1761, false);
        }

        Mesh MakeLayer(string name, int order, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Fx" + name };
            mesh.MarkDynamic();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(FindShader(additive));
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mesh;
        }

        static Shader FindShader(bool additive)
        {
            var sh = Resources.Load<Shader>(additive ? "Shaders/FxAdditive" : "Shaders/FxAlpha");
            if (sh == null) sh = Shader.Find(additive ? "IdleGacha/FxAdditive" : "IdleGacha/FxAlpha");
            if (sh == null && additive) sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            return sh;
        }

        // ---------- 쇼케이스와 같은 이름의 기능 ----------

        public void AddEffect(float duration, Action<FxCtx, float> draw, Action<float> update = null)
            => effects.Add(new Effect { duration = Mathf.Max(0.01f, duration), draw = draw, update = update });

        public void AddProjectile(FxProjectile p) => projectiles.Add(p);

        public void After(float seconds, Action action) => delays.Add(new Delay { t = seconds, action = action });

        public void Flash(string css, float alpha)
        {
            flashColor = FxColor.Parse(css);
            flashAlpha = Mathf.Max(flashAlpha, alpha * 0.6f); // 실제 게임 화면이라 조금 약하게
        }

        public void SpawnParticles(float x, float y, int count, PO o)
        {
            o = o ?? new PO();
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(o.angleMin, o.angleMax);
                float speed = UnityEngine.Random.Range(o.speedMin, o.speedMax);
                string css = o.colors != null && o.colors.Length > 0 ? o.colors[UnityEngine.Random.Range(0, o.colors.Length)] : o.color;
                particles.Add(new Particle
                {
                    x = x, y = y,
                    vx = Mathf.Cos(angle) * speed, vy = Mathf.Sin(angle) * speed,
                    size = UnityEngine.Random.Range(o.sizeMin, o.sizeMax),
                    life = UnityEngine.Random.Range(o.lifeMin, o.lifeMax), maxLife = o.lifeMax,
                    color = FxColor.Parse(css),
                    gravity = o.gravity, drag = o.drag, shape = o.shape, additive = o.blend == "lighter",
                    rot = UnityEngine.Random.Range(0f, Mathf.PI * 2f), vRot = UnityEngine.Random.Range(-0.15f, 0.15f)
                });
            }
        }

        // ---------- 흐름 ----------

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            float f60 = dt * 60f;

            for (int i = delays.Count - 1; i >= 0; i--)
            {
                delays[i].t -= dt;
                if (delays[i].t > 0f) continue;
                var a = delays[i].action;
                delays.RemoveAt(i);
                Safe(a);
            }

            if (flashAlpha > 0f) flashAlpha = Mathf.Max(0f, flashAlpha - dt * 1.8f);

            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                float dx = p.tx - p.x, dy = p.ty - p.y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float step = p.speed * f60;
                if (p.onTick != null) Safe(() => p.onTick(p));
                if (dist <= step)
                {
                    p.x = p.tx; p.y = p.ty;
                    projectiles.RemoveAt(i);
                    if (p.onHit != null) Safe(p.onHit);
                }
                else
                {
                    p.x += dx / dist * step;
                    p.y += dy / dist * step;
                }
            }

            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var e = effects[i];
                e.t += dt;
                if (e.update != null) { var ef = e; Safe(() => ef.update(ef.t / ef.duration)); }
                if (e.t >= e.duration) effects.RemoveAt(i);
            }

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var pt = particles[i];
                pt.life -= dt;
                if (pt.life <= 0f) { particles.RemoveAt(i); continue; }
                float dragK = Mathf.Pow(pt.drag, f60);
                pt.vx *= dragK;
                pt.vy = pt.vy * dragK + pt.gravity * f60;
                pt.x += pt.vx * f60;
                pt.y += pt.vy * f60;
                pt.rot += pt.vRot * f60;
            }
        }

        void LateUpdate()
        {
            ctx.BeginFrame();
            foreach (var p in projectiles) if (p.draw != null) { var pp = p; Safe(() => pp.draw(ctx, pp)); }
            foreach (var e in effects) { var ee = e; Safe(() => ee.draw(ctx, Mathf.Min(1f, ee.t / ee.duration))); }
            DrawParticles();
            DrawFlash();
            ctx.additiveOut.Apply(additiveMesh);
            ctx.normalOut.Apply(normalMesh);
        }

        void DrawParticles()
        {
            foreach (var pt in particles)
            {
                float alpha = Mathf.Max(0f, pt.life / pt.maxLife);
                ctx.save();
                ctx.globalCompositeOperation = pt.additive ? "lighter" : "source-over";
                ctx.globalAlpha = alpha;
                ctx.translate(pt.x, pt.y);
                ctx.rotate(pt.rot);
                ctx.fillStyle = pt.color;
                ctx.strokeStyle = pt.color;
                float sz = pt.size;
                switch (pt.shape)
                {
                    case "spark":
                        ctx.lineWidth = Mathf.Max(1.5f, sz * 0.45f);
                        ctx.beginPath(); ctx.moveTo(-sz * 1.8f, 0); ctx.lineTo(sz * 1.8f, 0); ctx.stroke();
                        break;
                    case "cross":
                        ctx.lineWidth = 2f;
                        ctx.beginPath();
                        ctx.moveTo(-sz, 0); ctx.lineTo(sz, 0);
                        ctx.moveTo(0, -sz); ctx.lineTo(0, sz);
                        ctx.stroke();
                        break;
                    case "feather":
                        ctx.beginPath(); ctx.ellipse(0, 0, sz * 1.6f, sz * 0.55f, 0, 0, Mathf.PI * 2f); ctx.fill();
                        break;
                    case "shard":
                        ctx.beginPath(); ctx.moveTo(0, -sz * 1.4f); ctx.lineTo(sz, sz); ctx.lineTo(-sz, sz); ctx.closePath(); ctx.fill();
                        break;
                    default:
                        ctx.beginPath(); ctx.arc(0, 0, sz, 0, Mathf.PI * 2f); ctx.fill();
                        break;
                }
                ctx.restore();
            }
        }

        void DrawFlash()
        {
            if (flashAlpha <= 0f) return;
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            ctx.save();
            ctx.globalCompositeOperation = "lighter";
            ctx.globalAlpha = flashAlpha;
            ctx.fillStyle = flashColor;
            ctx.fillRect((c.x - w) * PxPerUnit, -(c.y + h) * PxPerUnit, w * 2f * PxPerUnit, h * 2f * PxPerUnit);
            ctx.restore();
        }

        static void Safe(Action a)
        {
            try { a(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>월드 좌표 → 캔버스 px.</summary>
        public static Vector2 ToPx(Vector3 world) => new Vector2(world.x * PxPerUnit, -world.y * PxPerUnit);

        /// <summary>캔버스 px → 월드 좌표.</summary>
        public static Vector3 ToWorld(float x, float y) => new Vector3(x / PxPerUnit, -y / PxPerUnit, 0f);
    }
}
