using System;
using System.Collections.Generic;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>소환 한 번의 결과.</summary>
    public class GachaPull
    {
        public GachaWeapon weapon;
        public GachaRarity rarity;
        public bool isNew;          // 처음 얻은 무기
        public int stars;           // 뽑은 뒤 별 개수
        public int overflow;        // 별이 다 차서 대신 받은 무기 돌파 재료 개수 (0 이면 없음)
    }

    /// <summary>
    /// 무기 소환 규칙: 다이아 차감, 확률·천장(GachaRules), 무기 도감(별), 보유 효과.
    ///   보유 효과 = 가진 무기마다 (★1 효과 x (1 + (별-1) x 별 보너스)) 를 모두 더한 % 를 파티 전체에 곱해요.
    ///   영웅 공격력 = 기본 x 무기 강화 배율 x (1 + 장비·스킬 %) x (1 + 소환 무기 보유 효과 %)
    /// ⚠️ 지금은 기기 안에서 뽑아요. 출시 전에는 서버에서 뽑고 기록해야 조작을 막을 수 있어요 (기획안 구현 원칙).
    /// </summary>
    public class GachaManager
    {
        readonly GameManager game;
        readonly System.Random random = new System.Random();

        /// <summary>소환하거나 도감이 바뀌면 호출 (창 갱신용)</summary>
        public event Action Changed;

        public GachaManager(GameManager game)
        {
            this.game = game;
            RecalculateBonus();
        }

        public GachaTable Table => game.Config.gacha;
        SaveData Save => game.Save;

        public int Pity => Save.gachaPity;

        /// <summary>SSR 확정까지 남은 횟수 (이번 소환 포함).</summary>
        public int PullsUntilGuarantee => Mathf.Max(1, Table.rules.hardPity - Save.gachaPity);

        /// <summary>다음 1회 소환의 SSR 확률 (%).</summary>
        public double NextSsrPercent => Table.rules.SsrChanceAt(Save.gachaPity + 1) * 100.0;

        public long Cost(int count) => count >= 10 ? Table.tenCost : Table.singleCost * count;

        // ---------- 소환 ----------

        /// <summary>소환할 수 없으면 이유를, 할 수 있으면 null.</summary>
        public string CheckSummon(int count)
        {
            if (Table == null || !Table.IsValid()) return "소환 데이터가 없어요";
            long cost = Cost(count);
            if (Save.diamonds < cost) return "다이아가 부족해요 (" + NumberFormat.Short(cost) + "개 필요)";
            return null;
        }

        /// <summary>count 번 소환해요 (1 또는 10). 못 하면 null 과 함께 토스트로 이유를 보여 줘요.</summary>
        public List<GachaPull> Summon(int count)
        {
            string reason = CheckSummon(count);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return null;
            }

            Save.diamonds -= Cost(count);
            int pity = Save.gachaPity;
            var rarities = Table.rules.RollMany(count, ref pity, random.NextDouble);
            Save.gachaPity = pity;
            Save.gachaTotalPulls += count;

            var results = new List<GachaPull>();
            foreach (var rarity in rarities) results.Add(Grant(rarity));

            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
            return results;
        }

        /// <summary>등급 안에서 무기를 고르게 하나 골라 도감에 넣어요.</summary>
        GachaPull Grant(GachaRarity rarity)
        {
            var pool = Table.WeaponsOf(rarity);
            var weapon = pool[random.Next(pool.Count)];
            int stars = Stars(weapon);
            var pull = new GachaPull { weapon = weapon, rarity = rarity, isNew = stars == 0 };

            if (stars < Table.maxStars)
            {
                stars++;
                SaveData.Set(Save.gachaWeapons, weapon.id, stars);
            }
            else
            {
                pull.overflow = Table.Info(rarity).overflowMaterial;
                if (pull.overflow > 0) game.AddMaterial(Table.overflowMaterialId, pull.overflow);
            }
            pull.stars = stars;
            return pull;
        }

        // ---------- 도감 / 보유 효과 ----------

        public int Stars(GachaWeapon weapon) => weapon == null ? 0 : (int)SaveData.Get(Save.gachaWeapons, weapon.id);

        public bool Owns(GachaWeapon weapon) => Stars(weapon) > 0;

        public int OwnedCount()
        {
            int n = 0;
            foreach (var w in Table.weapons) if (Owns(w)) n++;
            return n;
        }

        /// <summary>무기 하나의 보유 효과 배율 (★1 = 1, 별마다 + 별 보너스).</summary>
        public double StarFactor(GachaWeapon weapon, int stars)
        {
            if (stars <= 0) return 0;
            return 1.0 + (stars - 1) * Table.Info(weapon.rarity).bonusPerExtraStar;
        }

        public double WeaponAttackPercent(GachaWeapon weapon, int stars) => Table.Info(weapon.rarity).attackPercent * StarFactor(weapon, stars);
        public double WeaponHpPercent(GachaWeapon weapon, int stars) => Table.Info(weapon.rarity).hpPercent * StarFactor(weapon, stars);

        /// <summary>모든 소환 무기 보유 효과: 파티 공격력 +%.</summary>
        public double AttackPercent { get; private set; }
        /// <summary>모든 소환 무기 보유 효과: 파티 체력 +%.</summary>
        public double HpPercent { get; private set; }

        public double AttackMultiplier => 1.0 + AttackPercent / 100.0;
        public double HpMultiplier => 1.0 + HpPercent / 100.0;

        /// <summary>저장 데이터를 바꾼 뒤(초기화 등) 보유 효과를 다시 계산해요.</summary>
        public void RecalculateBonus()
        {
            double atk = 0, hp = 0;
            if (Table != null)
            {
                foreach (var w in Table.weapons)
                {
                    if (w == null) continue;
                    int stars = Stars(w);
                    if (stars <= 0) continue;
                    atk += WeaponAttackPercent(w, stars);
                    hp += WeaponHpPercent(w, stars);
                }
            }
            AttackPercent = atk;
            HpPercent = hp;
        }

        // ---------- 확률 공개 ----------

        /// <summary>확률 공개 화면 글자. 모두 GachaTable 숫자에서 바로 계산해요.</summary>
        public string ProbabilityText()
        {
            var t = Table;
            var r = t.rules;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>등급별 확률 (1회 소환)</b>\n");
            foreach (GachaRarity rarity in new[] { GachaRarity.SSR, GachaRarity.SR, GachaRarity.R })
            {
                int n = t.CountOf(rarity);
                float rate = t.RateOf(rarity);
                sb.Append(t.Info(rarity).label).Append("  ").Append(Pct(rate))
                  .Append("   (").Append(n).Append("종, 1종당 ").Append(Pct(n > 0 ? rate / n : 0)).Append(")\n");
            }
            sb.Append("\n<b>천장 (SSR 보장)</b>\n");
            sb.Append("· SSR 없이 ").Append(r.softPityStart).Append("번째 소환부터 SSR 확률이 소환마다 +")
              .Append(Pct(r.softPityStep)).Append("p 올라요 (")
              .Append(r.softPityStart).Append("번째 ").Append(Pct((float)(r.SsrChanceAt(r.softPityStart) * 100))).Append(", ")
              .Append(r.softPityStart + 1).Append("번째 ").Append(Pct((float)(r.SsrChanceAt(r.softPityStart + 1) * 100))).Append(" …)\n");
            sb.Append("· ").Append(r.hardPity).Append("번째 소환은 SSR 100%\n");
            sb.Append("· SSR 이 나오면 횟수는 0부터 다시 세요\n");
            sb.Append("· 천장을 포함한 실제 평균 SSR 확률: 약 ").Append(Pct((float)(r.EffectiveSsrRate() * 100))).Append("\n");
            if (r.tenPullGuaranteeSR)
            {
                sb.Append("\n<b>10회 소환</b>\n");
                sb.Append("· 앞 9개가 모두 R 이면 10번째는 SR 이상 확정\n");
                sb.Append("  (이때 SSR 확률은 그대로, R 자리는 SR 로 바뀌어요)\n");
            }
            sb.Append("\n<b>중복</b>\n");
            sb.Append("· 같은 무기를 또 얻으면 별 +1 (최대 ★").Append(t.maxStars).Append(")\n");
            sb.Append("· ★").Append(t.maxStars).Append(" 뒤에는 무기 돌파 재료로 바뀌어요 (R ")
              .Append(t.Info(GachaRarity.R).overflowMaterial).Append(" / SR ")
              .Append(t.Info(GachaRarity.SR).overflowMaterial).Append(" / SSR ")
              .Append(t.Info(GachaRarity.SSR).overflowMaterial).Append("개)");
            return sb.ToString();
        }

        static string Pct(float value) => value.ToString("0.###") + "%";

        // ---------- 개발용 ----------

        public void SetPityForTesting(int pity)
        {
            Save.gachaPity = Mathf.Clamp(pity, 0, Mathf.Max(0, Table.rules.hardPity - 1));
            game.SaveNow();
            Changed?.Invoke();
        }

        public void ResetForTesting()
        {
            Save.gachaPity = 0;
            Save.gachaTotalPulls = 0;
            Save.gachaWeapons.Clear();
            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
        }
    }
}
