using System;
using System.Collections.Generic;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>소환 한 번의 결과.</summary>
    public class GachaPull
    {
        public GachaItem item;
        public GachaGrade grade;
        public bool isNew;          // 처음 얻은 아이템
        public int stars;           // 뽑은 뒤 별 개수
        public int overflow;        // 별이 다 차서 대신 받은 재료 개수 (0 이면 없음)
    }

    /// <summary>
    /// 소환 규칙 (장비 소환, 스킬 소환): 다이아 차감, 소환 레벨, 레벨별 확률·천장(GachaRules), 도감(별), 장착, 효과.
    ///   아이템은 직업(영웅)마다 따로예요. 효과는 그 영웅에게만 붙어요.
    ///   보유 효과 = 가진 아이템마다 ★1 효과 x (1 + (별-1) x 별 보너스)
    ///   장착 효과 = 장비 창 칸에 골라 낀 아이템만, 같은 식으로 (뽑아도 자동으로 끼지 않아요)
    ///               스킬은 뽑으면 Lv.1, 골드 + 스킬북으로 레벨업 → 장착 효과 x (1 + (레벨-1) x 0.2)
    ///   세트 효과 = 같은 직업·같은 등급 장비(시트 한 줄)를 여러 개 끼우면 (2·3·4·5세트)
    ///   영웅 공격력 = 기본 x 무기 강화 배율 x (1 + 장비 창 강화·스킬 레벨 %) x (1 + 소환 보유·장착 효과 %)
    /// 확률은 IGachaService 가 굴려요: 로컬(폰 안) 또는 서버(UGS Cloud Code gacha-summon, 천장·기록을 서버가 관리).
    /// 서버 소환이면 다이아도 서버 지갑에서 빠져요 (폰 저장의 다이아를 고쳐도 소용없어요).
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
            foreach (var t in Banners)
            {
                string problem = t.rules.Validate();
                if (problem != null) Debug.LogWarning(t.bannerName + ": " + problem);
            }
            RecalculateBonus();
        }

        SaveData Save => game.Save;

        /// <summary>소환 종류 (장비, 스킬) 순서대로.</summary>
        public List<GachaTable> Banners
        {
            get
            {
                var list = new List<GachaTable>();
                if (game.Config.gachaEquipment != null) list.Add(game.Config.gachaEquipment);
                if (game.Config.gachaSkill != null) list.Add(game.Config.gachaSkill);
                return list;
            }
        }

        // ---------- 소환 레벨 / 천장 ----------

        public long TotalPulls(GachaTable t) => (long)SaveData.Get(Save.gachaPulls, t.id);
        public int Pity(GachaTable t) => (int)SaveData.Get(Save.gachaPity, t.id);

        public int Level(GachaTable t) => t.rules.LevelFor(TotalPulls(t));
        public bool IsMaxLevel(GachaTable t) => Level(t) >= t.rules.MaxLevel;

        /// <summary>다음 레벨까지 남은 소환 횟수. 최고 레벨이면 0.</summary>
        public long PullsToNextLevel(GachaTable t)
        {
            long next = t.rules.PullsForNextLevel(TotalPulls(t));
            return next < 0 ? 0 : next - TotalPulls(t);
        }

        /// <summary>지금 레벨 안에서 얼마나 찼는지 (0~1, 게이지용).</summary>
        public float LevelProgress(GachaTable t)
        {
            long total = TotalPulls(t);
            long next = t.rules.PullsForNextLevel(total);
            if (next < 0) return 1f;
            long from = t.rules.levels[Level(t) - 1].pullsToReach;
            return Mathf.Clamp01((total - from) / (float)Mathf.Max(1, next - from));
        }

        /// <summary>신화 확정까지 남은 횟수 (이번 소환 포함). 천장이 없으면 -1.</summary>
        public int PullsUntilMyth(GachaTable t) => t.rules.mythPity > 0 ? Mathf.Max(1, t.rules.mythPity - Pity(t)) : -1;

        public long Cost(GachaTable t, int count) => count >= 10 ? t.tenCost : t.singleCost * count;

        // ---------- 소환 ----------

        /// <summary>소환할 수 없으면 이유를, 할 수 있으면 null.</summary>
        public string CheckSummon(GachaTable t, int count)
        {
            if (t == null || !t.IsValid()) return "소환 데이터가 없어요";
            long cost = Cost(t, count);
            if (Save.diamonds < cost) return "다이아가 부족해요 (" + NumberFormat.Short(cost) + "개 필요)";
            return null;
        }

        /// <summary>서버 응답을 기다리는 중인지 (그동안 소환 버튼을 막아요).</summary>
        public bool IsSummoning { get; private set; }

        /// <summary>
        /// count 번 소환해요 (1 또는 10). 결과는 done 으로 와요 (서버 소환이면 응답이 온 뒤).
        /// 못 하면 done(null) 과 함께 토스트로 이유를 보여 줘요.
        /// 확률은 <see cref="IGachaService"/> (폰 또는 서버) 가 굴리고, 여기서는 결과를 다이아·도감에 반영만 해요.
        /// 다이아는 결과를 받은 뒤에 빼요 (서버 연결이 실패해도 다이아가 사라지지 않게).
        /// </summary>
        public void Summon(GachaTable t, int count, Action<List<GachaPull>> done)
        {
            if (IsSummoning) { done?.Invoke(null); return; }
            string reason = CheckSummon(t, count);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                done?.Invoke(null);
                return;
            }

            IsSummoning = true;
            int levelBefore = Level(t);
            game.Backend.Gacha.Roll(t, count, TotalPulls(t), Pity(t), roll =>
            {
                IsSummoning = false;
                if (roll == null || !roll.ok)
                {
                    game.UI.Toast(roll != null && !string.IsNullOrEmpty(roll.error) ? roll.error : "소환에 실패했어요", new Color(1f, 0.6f, 0.6f));
                    done?.Invoke(null);
                    return;
                }
                // 응답을 기다리는 사이 다이아를 다른 데 썼을 수 있어요 (서버 소환은 서버가 이미 확인했어요)
                long cost = Cost(t, count);
                if (roll.diamondsAfter < 0 && Save.diamonds < cost)
                {
                    game.UI.Toast("다이아가 부족해요 (" + NumberFormat.Short(cost) + "개 필요)", new Color(1f, 0.6f, 0.6f));
                    done?.Invoke(null);
                    return;
                }

                if (roll.diamondsAfter >= 0) game.Backend.Wallet.ApplyServerBalance(roll.diamondsAfter); // 서버 지갑이 이미 뺐어요
                else Save.diamonds -= cost;
                SaveData.Set(Save.gachaPity, t.id, roll.pityAfter);
                SaveData.Set(Save.gachaPulls, t.id, roll.pullsAfter);

                var results = new List<GachaPull>();
                for (int i = 0; i < roll.grades.Count; i++)
                    results.Add(Grant(t, roll.grades[i], i < roll.itemIds.Count ? roll.itemIds[i] : null));
                game.Quests.Report(QuestEvent.Summon, count);

                RecalculateBonus();
                game.Battle.RefreshPartyStats();
                game.SaveNow();
                Changed?.Invoke();
                game.NotifyChanged();

                int levelAfter = Level(t);
                if (levelAfter > levelBefore)
                    game.UI.Toast(t.bannerName + " 레벨 " + levelAfter + " 달성! 좋은 등급이 더 잘 나와요", Theme.StarYellow);
                done?.Invoke(results);
            });
        }

        /// <summary>뽑힌 아이템을 도감에 넣어요. itemId 가 없거나 이 등급에 없는 id 면 등급 안에서 고르게 하나 골라요.</summary>
        GachaPull Grant(GachaTable t, GachaGrade grade, string itemId)
        {
            var pool = t.ItemsOf(grade);
            GachaItem item = null;
            if (!string.IsNullOrEmpty(itemId))
                foreach (var candidate in pool)
                    if (candidate.id == itemId) { item = candidate; break; }
            if (item == null)
            {
                if (!string.IsNullOrEmpty(itemId)) Debug.LogWarning("[Gacha] 서버가 보낸 아이템 " + itemId + " 이(가) 게임 소환표에 없어요. 서버 소환표를 다시 올려 주세요.");
                item = pool[random.Next(pool.Count)];
            }
            int stars = Stars(item);
            var pull = new GachaPull { item = item, grade = grade, isNew = stars == 0 };

            if (stars < t.maxStars)
            {
                stars++;
                SaveData.Set(Save.gachaItems, item.id, stars);
            }
            else
            {
                pull.overflow = t.Info(grade).overflowMaterial;
                if (pull.overflow > 0) game.AddMaterial(t.overflowMaterialId, pull.overflow);
            }
            pull.stars = stars;
            return pull;
        }

        // ---------- 도감 / 보유 효과 ----------

        public int Stars(GachaItem item) => item == null ? 0 : (int)SaveData.Get(Save.gachaItems, item.id);

        public int OwnedCount(GachaTable t)
        {
            int n = 0;
            foreach (var w in t.items) if (Stars(w) > 0) n++;
            return n;
        }

        static double StarFactor(GachaGradeInfo info, int stars) => stars <= 0 ? 0 : 1.0 + (stars - 1) * info.bonusPerExtraStar;

        /// <summary>아이템이 들어 있는 소환 (장비 소환 또는 스킬 소환).</summary>
        public GachaTable TableOf(GachaItem item)
        {
            foreach (var t in Banners) if (t.items.Contains(item)) return t;
            return null;
        }

        public GachaItem FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            foreach (var t in Banners)
            {
                var item = t.Item(itemId);
                if (item != null) return item;
            }
            return null;
        }

        public double OwnedAttackPercent(GachaTable t, GachaItem item, int stars) { var i = t.Info(item.grade); return i.attackPercent * StarFactor(i, stars); }
        public double OwnedHpPercent(GachaTable t, GachaItem item, int stars) { var i = t.Info(item.grade); return i.hpPercent * StarFactor(i, stars); }
        /// <summary>장착 효과 (별 + 레벨 반영).</summary>
        public double EquipAttackPercent(GachaTable t, GachaItem item, int stars) { var i = t.Info(item.grade); return i.equipAttackPercent * StarFactor(i, stars) * LevelFactor(t, item); }
        public double EquipHpPercent(GachaTable t, GachaItem item, int stars) { var i = t.Info(item.grade); return i.equipHpPercent * StarFactor(i, stars) * LevelFactor(t, item); }

        // ---------- 레벨 (스킬 소환): 뽑으면 Lv.1, 골드 + 스킬북으로 올려요 ----------

        /// <summary>레벨이 있는 소환인지 (스킬 소환).</summary>
        public static bool HasLevels(GachaTable t) => t != null && t.maxItemLevel > 0;

        /// <summary>아이템 레벨. 없는 아이템은 0, 가진 아이템은 최소 Lv.1. 레벨이 없는 소환이면 0.</summary>
        public int ItemLevel(GachaItem item)
        {
            var t = TableOf(item);
            if (!HasLevels(t) || Stars(item) <= 0) return 0;
            return Mathf.Clamp((int)SaveData.Get(Save.gachaLevels, item.id), 1, t.maxItemLevel);
        }

        /// <summary>장착 효과 배율: Lv.1 = 1, 한 레벨마다 + bonusPerItemLevel.</summary>
        public double LevelFactor(GachaTable t, GachaItem item)
        {
            if (!HasLevels(t)) return 1.0;
            int level = ItemLevel(item);
            return level <= 1 ? 1.0 : 1.0 + (level - 1) * t.bonusPerItemLevel;
        }

        /// <summary>다음 레벨로 올리는 데 드는 재료(스킬북) 개수.</summary>
        public int LevelUpBooks(GachaItem item)
        {
            var t = TableOf(item);
            return t == null ? 0 : t.Info(item.grade).levelBooks * Mathf.Max(1, ItemLevel(item));
        }

        /// <summary>다음 레벨로 올리는 데 드는 골드.</summary>
        public double LevelUpGold(GachaItem item)
        {
            var t = TableOf(item);
            return t == null ? 0 : Math.Round(t.Info(item.grade).levelGold * Math.Pow(1.6, Mathf.Max(1, ItemLevel(item)) - 1));
        }

        /// <summary>레벨업할 수 없으면 이유를, 할 수 있으면 null.</summary>
        public string CheckLevelUp(GachaItem item)
        {
            var t = TableOf(item);
            if (item == null || !HasLevels(t)) return "레벨을 올릴 수 없어요";
            if (Stars(item) <= 0) return "아직 없는 " + Josa(t.itemWord, "이에요", "예요");
            if (ItemLevel(item) >= t.maxItemLevel) return "이미 최대 레벨이에요";
            if (game.GetMaterial(t.levelMaterialId) < LevelUpBooks(item))
                return Josa(EquipmentManager.MaterialName(t.levelMaterialId), "이", "가") + " 부족해요 (금요일 던전·상점)";
            if (Save.gold < LevelUpGold(item)) return "골드가 부족해요";
            return null;
        }

        /// <summary>골드 + 스킬북을 써서 레벨 +1. 못 하면 토스트로 이유를 보여 주고 false.</summary>
        public bool LevelUp(GachaItem item)
        {
            string reason = CheckLevelUp(item);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            var t = TableOf(item);
            int level = ItemLevel(item);
            Save.gold -= LevelUpGold(item);
            SaveData.Set(Save.materials, t.levelMaterialId, game.GetMaterial(t.levelMaterialId) - LevelUpBooks(item));
            SaveData.Set(Save.gachaLevels, item.id, level + 1);
            game.Quests.Report(QuestEvent.Enhance);
            AudioManager.Sfx("heal_cast", 0.8f, 0f);
            game.UI.Toast(item.displayName + " Lv." + (level + 1), Theme.Gold);

            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
            return true;
        }

        // ---------- 세트 (장비 소환): 같은 직업·같은 등급 줄을 여러 개 끼우면 ----------

        /// <summary>그 세트 장비를 그 영웅 장비 창에 몇 개 끼웠는지.</summary>
        public int SetPiecesEquipped(GachaTable t, GachaSet set)
        {
            if (t == null || set == null) return 0;
            var seen = new HashSet<string>();
            foreach (var pair in Save.gachaEquipped)
            {
                var item = Equipped(pair.key);
                if (item == null || !t.items.Contains(item)) continue;
                if (item.heroId == set.heroId && item.grade == set.grade) seen.Add(item.id);
            }
            return seen.Count;
        }

        /// <summary>그 세트에 속한 장비 개수 (최대로 모을 수 있는 수).</summary>
        public static int SetSize(GachaTable t, GachaSet set) => set == null ? 0 : t.ItemsOf(set.heroId, set.grade).Count;

        /// <summary>세트를 pieces 개 끼웠을 때 붙는 효과 합 (켜진 단계 모두 더해요).</summary>
        public static void SetBonus(GachaTable t, GachaSet set, int pieces, out double attack, out double hp)
        {
            attack = 0; hp = 0;
            if (t == null || set == null || t.setTiers == null) return;
            float mult = t.Info(set.grade).setMultiplier;
            foreach (var tier in t.setTiers)
            {
                if (tier == null || pieces < tier.pieces) continue;
                attack += tier.attackPercent * mult;
                hp += tier.hpPercent * mult;
            }
        }

        /// <summary>세트 단계 설명 한 줄씩 (켜졌으면 앞에 ✔). 예: "2세트 공격력 +24%".</summary>
        public static List<string> SetTierLines(GachaTable t, GachaSet set, int pieces)
        {
            var lines = new List<string>();
            if (t == null || set == null || t.setTiers == null) return lines;
            float mult = t.Info(set.grade).setMultiplier;
            int size = SetSize(t, set);
            foreach (var tier in t.setTiers)
            {
                if (tier == null || tier.pieces > size) continue; // 모을 수 없는 단계는 숨겨요
                var sb = new System.Text.StringBuilder();
                sb.Append(pieces >= tier.pieces ? "✔ " : "· ").Append(tier.pieces).Append("세트");
                if (tier.attackPercent > 0) sb.Append(" 공격력 +").Append(Pct(tier.attackPercent * mult));
                if (tier.hpPercent > 0) sb.Append(" 체력 +").Append(Pct(tier.hpPercent * mult));
                lines.Add(sb.ToString());
            }
            return lines;
        }

        /// <summary>그 영웅에게 켜진 세트들 (끼운 개수가 가장 작은 단계 이상인 것).</summary>
        public List<GachaSet> ActiveSets(string heroId)
        {
            var list = new List<GachaSet>();
            var t = game.Config.gachaEquipment;
            if (t == null || t.sets == null || t.setTiers == null) return list;
            int min = int.MaxValue;
            foreach (var tier in t.setTiers) if (tier != null) min = Mathf.Min(min, tier.pieces);
            foreach (var set in t.sets)
                if (set != null && set.heroId == heroId && SetPiecesEquipped(t, set) >= min) list.Add(set);
            return list;
        }

        readonly Dictionary<string, double> heroAttack = new Dictionary<string, double>();
        readonly Dictionary<string, double> heroHp = new Dictionary<string, double>();

        /// <summary>그 영웅이 소환 장비·스킬로 받는 공격력 +% (보유 효과 + 장착 효과).</summary>
        public double AttackPercent(string heroId) => heroAttack.TryGetValue(heroId, out var v) ? v : 0;
        /// <summary>그 영웅이 소환 장비·스킬로 받는 체력 +%.</summary>
        public double HpPercent(string heroId) => heroHp.TryGetValue(heroId, out var v) ? v : 0;

        public double AttackMultiplier(string heroId) => 1.0 + AttackPercent(heroId) / 100.0;
        public double HpMultiplier(string heroId) => 1.0 + HpPercent(heroId) / 100.0;

        /// <summary>그 영웅의 보유 효과만 (도감 표시용).</summary>
        public void OwnedBonus(string heroId, out double attack, out double hp)
        {
            attack = 0; hp = 0;
            foreach (var t in Banners)
                foreach (var w in t.items)
                {
                    if (w == null || w.heroId != heroId) continue;
                    int stars = Stars(w);
                    if (stars <= 0) continue;
                    attack += OwnedAttackPercent(t, w, stars);
                    hp += OwnedHpPercent(t, w, stars);
                }
        }

        /// <summary>저장 데이터를 바꾼 뒤(소환, 장착, 초기화) 영웅별 효과를 다시 계산해요.</summary>
        public void RecalculateBonus()
        {
            heroAttack.Clear();
            heroHp.Clear();
            foreach (var t in Banners)
                foreach (var w in t.items)
                {
                    if (w == null) continue;
                    int stars = Stars(w);
                    if (stars <= 0) continue;
                    Add(w.heroId, OwnedAttackPercent(t, w, stars), OwnedHpPercent(t, w, stars));
                }
            foreach (var pair in Save.gachaEquipped)
            {
                var item = Equipped(pair.key);
                if (item == null) continue;
                int stars = Stars(item);
                var t = TableOf(item);
                Add(item.heroId, EquipAttackPercent(t, item, stars), EquipHpPercent(t, item, stars));
            }
            var eqTable = game.Config.gachaEquipment;
            if (eqTable != null && eqTable.sets != null)
                foreach (var set in eqTable.sets)
                {
                    if (set == null) continue;
                    SetBonus(eqTable, set, SetPiecesEquipped(eqTable, set), out double atk, out double hp);
                    if (atk > 0 || hp > 0) Add(set.heroId, atk, hp);
                }
        }

        void Add(string heroId, double atk, double hp)
        {
            heroAttack[heroId] = AttackPercent(heroId) + atk;
            heroHp[heroId] = HpPercent(heroId) + hp;
        }

        // ---------- 장착 (장비 창 칸) ----------

        /// <summary>
        /// 장비 창 칸(무기 1·2, 장비 1·2, 스킬 1·2)에 장착한 소환 아이템. 없으면 null.
        /// 칸 id 는 장비 창 데이터의 id (knight_weapon1, knight_skill2 …).
        /// </summary>
        public GachaItem Equipped(string slotId)
        {
            var item = FindItem(SaveData.GetString(Save.gachaEquipped, slotId));
            // 종류가 안 맞으면(칸 종류가 바뀌기 전에 낀 것) 안 낀 걸로 봐요
            return item != null && Stars(item) > 0 && Fits(SlotType(slotId), item) ? item : null;
        }

        /// <summary>장비 창 칸이 받는 소환 장비 종류 (장비 창 데이터에서). 모르는 칸이면 Any.</summary>
        public GachaEquipType SlotType(string slotId)
        {
            var table = game.Config.equipment;
            if (table != null)
                foreach (var item in table.items) if (item != null && item.id == slotId) return item.acceptType;
            return GachaEquipType.Any;
        }

        /// <summary>그 칸에 장착할 수 있는 소환 (장비 칸이면 장비 소환, 스킬 칸이면 스킬 소환).</summary>
        public GachaTable TableForSlot(bool skillSlot) => skillSlot ? game.Config.gachaSkill : game.Config.gachaEquipment;

        /// <summary>장비 칸이 받는 종류에 맞는지 (Any 칸은 아무 장비나, 종류가 없는 아이템은 아무 칸에나).</summary>
        public static bool Fits(GachaEquipType slotType, GachaItem item)
        {
            return slotType == GachaEquipType.Any || item.equipType == GachaEquipType.Any || item.equipType == slotType;
        }

        /// <summary>그 영웅이 가진 소환 아이템 중 그 칸 종류에 맞는 것 (등급 높은 순).</summary>
        public List<GachaItem> OwnedItems(GachaTable t, string heroId, GachaEquipType slotType = GachaEquipType.Any)
        {
            var list = new List<GachaItem>();
            if (t == null) return list;
            foreach (var w in t.items) if (w != null && w.heroId == heroId && Stars(w) > 0 && Fits(slotType, w)) list.Add(w);
            list.Sort((a, b) => b.grade != a.grade ? b.grade.CompareTo(a.grade) : Stars(b).CompareTo(Stars(a)));
            return list;
        }

        /// <summary>그 아이템이 장착된 칸 id. 없으면 null.</summary>
        public string SlotOf(GachaItem item)
        {
            if (item == null) return null;
            foreach (var pair in Save.gachaEquipped) if (pair.value == item.id) return pair.key;
            return null;
        }

        /// <summary>칸에 아이템을 장착해요 (null 이면 해제). 다른 칸에 있던 같은 아이템은 옮겨 와요. 실패하면 이유를, 성공하면 null.</summary>
        public string Equip(string slotId, string heroId, bool skillSlot, GachaEquipType slotType, GachaItem item)
        {
            if (item != null)
            {
                var t = TableForSlot(skillSlot);
                if (t == null || !t.items.Contains(item)) return skillSlot ? "스킬 칸에는 스킬만 끼울 수 있어요" : "장비 칸에는 장비만 끼울 수 있어요";
                if (!skillSlot && !Fits(slotType, item)) return GachaEquipTypes.Name(slotType) + " 칸에는 " + GachaEquipTypes.Name(slotType) + "만 끼울 수 있어요";
                if (item.heroId != heroId) return "다른 직업의 " + Josa(t.itemWord, "이에요", "예요");
                if (Stars(item) <= 0) return "아직 없는 " + Josa(t.itemWord, "이에요", "예요");
                string old = SlotOf(item);
                if (old != null && old != slotId) SaveData.SetString(Save.gachaEquipped, old, "");
            }
            SaveData.SetString(Save.gachaEquipped, slotId, item != null ? item.id : "");
            Save.gachaEquipped.RemoveAll(p => string.IsNullOrEmpty(p.value));

            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
            return null;
        }

        // ---------- 확률 공개 ----------

        /// <summary>확률 표 아래에 붙는 규칙 설명. 모두 GachaTable 숫자에서 바로 계산해요.</summary>
        public string RulesText(GachaTable t)
        {
            var r = t.rules;
            var sb = new System.Text.StringBuilder();
            sb.Append("· 같은 등급 안의 ").Append(Josa(t.itemWord, "은", "는")).Append(" 모두 같은 확률이에요 (");
            for (int g = GachaRules.GradeCount - 1; g >= 0; g--)
            {
                sb.Append(t.Info((GachaGrade)g).label).Append(' ').Append(t.CountOf((GachaGrade)g)).Append("종");
                if (g > 0) sb.Append(", ");
            }
            sb.Append(")\n");
            sb.Append("· 1종당 확률 = 등급 확률 ÷ 그 등급 종류 수\n");
            for (int g = GachaRules.GradeCount - 1; g >= 1; g--)
            {
                int from = FirstLevelWith(r, (GachaGrade)g);
                if (from > 1) sb.Append("· ").Append(Josa(t.Info((GachaGrade)g).label, "은", "는")).Append(" 소환 Lv.").Append(from).Append("부터 나와요\n");
            }
            sb.Append("· 소환 1회마다 레벨 경험치 +1. 10회 소환 중 레벨이 오르면 다음 소환부터 새 확률\n");
            if (r.mythPity > 0)
            {
                int lv = Level(t);
                sb.Append("· 신화 천장: 신화 없이 ").Append(r.mythPity).Append("번째 소환은 신화 확정 (나오면 0부터 다시)\n");
                sb.Append("  천장 포함 신화 실제 확률 (지금 Lv.").Append(lv).Append("): 약 ")
                  .Append(Pct((float)(r.EffectiveMythRate(lv) * 100))).Append('\n');
            }
            if (r.tenPullGuaranteeHigh)
                sb.Append("· 10회 소환: 앞 9개가 모두 상급 미만이면 10번째는 상급 이상 확정\n");
            sb.Append("· 같은 ").Append(Josa(t.itemWord, "을", "를")).Append(" 또 얻으면 별 +1 (최대 ★").Append(t.maxStars).Append("), 그 뒤에는 ")
              .Append(Josa(EquipmentManager.MaterialName(t.overflowMaterialId), "으로", "로")).Append(" 바뀌어요");
            return sb.ToString();
        }

        /// <summary>그 등급이 처음 나오는 소환 레벨 (확률이 0 보다 큰 첫 레벨). 끝까지 없으면 MaxLevel + 1.</summary>
        public static int FirstLevelWith(GachaRules r, GachaGrade grade)
        {
            for (int lv = 1; lv <= r.MaxLevel; lv++) if (r.Rate(lv, grade) > 0f) return lv;
            return r.MaxLevel + 1;
        }

        /// <summary>받침이 있으면 withFinal, 없으면 without 을 붙여요 (예: 스킬은 / 장비는). 'ㄹ' 받침 + 으로 는 '로'.</summary>
        public static string Josa(string word, string withFinal, string without)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            if (last < 0xAC00 || last > 0xD7A3) return word + without;
            int final = (last - 0xAC00) % 28;
            bool hasFinal = final != 0 && !(withFinal == "으로" && final == 8);
            return word + (hasFinal ? withFinal : without);
        }

        public static string Pct(float value) => value.ToString("0.##") + "%";

        // ---------- 개발용 ----------

        public void SetPityForTesting(GachaTable t, int pity)
        {
            SaveData.Set(Save.gachaPity, t.id, Mathf.Clamp(pity, 0, Mathf.Max(0, t.rules.mythPity - 1)));
            game.SaveNow();
            Changed?.Invoke();
        }

        public void SetLevelForTesting(GachaTable t, int level)
        {
            level = Mathf.Clamp(level, 1, t.rules.MaxLevel);
            SaveData.Set(Save.gachaPulls, t.id, t.rules.levels[level - 1].pullsToReach);
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 아직 없는 장비·스킬을 모두 ★1 로 받아요 (장착 시험용).</summary>
        public void GrantAllForTesting()
        {
            foreach (var t in Banners)
                foreach (var w in t.items)
                    if (w != null && Stars(w) <= 0) SaveData.Set(Save.gachaItems, w.id, 1);
            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
        }

        public void ResetForTesting()
        {
            Save.gachaPulls.Clear();
            Save.gachaPity.Clear();
            Save.gachaItems.Clear();
            Save.gachaEquipped.Clear();
            Save.gachaLevels.Clear();
            RecalculateBonus();
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
        }
    }
}
