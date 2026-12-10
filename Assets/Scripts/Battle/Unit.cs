using System;
using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    public enum Team { Hero, Monster }

    /// <summary>
    /// 영웅/몬스터 공용 유닛. 자동으로 가장 가까운 적에게 다가가 공격합니다.
    /// 힐러는 체력이 가장 낮은 아군을 먼저 회복합니다.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public Team team;
        public string displayName;
        public bool isHealer;
        public bool isBoss;
        public double maxHp;
        public double hp;
        public double attack;
        public float attackInterval = 1f;
        public float attackRange = 1f;
        public float moveSpeed = 2f;
        public double goldReward;
        public Vector2 homePosition;

        public event Action<Unit> Died;
        /// <summary>실제로 깎인 체력만큼 (넘친 피해는 빼고). 레이드 피해량 집계용.</summary>
        public event Action<Unit, double> Damaged;

        public bool IsAlive => hp > 0;
        public float HpRatio => maxHp <= 0 ? 0f : (float)(hp / maxHp);

        BattleManager battle;
        SpriteRenderer body;
        Transform hpFill;
        Color baseColor;
        float cooldown;
        float flashTimer;
        float lungeTimer;
        Vector3 baseScale;

        const float HpBarWidth = 1.0f;

        public void Setup(BattleManager owner, Team unitTeam, string unitName, Color color, float size, bool round)
        {
            battle = owner;
            team = unitTeam;
            displayName = unitName;
            baseColor = color;

            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = round ? SpriteFactory.Circle : SpriteFactory.Square;
            body.color = color;
            body.sortingOrder = 1;
            baseScale = Vector3.one * size;
            transform.localScale = baseScale;

            // 체력바 (부모 크기에 영향받지 않게 크기를 나눠서 보정)
            float inv = 1f / size;
            var bg = new GameObject("HpBg").AddComponent<SpriteRenderer>();
            bg.sprite = SpriteFactory.Square;
            bg.color = new Color(0f, 0f, 0f, 0.7f);
            bg.sortingOrder = 5;
            bg.transform.SetParent(transform, false);
            bg.transform.localPosition = new Vector3(0f, 0.5f + 0.2f * inv, 0f);
            bg.transform.localScale = new Vector3(HpBarWidth * inv, 0.12f * inv, 1f);

            var fill = new GameObject("HpFill").AddComponent<SpriteRenderer>();
            fill.sprite = SpriteFactory.Square;
            fill.color = team == Team.Hero ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.3f);
            fill.sortingOrder = 6;
            fill.transform.SetParent(bg.transform, false);
            hpFill = fill.transform;

            // 이름표
            var label = DamagePopup.CreateText(unitName, 30, new Color(1f, 1f, 1f, 0.85f));
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, -0.5f - 0.25f * inv, 0f);
            label.transform.localScale = Vector3.one * inv;

            cooldown = UnityEngine.Random.Range(0f, attackInterval * 0.5f);
            UpdateHpBar();
        }

        public void ResetForBattle(Vector2 position)
        {
            hp = maxHp;
            cooldown = UnityEngine.Random.Range(0f, attackInterval * 0.5f);
            transform.position = position;
            transform.localScale = baseScale;
            body.color = baseColor;
            gameObject.SetActive(true);
            UpdateHpBar();
        }

        void Update()
        {
            if (!IsAlive || battle == null) return;
            UpdateVisuals();
            if (!battle.IsRunning) return;

            cooldown -= Time.deltaTime;
            Unit target = isHealer ? battle.FindHealTarget(this) : null;
            if (target == null) target = battle.FindNearestEnemy(this);

            if (target == null)
            {
                if (team == Team.Hero) MoveTowards(homePosition);
                return;
            }

            float dist = Vector2.Distance(transform.position, target.transform.position);
            if (dist > attackRange)
            {
                MoveTowards(target.transform.position);
            }
            else if (cooldown <= 0f)
            {
                cooldown = attackInterval;
                Act(target);
            }
        }

        void MoveTowards(Vector2 destination)
        {
            transform.position = Vector2.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);
        }

        void Act(Unit target)
        {
            bool heal = target.team == team;
            double amount = heal ? attack : (isHealer ? attack * 0.5 : attack);
            lungeTimer = 0.12f;

            Action hit = () =>
            {
                if (target == null || !target.IsAlive) return;
                if (heal) target.Heal(amount);
                else target.TakeDamage(amount);
            };

            if (attackRange >= 2f)
            {
                Color c = heal ? new Color(0.5f, 1f, 0.5f) : baseColor;
                Projectile.Spawn(transform.position, target, c, heal ? 7f : 9f, hit);
            }
            else
            {
                hit();
            }
        }

        public void TakeDamage(double amount)
        {
            if (!IsAlive) return;
            Damaged?.Invoke(this, Math.Min(amount, hp));
            hp -= amount;
            flashTimer = 0.1f;
            DamagePopup.Show(transform.position + Vector3.up * 0.6f * transform.localScale.y,
                NumberFormat.Short(amount), team == Team.Hero ? new Color(1f, 0.45f, 0.45f) : Color.white);
            if (hp <= 0)
            {
                hp = 0;
                UpdateHpBar();
                Die();
                return;
            }
            UpdateHpBar();
        }

        public void Heal(double amount)
        {
            if (!IsAlive) return;
            hp = Math.Min(maxHp, hp + amount);
            DamagePopup.Show(transform.position + Vector3.up * 0.6f * transform.localScale.y,
                "+" + NumberFormat.Short(amount), new Color(0.4f, 1f, 0.5f));
            UpdateHpBar();
        }

        /// <summary>무기 강화 등으로 능력치가 바뀔 때. 현재 체력 비율은 유지합니다.</summary>
        public void SetStats(double newMaxHp, double newAttack)
        {
            float ratio = IsAlive ? HpRatio : 0f;
            maxHp = newMaxHp;
            attack = newAttack;
            if (IsAlive) hp = Math.Max(1, maxHp * ratio);
            UpdateHpBar();
        }

        void Die()
        {
            Died?.Invoke(this);
            if (team == Team.Monster)
            {
                Destroy(gameObject);
            }
            else
            {
                body.color = new Color(0.4f, 0.4f, 0.4f, 0.5f);
                transform.localScale = baseScale;
            }
        }

        void UpdateHpBar()
        {
            if (hpFill == null) return;
            float r = Mathf.Clamp01(HpRatio);
            hpFill.localScale = new Vector3(r, 1f, 1f);
            hpFill.localPosition = new Vector3(-(1f - r) * 0.5f, 0f, 0f);
        }

        void UpdateVisuals()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                body.color = flashTimer > 0f ? Color.white : baseColor;
            }
            if (lungeTimer > 0f)
            {
                lungeTimer -= Time.deltaTime;
                transform.localScale = baseScale * (lungeTimer > 0f ? 1.15f : 1f);
            }
        }
    }
}
