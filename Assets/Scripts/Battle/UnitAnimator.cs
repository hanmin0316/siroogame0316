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
        float hitPower = 1f;
        /// <summary>치명타면 모든 움직임을 크게.</summary>
        float power = 1f;
        bool crit;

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
        /// <param name="critical">치명타: 더 오래 힘을 모으고, 더 크게 휘둘러요.</param>
        public void PlayAttack(Vector2 targetPosition, AttackMotion attackMotion, Action onHit, bool critical = false)
        {
            // 이전 모션이 때리기 전에 끊기면 바로 때려요 (피해가 사라지지 않도록)
            FireImpact();
            motion = attackMotion;
            crit = critical;
            power = critical ? 1.8f : 1f;
            attackDuration = (motion == AttackMotion.Melee ? 0.32f : 0.4f) * (critical ? 1.5f : 1f);
            // 치명타는 힘 모으는 시간이 길어서 때리는 순간도 늦게
            impactAt = (motion == AttackMotion.Melee ? 0.45f : 0.4f) + (critical ? 0.1f : 0f);
            attackTime = 0f;
            impactDone = false;
            onImpact = onHit;
            Vector2 d = targetPosition - (Vector2)transform.position;
            dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
        }

        /// <summary>맞았을 때 밀려나는 모션. dirX: 밀려나는 방향 (-1 왼쪽, 1 오른쪽).</summary>
        public void PlayHit(float dirX, bool critical = false)
        {
            hitTime = 0f;
            hitDir = dirX;
            hitPower = critical ? 2.2f : 1f;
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
            if (Moving && attackTime < 0f)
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
                // 치명타는 힘 모으기 구간이 길어요 (0.35 → 0.45)
                float windEnd = crit ? 0.45f : 0.35f;
                float strikeEnd = windEnd + 0.2f;
                switch (motion)
                {
                    case AttackMotion.Melee:
                        if (p < windEnd)
                        {
                            // 뒤로 젖히며 힘 모으기 (치명타는 부들부들 떨려요)
                            float k = p / windEnd;
                            offset += -dir * 0.12f * power * k;
                            rotation += 16f * power * k * side;
                            if (crit) offset.x += Mathf.Sin(attackTime * 90f) * 0.025f * k;
                        }
                        else if (p < strikeEnd)
                        {
                            // 앞으로 돌진하며 휘두르기
                            float k = (p - windEnd) / 0.2f;
                            offset += Vector2.Lerp(-dir * 0.12f * power, dir * 0.42f * power, k);
                            rotation += Mathf.Lerp(16f * power, -24f * power, k) * side;
                            scale *= 1f + 0.1f * power * k;
                            if (crit) offset.y += 0.15f * Mathf.Sin(k * Mathf.PI); // 치명타는 뛰어올라 내려찍기
                        }
                        else
                        {
                            // 제자리로
                            float e = 1f - (p - strikeEnd) / (1f - strikeEnd);
                            offset += dir * 0.42f * power * e * e;
                            rotation += -24f * power * side * e * e;
                            scale *= 1f + 0.1f * power * e;
                        }
                        break;

                    case AttackMotion.Bow:
                    case AttackMotion.Magic:
                        {
                            float release = crit ? 0.5f : 0.4f;
                            if (p < release)
                            {
                                // 뒤로 당기며 웅크리기 (치명타는 더 깊게, 떨림)
                                float k = p / release;
                                offset += -dir * 0.12f * power * k;
                                scale.x *= 1f + 0.07f * power * k;
                                scale.y *= 1f - 0.09f * power * k;
                                if (motion == AttackMotion.Magic) offset.y += 0.1f * power * k;
                                if (crit) offset.x += Mathf.Sin(attackTime * 90f) * 0.02f * k;
                            }
                            else
                            {
                                // 발사! 반동으로 튀었다 돌아오기
                                float k = (p - release) / (1f - release);
                                float e = 1f - k;
                                float pop = Mathf.Sin(k * Mathf.PI);
                                offset += -dir * 0.12f * power * e * e + dir * 0.06f * power * pop;
                                scale.x *= 1f + 0.07f * power * e * e - 0.04f * power * pop;
                                scale.y *= 1f - 0.09f * power * e * e + 0.07f * power * pop;
                                if (motion == AttackMotion.Magic) offset.y += 0.1f * power * e;
                            }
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
                float k = Mathf.Clamp01(hitTime / (0.18f * Mathf.Sqrt(hitPower)));
                float e = 1f - k;
                offset.x += hitDir * 0.15f * hitPower * e;
                rotation += -hitDir * 8f * hitPower * e;
                scale.x *= 1f + 0.1f * hitPower * e;
                scale.y *= 1f - 0.1f * hitPower * e;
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
