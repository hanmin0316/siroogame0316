using System;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 영웅 성장: 영웅 레벨업(경험치 물약 + 골드), 성급(성급 재료), 파티 무기 돌파(돌파 재료).
    /// 요일 던전(월·수·목)과 상점·레이드에서 모은 재료를 여기서 써요.
    /// 영웅별 값은 영웅 id 로 저장해서, 나중에 영웅 소환으로 영웅이 늘어나도 그대로 써요.
    /// </summary>
    public class HeroGrowthManager
    {
        readonly GameManager game;

        /// <summary>레벨·별·돌파가 바뀌면 호출 (창 갱신용)</summary>
        public event Action Changed;

        public HeroGrowthManager(GameManager game)
        {
            this.game = game;
        }

        public HeroGrowthTable Table => game.Config.heroGrowth;
        SaveData Save => game.Save;

        // ---------- 영웅 레벨 ----------

        public int Level(HeroData hero) => Mathf.Max(1, (int)SaveData.Get(Save.heroLevels, hero.id));
        public int LevelCap(HeroData hero) => Table.LevelCap(Stars(hero));
        public bool IsMaxLevel(HeroData hero) => Level(hero) >= Table.maxLevel;

        /// <summary>레벨업할 수 없으면 이유를, 할 수 있으면 null.</summary>
        public string CheckLevelUp(HeroData hero)
        {
            if (hero == null) return "영웅이 없어요";
            int level = Level(hero);
            if (level >= Table.maxLevel) return "이미 최고 레벨이에요";
            if (level >= LevelCap(hero)) return "별을 올리면 Lv." + Table.LevelCap(Stars(hero) + 1) + " 까지 올릴 수 있어요";
            if (game.GetMaterial(HeroGrowthTable.ExpPotionId) < Table.PotionCost(level)) return "경험치 물약이 부족해요 (월요일 던전·상점)";
            if (Save.gold < Table.GoldCost(level)) return "골드가 부족해요";
            return null;
        }

        /// <summary>최대 times 번 레벨업해요. 실제로 오른 레벨 수를 돌려줘요.</summary>
        public int LevelUp(HeroData hero, int times = 1)
        {
            string reason = CheckLevelUp(hero);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return 0;
            }
            int done = 0;
            while (done < times && CheckLevelUp(hero) == null)
            {
                int level = Level(hero);
                Save.gold -= Table.GoldCost(level);
                Spend(HeroGrowthTable.ExpPotionId, Table.PotionCost(level));
                SaveData.Set(Save.heroLevels, hero.id, level + 1);
                done++;
            }
            game.UI.Toast(hero.displayName + " Lv." + Level(hero) + (done > 1 ? "  (+" + done + ")" : ""), Theme.Gold);
            Apply();
            return done;
        }

        // ---------- 성급 ----------

        public int Stars(HeroData hero) => Mathf.Clamp((int)SaveData.Get(Save.heroStars, hero.id), 0, Table.MaxStars);
        public bool IsMaxStars(HeroData hero) => Stars(hero) >= Table.MaxStars;

        public string CheckStarUp(HeroData hero)
        {
            if (hero == null) return "영웅이 없어요";
            int stars = Stars(hero);
            if (stars >= Table.MaxStars) return "이미 최고 성급이에요";
            if (game.GetMaterial(HeroGrowthTable.StarShardId) < Table.StarCost(stars)) return "성급 재료가 부족해요 (수요일 던전·상점)";
            return null;
        }

        public bool StarUp(HeroData hero)
        {
            string reason = CheckStarUp(hero);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            int stars = Stars(hero);
            Spend(HeroGrowthTable.StarShardId, Table.StarCost(stars));
            SaveData.Set(Save.heroStars, hero.id, stars + 1);
            game.UI.Toast(hero.displayName + " " + StarText(stars + 1, Table.MaxStars) + " 승급!", Theme.Gold);
            Apply();
            return true;
        }

        // ---------- 무기 돌파 (파티 공용) ----------

        public int Breakthrough => Mathf.Clamp(Save.weaponBreakthrough, 0, Table.maxBreakthrough);
        public bool IsMaxBreakthrough => Breakthrough >= Table.maxBreakthrough;

        /// <summary>돌파로 늘어난 무기 최대 강화 단계.</summary>
        public int ExtraWeaponLevels => Breakthrough * Table.weaponCapPerStep;

        public string CheckBreakthrough()
        {
            if (IsMaxBreakthrough) return "이미 최고 돌파예요";
            int next = Breakthrough + 1;
            int need = Table.BreakthroughWeaponLevel(next);
            if (Save.weaponLevel < need) return "무기를 +" + need + " 까지 강화하면 돌파할 수 있어요";
            if (game.GetMaterial(HeroGrowthTable.BreakthroughOreId) < Table.BreakthroughOreCost(next)) return "무기 돌파 재료가 부족해요 (목요일 던전·레이드·상점)";
            return null;
        }

        public bool DoBreakthrough()
        {
            string reason = CheckBreakthrough();
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            int next = Breakthrough + 1;
            Spend(HeroGrowthTable.BreakthroughOreId, Table.BreakthroughOreCost(next));
            Save.weaponBreakthrough = next;
            string capText = Table.weaponCapPerStep > 0 ? "  최대 강화 +" + game.WeaponMaxLevel : "";
            game.UI.Toast("무기 " + next + "단계 돌파!" + capText, Theme.Gold);
            Apply();
            return true;
        }

        // ---------- 능력치 ----------

        /// <summary>그 영웅의 레벨·별 배율 (공격력·체력에 똑같이 곱해요).</summary>
        public double HeroMultiplier(HeroData hero) => Table.LevelMultiplier(Level(hero)) * Table.StarMultiplier(Stars(hero));

        /// <summary>무기 돌파 배율 (파티 전체).</summary>
        public double BreakthroughMultiplier => Table.BreakthroughMultiplier(Breakthrough);

        public static string StarText(int stars, int max)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < stars ? "★" : "☆");
            return sb.ToString();
        }

        // ---------- 공용 ----------

        void Spend(string materialId, double amount)
        {
            if (amount <= 0) return;
            SaveData.Set(Save.materials, materialId, Math.Max(0, game.GetMaterial(materialId) - amount));
        }

        void Apply()
        {
            game.Battle.RefreshPartyStats();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
        }

        /// <summary>개발용: 성장 재료를 채워요.</summary>
        public void AddMaterialsForTesting(double amount)
        {
            game.AddMaterial(HeroGrowthTable.ExpPotionId, amount);
            game.AddMaterial(HeroGrowthTable.StarShardId, amount);
            game.AddMaterial(HeroGrowthTable.BreakthroughOreId, amount);
            Changed?.Invoke();
        }
    }
}
