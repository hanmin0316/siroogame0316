using System;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 그림 한 장으로 하는 코드 애니메이션: 숨쉬기, 걸을 때 통통, 평타 모션, 맞을 때 밀림.
    /// 그림(Visual) 자식만 움직이고 유닛 위치는 건드리지 않아요.
    /// 나중에 Spine 같은 뼈대 애니메이션을 쓰면 이 컴포넌트만 바꿔 끼우면 돼요.
    /// </summary>
    public class UnitAnimator : MonoBehaviour
    {
        Transform visual;
        float footY;
        float phase;

        AttackMotion motion;
        float attackTime = -1f;
        float attackDuration;
        float impactAt;
        bool impactDone;
        Vector2 dir = Vector2.right;
        Action onImpact;

        float hitTime = -1f;
        float hitDir;

        /// <summary>이동 중이면 통통 뛰는 걸음.</summary>
        public bool Moving { get; set; }

        /// <summary>투사체가 나가는 위치 (캐릭터 가슴 높이).</summary>
        public Vector3 MuzzlePosition => visual.position + Vector3.up * 0.15f * transform.localScale.y;

        /// <param name="visualRoot">움직일 그림 자식</param>
        /// <param name="feet">그림의 발 높이 (로컬). 숨쉴 때 발이 땅에 붙어 있도록.</param>
        public void Init(Transform visualRoot, float feet)
        {
            visual = visualRoot;
            footY = feet;
            phase = UnityEngine.Random.Range(0f, 10f);
        }

        /// <summary>평타 모션을 재생하고, 때리는 순간 onHit 을 불러요.</summary>
        public void PlayAttack(Vector2 targetPosition, AttackMotion attackMotion, Action onHit)
        {
            // 이전 모션이 때리기 전에 끊기면 바로 때려요 (피해가 사라지지 않도록)
            FireImpact();
            motion = attackMotion;
            attackDuration = motion == AttackMotion.Melee ? 0.32f : 0.4f;
            impactAt = motion == AttackMotion.Melee ? 0.45f : 0.4f;
            attackTime = 0f;
            impactDone = false;
            onImpact = onHit;
            Vector2 d = targetPosition - (Vector2)transform.position;
            dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
        }

        /// <summary>맞았을 때 밀려나는 모션. dirX: 밀려나는 방향 (-1 왼쪽, 1 오른쪽).</summary>
        public void PlayHit(float dirX)
        {
            hitTime = 0f;
            hitDir = dirX;
        }

        public void ResetPose()
        {
            attackTime = -1f;
            hitTime = -1f;
            onImpact = null;
            Moving = false;
            if (visual == null) return;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
        }

        void FireImpact()
        {
            if (impactDone || onImpact == null) return;
            impactDone = true;
            var callback = onImpact;
            onImpact = null;
            callback();
        }

        void Update()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;
            Vector2 offset = Vector2.zero; // 월드 칸 단위
            float rotation = 0f;
            Vector2 scale = Vector2.one;
            float t = Time.time + phase;

            // 숨쉬기 / 걷기
            if (Moving)
            {
                offset.y += Mathf.Abs(Mathf.Sin(t * 12f)) * 0.09f;
                rotation += Mathf.Sin(t * 12f) * 3f;
            }
            else
            {
                float b = Mathf.Sin(t * 3f);
                scale.y += b * 0.025f;
                scale.x -= b * 0.015f;
            }

            // 평타
            if (attackTime >= 0f)
            {
                attackTime += dt;
                float p = Mathf.Clamp01(attackTime / attackDuration);
                float side = dir.x >= 0f ? 1f : -1f;
                switch (motion)
                {
                    case AttackMotion.Melee:
                        if (p < 0.35f)
                        {
                            // 뒤로 젖히며 힘 모으기
                            float k = p / 0.35f;
                            offset += -dir * 0.12f * k;
                            rotation += 16f * k * side;
                        }
                        else if (p < 0.55f)
                        {
                            // 앞으로 돌진하며 휘두르기
                            float k = (p - 0.35f) / 0.2f;
                            offset += Vector2.Lerp(-dir * 0.12f, dir * 0.42f, k);
                            rotation += Mathf.Lerp(16f, -24f, k) * side;
                            scale *= 1f + 0.1f * k;
                        }
                        else
                        {
                            // 제자리로
                            float e = 1f - (p - 0.55f) / 0.45f;
                            offset += dir * 0.42f * e * e;
                            rotation += -24f * side * e * e;
                            scale *= 1f + 0.1f * e;
                        }
                        break;

                    case AttackMotion.Bow:
                    case AttackMotion.Magic:
                        if (p < 0.4f)
                        {
                            // 뒤로 당기며 웅크리기
                            float k = p / 0.4f;
                            offset += -dir * 0.12f * k;
                            scale.x *= 1f + 0.07f * k;
                            scale.y *= 1f - 0.09f * k;
                            if (motion == AttackMotion.Magic) offset.y += 0.1f * k;
                        }
                        else
                        {
                            // 발사! 반동으로 살짝 튀었다 돌아오기
                            float k = (p - 0.4f) / 0.6f;
                            float e = 1f - k;
                            float pop = Mathf.Sin(k * Mathf.PI);
                            offset += -dir * 0.12f * e * e + dir * 0.06f * pop;
                            scale.x *= 1f + 0.07f * e * e - 0.04f * pop;
                            scale.y *= 1f - 0.09f * e * e + 0.07f * pop;
                            if (motion == AttackMotion.Magic) offset.y += 0.1f * e;
                        }
                        break;

                    case AttackMotion.Heal:
                        {
                            float s = Mathf.Sin(p * Mathf.PI);
                            offset.y += 0.2f * s;
                            scale *= 1f + 0.08f * s;
                        }
                        break;
                }

                if (p >= impactAt) FireImpact();
                if (p >= 1f) attackTime = -1f;
            }

            // 맞았을 때 밀림 + 찌그러짐
            if (hitTime >= 0f)
            {
                hitTime += dt;
                float k = Mathf.Clamp01(hitTime / 0.18f);
                float e = 1f - k;
                offset.x += hitDir * 0.15f * e;
                rotation += -hitDir * 8f * e;
                scale.x *= 1f + 0.1f * e;
                scale.y *= 1f - 0.1f * e;
                if (k >= 1f) hitTime = -1f;
            }

            // 찌그러져도 발은 땅에 붙어 있게
            offset.y += footY * (1f - scale.y) * transform.localScale.y;

            float inv = transform.localScale.x > 0f ? 1f / transform.localScale.x : 1f;
            visual.localPosition = new Vector3(offset.x * inv, offset.y * inv, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, rotation);
            visual.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
