using System;
using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>원거리 공격용 작은 구슬. 대상에 닿으면 onHit 실행.</summary>
    public class Projectile : MonoBehaviour
    {
        Unit target;
        float speed;
        Action onHit;

        public static void Spawn(Vector3 from, Unit target, Color color, float speed, Action onHit)
        {
            var go = new GameObject("Projectile");
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.25f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle;
            sr.color = color;
            sr.sortingOrder = 1500;
            var p = go.AddComponent<Projectile>();
            p.target = target;
            p.speed = speed;
            p.onHit = onHit;
        }

        void Update()
        {
            if (target == null || !target.IsAlive)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 dest = target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, dest, speed * Time.deltaTime);
            if ((transform.position - dest).sqrMagnitude < 0.04f)
            {
                onHit?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
