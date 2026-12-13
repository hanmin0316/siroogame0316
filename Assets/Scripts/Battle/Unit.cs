using System;
using IdleGacha.Core;
using IdleGacha.Data;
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

        /// <summary>불사 (레이드 보스): 체력이 바닥나면 다시 가득 차고 죽지 않아요. 준 피해는 넘친 만큼까지 모두 집계돼요.</summary>
        public bool immortal;
        /// <summary>불사 상태에서 체력바를 몇 번 다 깎았는지.</summary>
        public int immortalBreaks;
        public float HpRatio => maxHp <= 0 ? 0f : (float)(hp / maxHp);

        BattleManager battle;
        SpriteRenderer body;
        SpriteRenderer shadow;   // 발밑 그림자 (배경 위에 떠 보이지 않게)
        static Sprite shadowSprite;
        SpriteRenderer hpBg;
        SpriteRenderer hpFillRenderer;
        MeshRenderer labelRenderer;
        SpriteRenderer hpBgInner;
        Transform hpFill;
        Color baseColor;
        Color flashColor = Color.white;
        /// <summary>원거리 공격 구슬 색 (데이터에 정한 색).</summary>
        Color projectileColor;
        float cooldown;
        float flashTimer;
        float chargeTimer;
        Vector3 baseScale;
        UnitAnimator animator;
        bool movedLastFrame;

        /// <summary>치명타 확률 (0~1)과 피해 배율. 몬스터는 0 이라 치명타가 없어요.</summary>
        public float critChance;
        public float critMultiplier = 2f;

        /// <summary>평타 모션 (BattleManager 가 정해요).</summary>
        public AttackMotion motion = AttackMotion.Melee;

        const float HpBarWidth = 1.0f;

        // ---------- 스킬 버프 ----------
        float guard, guardTime;      // 받는 피해 줄이기 (0~1)
        float rally, rallyTime;      // 공격력 +%
        SkillAura guardAura, rallyAura;

        /// <summary>함성 같은 버프를 반영한 지금 공격력.</summary>
        public double CurrentAttack => attack * (rallyTime > 0f ? 1.0 + rally : 1.0);

        /// <summary>몸 가운데 (이펙트 위치).</summary>
        public Vector3 Center => transform.position + Vector3.up * 0.15f * transform.localScale.y;

        /// <summary>발밑 (픽셀 이펙트 기준점).</summary>
        public Vector3 Feet => transform.position + Vector3.up * feetLocalY * transform.localScale.y;

        /// <summary>머리 위 (느낌표·후광 자리).</summary>
        public Vector3 Head => transform.position + Vector3.up * headLocalY * transform.localScale.y;

        float feetLocalY = -0.5f, headLocalY = 0.5f;

        /// <summary>마법탄이 나가는 자리.</summary>
        public Vector3 Muzzle => animator != null ? animator.MuzzlePosition : Center;

        /// <summary>보호막: seconds 동안 받는 피해 x (1 - amount). 더 센 쪽으로 덮어써요.</summary>
        public void AddGuard(float amount, float seconds, Color color)
        {
            if (!IsAlive) return;
            guard = guardTime > 0f ? Mathf.Max(guard, amount) : amount;
            guardTime = Mathf.Max(guardTime, seconds);
            if (guardAura == null) guardAura = SkillAura.Attach(this, color, true);
            else guardAura.Refresh(color);
        }

        /// <summary>함성: seconds 동안 공격력 + amount.</summary>
        public void AddRally(float amount, float seconds, Color color)
        {
            if (!IsAlive) return;
            rally = rallyTime > 0f ? Mathf.Max(rally, amount) : amount;
            rallyTime = Mathf.Max(rallyTime, seconds);
            if (rallyAura == null) rallyAura = SkillAura.Attach(this, color, false);
            else rallyAura.Refresh(color);
        }

        void TickBuffs()
        {
            if (guardTime > 0f && (guardTime -= Time.deltaTime) <= 0f) { guard = 0f; if (guardAura != null) guardAura.End(); guardAura = null; }
            if (rallyTime > 0f && (rallyTime -= Time.deltaTime) <= 0f) { rally = 0f; if (rallyAura != null) rallyAura.End(); rallyAura = null; }
        }

        void ClearBuffs()
        {
            guard = rally = guardTime = rallyTime = 0f;
            if (guardAura != null) guardAura.End();
            if (rallyAura != null) rallyAura.End();
            guardAura = rallyAura = null;
        }

        /// <summary>스킬을 쓸 때 몸이 잠깐 빛나요.</summary>
        public void Glow(float seconds = 0.4f) => chargeTimer = Mathf.Max(chargeTimer, seconds);

        /// <summary>스킬 모션 (평타 모션을 빌려 써요). onHit 은 휘두르는 순간에.</summary>
        public void PlaySkillMotion(Vector3 at, Action onHit)
        {
            if (animator != null) animator.PlayAttack(at, motion == AttackMotion.Auto ? AttackMotion.Magic : motion, onHit, true);
            else onHit?.Invoke();
        }

        /// <summary>쓰러진 영웅을 체력 ratio 로 다시 일으켜요 (부활 스킬).</summary>
        public bool Revive(float ratio)
        {
            if (IsAlive || team != Team.Hero || !gameObject.activeInHierarchy) return false;
            hp = Math.Max(1, maxHp * ratio);
            body.color = baseColor;
            transform.localScale = baseScale;
            if (animator != null)
            {
                animator.enabled = true;
                animator.ResetPose();
            }
            AttackEffects.HealSparkle(transform.position);
            DamagePopup.Show(transform.position + Vector3.up * 0.8f * transform.localScale.y, "부활!", new Color(1f, 0.9f, 0.4f));
            UpdateHpBar();
            return true;
        }

        /// <param name="art">캐릭터 그림. null 이면 예전처럼 네모/동그라미로 그려요.</param>
        /// <param name="tintArt">true 면 그림을 color 로 물들여요 (공용 몬스터 그림).</param>
        public void Setup(BattleManager owner, Team unitTeam, string unitName, Color color, float size, bool round,
            Sprite art = null, bool tintArt = false)
        {
            battle = owner;
            team = unitTeam;
            displayName = unitName;
            projectileColor = color;

            // 그림은 Visual 자식에 두고, 애니메이션은 이 자식만 움직여요
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            body = visual.AddComponent<SpriteRenderer>();
            if (art != null)
            {
                body.sprite = art;
                // 공용 그림은 몬스터 색으로 물들이되 너무 어둡지 않게 살짝 밝혀요
                baseColor = tintArt ? Color.Lerp(color, Color.white, 0.2f) : Color.white;
                flashColor = new Color(1f, 0.55f, 0.55f); // 맞으면 잠깐 붉게
            }
            else
            {
                body.sprite = round ? SpriteFactory.Circle : SpriteFactory.Square;
                baseColor = color;
            }
            body.color = baseColor;
            baseScale = Vector3.one * size;
            transform.localScale = baseScale;

            // 그림 위·아래 끝 (그림 캔버스 여백을 조금 빼요)
            float top = 0.5f, bottom = -0.5f;
            if (art != null)
            {
                top = art.bounds.max.y * 0.85f;
                bottom = art.bounds.min.y * 0.85f;
            }
            feetLocalY = bottom + 0.04f;
            headLocalY = top;

            // 발밑 그림자: 부드러운 타원. 모든 캐릭터·몬스터보다 뒤, 배경보다 앞에 그려요
            if (shadowSprite == null) shadowSprite = BuildShadowSprite(64);
            shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.sprite = shadowSprite;
            shadow.color = new Color(0f, 0f, 0f, 0.42f);
            shadow.sortingOrder = 50;
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0f, bottom + 0.04f, 0f);
            float shadowWidth = art != null ? Mathf.Min(art.bounds.size.x * 0.55f, 1.3f) : 0.9f;
            shadow.transform.localScale = new Vector3(shadowWidth, shadowWidth * 0.28f, 1f);

            // 체력바 (부모 크기에 영향받지 않게 크기를 나눠서 보정)
            float inv = 1f / size;
            var outline = new GameObject("HpOutline").AddComponent<SpriteRenderer>();
            outline.sprite = SpriteFactory.Square;
            outline.color = Theme.Outline;
            outline.transform.SetParent(transform, false);
            outline.transform.localPosition = new Vector3(0f, top + 0.15f * inv, 0f);
            outline.transform.localScale = new Vector3((HpBarWidth + 0.08f) * inv, 0.2f * inv, 1f);
            hpBg = outline;

            var bg = new GameObject("HpBg").AddComponent<SpriteRenderer>();
            bg.sprite = SpriteFactory.Square;
            bg.color = Theme.Cream;
            bg.transform.SetParent(outline.transform, false);
            bg.transform.localScale = new Vector3(HpBarWidth / (HpBarWidth + 0.08f), 0.12f / 0.2f, 1f);

            var fill = new GameObject("HpFill").AddComponent<SpriteRenderer>();
            fill.sprite = SpriteFactory.Square;
            fill.color = team == Team.Hero ? Theme.Green : Theme.Pink;
            fill.transform.SetParent(bg.transform, false);
            hpFill = fill.transform;
            hpFillRenderer = fill;
            hpBgInner = bg;

            // 이름표
            var label = DamagePopup.CreateText(unitName, 30, new Color(1f, 1f, 1f, 0.95f));
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, bottom - 0.12f * inv, 0f);
            label.transform.localScale = Vector3.one * inv;
            labelRenderer = label.GetComponent<MeshRenderer>();
            UpdateSorting();

            animator = gameObject.AddComponent<UnitAnimator>();
            animator.Init(visual.transform, bottom);

            cooldown = UnityEngine.Random.Range(0f, attackInterval * 0.5f);
            UpdateHpBar();
        }

        /// <summary>의상(그림)과 색감을 바꿔요. 장비 창에서 고르면 바로 전투에 반영돼요.</summary>
        public void SetAppearance(Sprite art, Color tint)
        {
            if (body == null) return;
            if (art != null) body.sprite = art;
            baseColor = tint;
            if (IsAlive && flashTimer <= 0f) body.color = baseColor;
        }

        public void ResetForBattle(Vector2 position)
        {
            ClearBuffs();
            hp = maxHp;
            cooldown = UnityEngine.Random.Range(0f, attackInterval * 0.5f);
            transform.position = position;
            transform.localScale = baseScale;
            body.color = baseColor;
            gameObject.SetActive(true);
            if (animator != null)
            {
                animator.enabled = true;
                animator.ResetPose();
            }
            UpdateHpBar();
        }

        void Update()
        {
            UpdateSorting();
            if (shadow != null) shadow.enabled = IsAlive;
            if (animator != null)
            {
                animator.Moving = movedLastFrame;
                movedLastFrame = false;
            }
            if (!IsAlive || battle == null) return;
            UpdateVisuals();
            TickBuffs();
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
            Vector2 before = transform.position;
            transform.position = Vector2.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);
            if (((Vector2)transform.position - before).sqrMagnitude > 0.000001f) movedLastFrame = true;
        }

        void Act(Unit target)
        {
            bool heal = target.team == team;
            double amount = heal ? CurrentAttack : (isHealer ? CurrentAttack * 0.5 : CurrentAttack);
            // 치명타는 공격에만 (회복은 그대로)
            bool crit = !heal && critChance > 0f && UnityEngine.Random.value < critChance;
            if (crit) amount *= critMultiplier;
            Vector3 targetPos = target.transform.position;

            Action hit = () =>
            {
                if (target == null || !target.IsAlive) return;
                if (heal) target.Heal(amount);
                else target.TakeDamage(amount, crit);
            };

            bool ranged = attackRange >= 2f;
            // 이번 평타의 모션: 회복이면 회복, 힐러가 공격할 땐 마법탄
            AttackMotion m = heal ? AttackMotion.Heal
                : motion == AttackMotion.Heal || motion == AttackMotion.Auto ? (ranged ? AttackMotion.Magic : AttackMotion.Melee)
                : motion;

            Action impact = () =>
            {
                if (!IsAlive) return;
                PlayAttackSound(m, heal, ranged);
                if (ranged)
                {
                    Color c = heal ? new Color(0.5f, 1f, 0.5f) : projectileColor;
                    // 영웅 평타는 직업마다 달라요: 성직자 = 성광 빛살, 마법사 = 비전 불꽃 구슬
                    var style = heal ? ProjectileStyle.Heal
                        : m == AttackMotion.Bow ? ProjectileStyle.Arrow
                        : team == Team.Hero && isHealer ? ProjectileStyle.Holy
                        : team == Team.Hero && m == AttackMotion.Magic ? ProjectileStyle.Arcane
                        : ProjectileStyle.Magic;
                    Vector3 from = animator != null ? animator.MuzzlePosition : transform.position;
                    float speed = heal ? 7f
                        : style == ProjectileStyle.Arrow ? 12f
                        : style == ProjectileStyle.Holy ? 11f   // 빛살은 빠르게 쭉
                        : style == ProjectileStyle.Arcane ? 8f  // 불꽃 구슬은 조금 묵직하게
                        : 9f;
                    if (crit) speed *= 1.4f;
                    Projectile.Spawn(from, target, c, speed, hit, style, crit);
                }
                else
                {
                    Vector3 at = target != null ? target.transform.position : targetPos;
                    hit();
                    if (crit) AttackEffects.CritSlash(at, at.x - transform.position.x);
                    else AttackEffects.Slash(at, at.x - transform.position.x,
                        team == Team.Hero ? new Color(1f, 1f, 1f, 0.9f) : new Color(1f, 0.55f, 0.6f, 0.9f));
                }
            };

            if (crit) chargeTimer = 0.35f; // 치명타는 힘 모을 때 몸이 노랗게 빛나요
            if (animator != null) animator.PlayAttack(targetPos, m, impact, crit);
            else impact();
        }

        /// <summary>평타 소리. 몬스터 공격은 조금 작게 해서 영웅 소리가 묻히지 않게 해요.</summary>
        void PlayAttackSound(AttackMotion m, bool heal, bool ranged)
        {
            if (team == Team.Monster)
            {
                AudioManager.Sfx(ranged ? "magic" : "slash", 0.35f, 0.12f);
                return;
            }
            string name = heal ? "heal_cast"
                : m == AttackMotion.Bow ? "bow"
                : m == AttackMotion.Magic ? "magic"
                : "slash";
            AudioManager.Sfx(name, 0.7f);
        }

        public void TakeDamage(double amount, bool crit = false)
        {
            if (!IsAlive) return;
            if (guardTime > 0f) amount *= 1.0 - guard; // 보호막
            if (team == Team.Hero) AudioManager.Sfx("hurt", 0.5f, 0.1f);
            else if (crit) AudioManager.Sfx("crit", 1f, 0.03f);
            else AudioManager.Sfx("hit", isBoss ? 0.9f : 0.6f, 0.1f);
            Damaged?.Invoke(this, immortal ? amount : Math.Min(amount, hp));
            hp -= amount;
            if (immortal && hp <= 0 && maxHp > 0)
            {
                // 죽지 않고 체력바가 다시 차요 (넘친 피해는 다음 줄에서 이어서 깎여요)
                int loops = (int)Math.Min(1000, Math.Floor(-hp / maxHp) + 1);
                hp += maxHp * loops;
                if (hp <= 0) hp = maxHp;
                immortalBreaks += loops;
            }
            flashTimer = 0.1f;
            if (animator != null) animator.PlayHit(team == Team.Hero ? -1f : 1f, crit);
            if (crit)
            {
                // 치명타: 큰 노란 숫자 + 화면 흔들림 + 아주 잠깐 멈춤
                DamagePopup.ShowCrit(transform.position + Vector3.up * 0.7f * transform.localScale.y, NumberFormat.Short(amount));
                CritFx.Play();
            }
            else
            {
                DamagePopup.Show(transform.position + Vector3.up * 0.6f * transform.localScale.y,
                    NumberFormat.Short(amount), team == Team.Hero ? new Color(1f, 0.45f, 0.45f) : Color.white);
            }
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
            AudioManager.Sfx("heal", 0.5f);
            DamagePopup.Show(transform.position + Vector3.up * 0.6f * transform.localScale.y,
                "+" + NumberFormat.Short(amount), new Color(0.4f, 1f, 0.5f));
            AttackEffects.HealSparkle(transform.position);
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
            ClearBuffs();
            Died?.Invoke(this);
            if (team == Team.Monster)
            {
                AudioManager.Sfx("monster_die", isBoss ? 1f : 0.55f);
                Destroy(gameObject);
            }
            else
            {
                body.color = new Color(0.4f, 0.4f, 0.4f, 0.5f);
                transform.localScale = baseScale;
                if (animator != null)
                {
                    animator.ResetPose();
                    animator.enabled = false;
                }
            }
        }

        /// <summary>아래쪽(앞쪽)에 있는 유닛이 위에 그려지도록 그리는 순서를 정해요.</summary>
        void UpdateSorting()
        {
            if (body == null) return;
            int order = 100 + Mathf.RoundToInt(-transform.position.y * 10f) * 5;
            body.sortingOrder = order;
            if (hpBg != null) hpBg.sortingOrder = order + 1;
            if (hpBgInner != null) hpBgInner.sortingOrder = order + 2;
            if (hpFillRenderer != null) hpFillRenderer.sortingOrder = order + 3;
            if (labelRenderer != null) labelRenderer.sortingOrder = order + 4;
        }

        void UpdateHpBar()
        {
            if (hpFill == null) return;
            float r = Mathf.Clamp01(HpRatio);
            hpFill.localScale = new Vector3(r, 1f, 1f);
            hpFill.localPosition = new Vector3(-(1f - r) * 0.5f, 0f, 0f);
        }

        /// <summary>가운데가 진하고 가장자리로 부드럽게 사라지는 동그란 그림자 (크기 1칸). 늘려서 타원으로 써요.</summary>
        static Sprite BuildShadowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a); // 부드럽게
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
        }

        void UpdateVisuals()
        {
            if (chargeTimer > 0f)
            {
                chargeTimer -= Time.deltaTime;
                float glow = Mathf.Abs(Mathf.Sin(chargeTimer * 30f)) * 0.6f;
                body.color = chargeTimer > 0f ? Color.Lerp(baseColor, new Color(1f, 0.9f, 0.35f), glow) : baseColor;
            }
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                body.color = flashTimer > 0f ? flashColor : baseColor;
            }
        }
    }
}
