using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>평타 이펙트: 베기 자국, 회복 반짝이, 마법사·성직자 탄 꼬리와 터짐. 잠깐 보였다 사라져요.</summary>
    public class AttackEffects : MonoBehaviour
    {
        SpriteRenderer sr;
        Vector3 velocity;
        float life;
        float duration;
        float startScale;
        float endScale;
        float spin;
        Color baseColor;
        Vector3 shape = Vector3.one; // 가로·세로 비율 (십자 반짝이용)

        /// <summary>근접 공격이 맞은 자리에 초승달 모양 베기 자국.</summary>
        public static void Slash(Vector3 position, float dirX, Color color)
        {
            float side = dirX >= 0f ? 1f : -1f;
            var fx = Create("Slash", SpriteFactory.Slash, position + new Vector3(-0.1f * side, 0.15f, 0f), color, 0.18f, 0.7f, 1.25f);
            fx.transform.rotation = Quaternion.Euler(0f, 0f, side > 0f ? -30f : 150f);
            fx.sr.flipY = side < 0f;
            fx.spin = -260f * side;
        }

        /// <summary>치명타 베기: 노란 X자 베기 두 줄 + 큰 빛 터짐.</summary>
        public static void CritSlash(Vector3 position, float dirX)
        {
            float side = dirX >= 0f ? 1f : -1f;
            var gold = new Color(1f, 0.85f, 0.3f, 1f);
            var a = Create("CritSlashA", SpriteFactory.Slash, position + new Vector3(-0.1f * side, 0.2f, 0f), gold, 0.28f, 1.1f, 2.0f);
            a.transform.rotation = Quaternion.Euler(0f, 0f, side > 0f ? -30f : 150f);
            a.sr.flipY = side < 0f;
            a.spin = -200f * side;
            var b = Create("CritSlashB", SpriteFactory.Slash, position + new Vector3(-0.1f * side, 0.2f, 0f), Color.white, 0.28f, 1.0f, 1.8f);
            b.transform.rotation = Quaternion.Euler(0f, 0f, side > 0f ? 60f : 240f);
            b.sr.flipY = side > 0f;
            b.spin = 200f * side;
            CritBurst(position, gold);
        }

        /// <summary>치명타가 맞은 자리에 크게 터지는 빛 + 사방으로 튀는 불꽃.</summary>
        public static void CritBurst(Vector3 position, Color color)
        {
            Create("CritBurst", SpriteFactory.Circle, position, new Color(1f, 1f, 0.85f, 0.9f), 0.22f, 0.4f, 2.0f);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI * 2f / 8f + Random.Range(-0.2f, 0.2f);
                var spark = Create("Spark", SpriteFactory.Circle, position, color, 0.3f, 0.2f, 0.05f);
                spark.velocity = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * Random.Range(3f, 5f);
            }
        }

        /// <summary>회복받은 자리에 초록 반짝이가 위로 올라가요.</summary>
        public static void HealSparkle(Vector3 position)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.4f), 0f);
                var fx = Create("Sparkle", SpriteFactory.Circle, p, new Color(0.55f, 1f, 0.6f), 0.5f, 0.18f, 0.05f);
                fx.velocity = new Vector3(0f, Random.Range(0.8f, 1.4f), 0f);
            }
        }

        /// <summary>맞은 자리에 작게 터지는 빛.</summary>
        public static void HitBurst(Vector3 position, Color color)
        {
            Create("Burst", SpriteFactory.Circle, position, color, 0.15f, 0.25f, 0.8f);
        }

        // ---------------- 마법사 평타 ----------------

        /// <summary>마법사 탄의 불씨 꼬리: 작게 떨어지며 사그라들어요.</summary>
        public static void Ember(Vector3 position, Color color, float size = 1f)
        {
            var p = position + (Vector3)(Random.insideUnitCircle * 0.06f);
            var fx = Create("Ember", SpriteFactory.Circle, p, color, Random.Range(0.18f, 0.28f), 0.13f * size, 0.03f);
            fx.velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.5f), 0f);
            fx.SetOrder(1497);
        }

        /// <summary>
        /// 마법사 평타가 맞은 자리: 보라 마나 고리가 퍼지고 주황 불꽃이 튀어요.
        /// 치명타면 보라·주황 플라스마 폭발이 크게 터져요.
        /// </summary>
        public static void ArcaneImpact(Vector3 at, float dirX, bool crit)
        {
            bool flip = dirX < 0f;
            var purple = new Color(0.7f, 0.4f, 1f, 0.9f);
            var fire = new Color(1f, 0.58f, 0.2f, 1f);
            Create("ArcaneFlash", SpriteFactory.Circle, at, new Color(0.95f, 0.8f, 1f, 0.9f), 0.16f, 0.3f, crit ? 1.3f : 0.9f);
            Create("ArcaneRing", SpriteFactory.Circle, at, new Color(purple.r, purple.g, purple.b, 0.45f), 0.25f, 0.4f, crit ? 1.8f : 1.2f);
            int sparks = crit ? 9 : 5;
            for (int i = 0; i < sparks; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                var s = Create("FireSpark", SpriteFactory.Circle, at, i % 2 == 0 ? fire : purple, 0.3f, 0.12f, 0.03f);
                s.velocity = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) + 0.4f, 0f) * Random.Range(1.8f, crit ? 4f : 3f);
            }
            if (crit)
            {
                PixelFx.Play("plasma-explosion", at, 0.42f, flip);
            }
            else
            {
                // mana-burst 고리 가운데가 기준점보다 45px 위라서 그만큼 내려 줘요
                const float ms = 0.3f;
                PixelFx.Play("mana-burst", at - Vector3.up * (45f * ms / PixelFx.PixelsPerUnit), ms, flip);
                PixelFx.Play("hit-spark-fire", at, 0.75f, flip);
            }
        }

        // ---------------- 성직자 평타 ----------------

        /// <summary>성직자 탄의 반짝이 꼬리: 작은 십자 빛이 살짝 떠오르며 사라져요.</summary>
        public static void HolySpark(Vector3 position, Color color, float size = 1f)
        {
            var p = position + (Vector3)(Random.insideUnitCircle * 0.1f);
            var fx = Cross(p, color, Random.Range(0.22f, 0.32f), 0.2f * size, 0.05f);
            fx[0].velocity = fx[1].velocity = new Vector3(0f, Random.Range(0.2f, 0.6f), 0f);
        }

        /// <summary>
        /// 성직자 평타가 맞은 자리: 금빛 섬광 + 큰 십자 반짝임 + 떠오르는 금가루.
        /// 치명타면 금빛 별(crit-hit)이 크게 터져요.
        /// </summary>
        public static void HolyImpact(Vector3 at, float dirX, bool crit)
        {
            bool flip = dirX < 0f;
            var gold = new Color(1f, 0.85f, 0.35f, 1f);
            var white = new Color(1f, 0.98f, 0.88f, 1f);
            Create("HolyFlash", SpriteFactory.Circle, at, new Color(1f, 0.95f, 0.7f, 0.85f), 0.18f, 0.3f, crit ? 1.4f : 1.0f);
            var big = Cross(at, white, 0.26f, 0.5f, crit ? 1.3f : 0.9f);
            big[0].spin = big[1].spin = 120f;
            int motes = crit ? 8 : 5;
            for (int i = 0; i < motes; i++)
            {
                var p = at + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.2f, 0.25f), 0f);
                var m = Cross(p, i % 2 == 0 ? gold : white, Random.Range(0.4f, 0.6f), 0.2f, 0.05f);
                m[0].velocity = m[1].velocity = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 1.6f), 0f);
            }
            // 치명타: 금빛 별 터짐 (마법사 치명타의 보라 플라스마와 구분돼요)
            if (crit) PixelFx.Play("crit-hit", at, 0.85f, flip);
        }

        /// <summary>네모 두 개로 만든 십자 반짝이 (+ 모양).</summary>
        static AttackEffects[] Cross(Vector3 position, Color color, float duration, float startScale, float endScale)
        {
            var a = Create("CrossH", SpriteFactory.Square, position, color, duration, startScale, endScale);
            var b = Create("CrossV", SpriteFactory.Square, position, color, duration, startScale, endScale);
            a.shape = new Vector3(1f, 0.2f, 1f);
            b.shape = new Vector3(0.2f, 1f, 1f);
            a.transform.localScale = Vector3.Scale(a.shape, Vector3.one * startScale);
            b.transform.localScale = Vector3.Scale(b.shape, Vector3.one * startScale);
            return new[] { a, b };
        }

        void SetOrder(int value)
        {
            sr.sortingOrder = value;
        }

        static AttackEffects Create(string name, Sprite sprite, Vector3 position, Color color, float duration, float startScale, float endScale)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var fx = go.AddComponent<AttackEffects>();
            fx.sr = go.AddComponent<SpriteRenderer>();
            fx.sr.sprite = sprite;
            fx.sr.color = color;
            fx.sr.sortingOrder = 1800;
            fx.baseColor = color;
            fx.duration = duration;
            fx.startScale = startScale;
            fx.endScale = endScale;
            go.transform.localScale = Vector3.one * startScale;
            return fx;
        }

        void Update()
        {
            life += Time.deltaTime;
            float k = Mathf.Clamp01(life / duration);
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            transform.localScale = shape * Mathf.Lerp(startScale, endScale, 1f - (1f - k) * (1f - k));
            var c = baseColor;
            c.a = baseColor.a * (1f - k);
            sr.color = c;
            if (life >= duration) Destroy(gameObject);
        }
    }
}
