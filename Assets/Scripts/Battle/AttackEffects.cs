using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>평타 이펙트: 베기 자국, 회복 반짝이. 잠깐 보였다 사라져요.</summary>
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

        /// <summary>근접 공격이 맞은 자리에 초승달 모양 베기 자국.</summary>
        public static void Slash(Vector3 position, float dirX, Color color)
        {
            float side = dirX >= 0f ? 1f : -1f;
            var fx = Create("Slash", SpriteFactory.Slash, position + new Vector3(-0.1f * side, 0.15f, 0f), color, 0.18f, 0.7f, 1.25f);
            fx.transform.rotation = Quaternion.Euler(0f, 0f, side > 0f ? -30f : 150f);
            fx.sr.flipY = side < 0f;
            fx.spin = -260f * side;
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
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, 1f - (1f - k) * (1f - k));
            var c = baseColor;
            c.a = baseColor.a * (1f - k);
            sr.color = c;
            if (life >= duration) Destroy(gameObject);
        }
    }
}
