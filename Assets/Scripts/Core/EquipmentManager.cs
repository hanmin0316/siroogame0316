using System;
using System.Collections.Generic;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 장비 창 규칙: 영웅별 꾸미기(의상·색감) 선택, 장비 강화, 스킬 레벨업, 그리고 그 결과로 바뀌는 능력치·전투력.
    /// 파티 공용 무기 강화(메인 화면)는 그대로 두고, 여기서 올린 % 가 그 위에 곱해져요.
    ///   영웅 공격력 = 기본 공격력 x 무기 강화 배율 x (1 + 장비·스킬 공격력 % 합 / 100)
    /// </summary>
    public class EquipmentManager
    {
        readonly GameManager game;

        /// <summary>꾸미기·장비·스킬이 바뀌면 호출 (창 갱신용)</summary>
        public event Action Changed;

        public EquipmentManager(GameManager game)
        {
            this.game = game;
        }

        public EquipmentTable Table => game.Config.equipment;
        SaveData Save => game.Save;

        // ---------- 꾸미기 ----------

        public List<LookOption> Looks(HeroData hero, LookSlot slot) => Table.LooksFor(hero.id, slot);

        static string LookKey(HeroData hero, LookSlot slot) => hero.id + "/" + slot;

        /// <summary>지금 고른 꾸미기. 고른 적이 없으면 목록의 첫 번째.</summary>
        public LookOption SelectedLook(HeroData hero, LookSlot slot)
        {
            string id = SaveData.GetString(Save.heroLooks, LookKey(hero, slot));
            LookOption first = null;
            foreach (var o in Looks(hero, slot))
            {
                if (first == null) first = o;
                if (o.id == id && IsUnlocked(o)) return o;
            }
            return first;
        }

        public bool IsUnlocked(LookOption option) => option.diamondPrice <= 0 || Save.unlockedLooks.Contains(option.id);

        /// <summary>
        /// 꾸미기를 골라요. 잠겨 있으면 다이아로 열어요 (서버 모드면 서버 지갑이 빼요).
        /// done(null) 이면 성공, 아니면 이유. 로컬이면 바로, 서버면 응답이 온 뒤에 불려요.
        /// </summary>
        public void SelectLook(HeroData hero, LookOption option, Action<string> done)
        {
            if (option == null) { done?.Invoke("선택지가 없어요"); return; }
            if (IsUnlocked(option))
            {
                Wear(hero, option);
                done?.Invoke(null);
                return;
            }
            game.Backend.Wallet.Spend("look", option.id, option.diamondPrice, error =>
            {
                if (error == null)
                {
                    if (!Save.unlockedLooks.Contains(option.id)) Save.unlockedLooks.Add(option.id);
                    Wear(hero, option);
                }
                done?.Invoke(error);
            });
        }

        void Wear(HeroData hero, LookOption option)
        {
            SaveData.SetString(Save.heroLooks, LookKey(hero, option.slot), option.id);
            Apply();
        }

        /// <summary>전투와 장비 창에 쓰는 영웅 그림 (고른 의상).</summary>
        public Sprite HeroArt(HeroData hero)
        {
            var costume = SelectedLook(hero, LookSlot.Costume);
            if (costume != null && !string.IsNullOrEmpty(costume.artPath))
            {
                var art = ArtLibrary.Costume(costume.artPath);
                if (art != null) return art;
            }
            return ArtLibrary.Hero(hero.id);
        }

        /// <summary>그림에 곱할 색 (색감 선택).</summary>
        public Color HeroTint(HeroData hero)
        {
            var color = SelectedLook(hero, LookSlot.Color);
            return color != null ? color.color : Color.white;
        }

        // ---------- 장비 ----------

        public List<EquipmentItem> Items(HeroData hero, EquipSlot slot) => Table.ItemsFor(hero.id, slot);

        public int GearLevel(EquipmentItem item) => (int)SaveData.Get(Save.gearLevels, item.id);

        public bool IsGearMax(EquipmentItem item) => GearLevel(item) >= item.maxLevel;

        /// <summary>강화할 수 없으면 이유를, 할 수 있으면 null.</summary>
        public string CheckGearUpgrade(EquipmentItem item)
        {
            if (item == null) return "장비가 없어요";
            int level = GearLevel(item);
            if (level >= item.maxLevel) return "이미 최대 강화예요";
            if (Save.gold < item.GoldCost(level)) return "골드가 부족해요";
            int mat = item.MaterialCost(level);
            if (mat > 0 && game.GetMaterial(item.materialId) < mat) return MaterialName(item.materialId) + "이 부족해요 (요일 던전·상점)";
            return null;
        }

        public bool UpgradeGear(EquipmentItem item)
        {
            string reason = CheckGearUpgrade(item);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            int level = GearLevel(item);
            Save.gold -= item.GoldCost(level);
            int mat = item.MaterialCost(level);
            if (mat > 0) SaveData.Set(Save.materials, item.materialId, game.GetMaterial(item.materialId) - mat);
            SaveData.Set(Save.gearLevels, item.id, level + 1);
            game.Quests.Report(QuestEvent.Enhance);
            game.UI.Toast(item.displayName + " +" + (level + 1) + " 강화 성공!", Theme.Gold);
            Apply();
            return true;
        }

        // ---------- 스킬 ----------

        public List<SkillData> Skills(HeroData hero) => Table.SkillsFor(hero.id);

        public int SkillLevel(SkillData skill) => (int)SaveData.Get(Save.skillLevels, skill.id);

        /// <summary>
        /// 전투에서 쓸 스킬 (스킬 칸 순서). 칸에 뽑은 스킬을 끼웠으면 그 스킬(Lv.1부터 바로),
        /// 아니면 배운 기본 스킬. 둘 다 없으면 그 칸은 빼요.
        /// </summary>
        public List<BattleSkill> BattleSkills(HeroData hero)
        {
            var list = new List<BattleSkill>();
            var skills = Skills(hero);
            for (int i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                var pulled = game.Gacha.Equipped(skill.id);
                if (pulled != null)
                    list.Add(BattleSkill.Create(pulled.id, pulled.displayName, hero.id, i, pulled.grade, Math.Max(1, game.Gacha.ItemLevel(pulled)), true));
                else if (SkillLevel(skill) > 0)
                    list.Add(BattleSkill.Create(skill.id, skill.displayName, hero.id, i, GachaGrade.Low, SkillLevel(skill), false));
            }
            return list;
        }

        public string CheckSkillUpgrade(SkillData skill)
        {
            if (skill == null) return "스킬이 없어요";
            int level = SkillLevel(skill);
            if (level >= skill.maxLevel) return "이미 최대 레벨이에요";
            if (game.GetMaterial(EquipmentTable.SkillBookId) < skill.BookCost(level)) return "스킬북이 부족해요 (금요일 던전·상점)";
            if (Save.gold < skill.GoldCost(level)) return "골드가 부족해요";
            return null;
        }

        public bool UpgradeSkill(SkillData skill)
        {
            string reason = CheckSkillUpgrade(skill);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            int level = SkillLevel(skill);
            Save.gold -= skill.GoldCost(level);
            SaveData.Set(Save.materials, EquipmentTable.SkillBookId,
                game.GetMaterial(EquipmentTable.SkillBookId) - skill.BookCost(level));
            SaveData.Set(Save.skillLevels, skill.id, level + 1);
            game.Quests.Report(QuestEvent.Enhance);
            AudioManager.Sfx(skill.id, 1f, 0f); // 스킬마다 다른 소리 (Resources/Audio/SFX/{스킬 id})
            game.UI.Toast(level == 0 ? skill.displayName + " 배웠어요!" : skill.displayName + " Lv." + (level + 1), Theme.Gold);
            Apply();
            return true;
        }

        // ---------- 능력치 ----------

        /// <summary>장비·스킬로 오른 공격력 % 합.</summary>
        public double BonusAttackPercent(HeroData hero)
        {
            double sum = 0;
            foreach (var item in Table.items)
                if (item != null && item.heroId == hero.id) sum += GearLevel(item) * item.attackPercentPerLevel;
            foreach (var skill in Table.skills)
                if (skill != null && skill.heroId == hero.id && skill.effect == SkillEffect.AttackPercent)
                    sum += SkillLevel(skill) * skill.percentPerLevel;
            return sum;
        }

        /// <summary>장비·스킬로 오른 체력 % 합.</summary>
        public double BonusHpPercent(HeroData hero)
        {
            double sum = 0;
            foreach (var item in Table.items)
                if (item != null && item.heroId == hero.id) sum += GearLevel(item) * item.hpPercentPerLevel;
            foreach (var skill in Table.skills)
                if (skill != null && skill.heroId == hero.id && skill.effect == SkillEffect.HpPercent)
                    sum += SkillLevel(skill) * skill.percentPerLevel;
            return sum;
        }

        // 소환 장비·스킬의 보유·장착 효과(GachaManager)도 그 영웅에게 곱해요
        public double AttackMultiplier(HeroData hero) => game.WeaponAttackMultiplier * (1.0 + BonusAttackPercent(hero) / 100.0) * GachaAttackMultiplier(hero) * GrowthMultiplier(hero);
        public double HpMultiplier(HeroData hero) => game.WeaponHpMultiplier * (1.0 + BonusHpPercent(hero) / 100.0) * GachaHpMultiplier(hero) * GrowthMultiplier(hero);

        // 영웅 레벨·성급 (HeroGrowthManager)도 그 영웅에게 곱해요
        double GrowthMultiplier(HeroData hero) => game.Growth != null ? game.Growth.HeroMultiplier(hero) : 1.0;

        double GachaAttackMultiplier(HeroData hero) => game.Gacha != null ? game.Gacha.AttackMultiplier(hero.id) : 1.0;
        double GachaHpMultiplier(HeroData hero) => game.Gacha != null ? game.Gacha.HpMultiplier(hero.id) : 1.0;

        public double Attack(HeroData hero) => hero.attack * AttackMultiplier(hero);
        public double MaxHp(HeroData hero) => hero.maxHp * HpMultiplier(hero);

        /// <summary>전투력 = 공격력 x 10 + 체력.</summary>
        public double Power(HeroData hero) => Math.Floor(Attack(hero) * 10 + MaxHp(hero));

        public double PartyPower()
        {
            double sum = 0;
            foreach (var hero in game.Config.party) sum += Power(hero);
            return sum;
        }

        // ---------- 공용 ----------

        public static string MaterialName(string id)
        {
            switch (id)
            {
                case "enhance_stone": return "무기 강화석";
                case "skill_book": return "스킬북";
                case "exp_potion": return "영웅 경험치 물약";
                case "star_shard": return "영웅 성급 재료";
                case "breakthrough_ore": return "무기 돌파 재료";
                default: return id;
            }
        }

        /// <summary>바뀐 내용을 전투(능력치·그림)와 저장, 화면에 반영해요.</summary>
        void Apply()
        {
            game.Battle.RefreshPartyStats();
            game.Battle.RefreshAppearance();
            game.SaveNow();
            Changed?.Invoke();
            game.NotifyChanged();
        }

        /// <summary>개발용: 꾸미기·장비·스킬을 처음 상태로.</summary>
        public void ResetForTesting()
        {
            Save.heroLooks.Clear();
            Save.unlockedLooks.Clear();
            Save.gearLevels.Clear();
            Save.skillLevels.Clear();
            Save.heroLevels.Clear();
            Save.heroStars.Clear();
            Save.weaponBreakthrough = 0;
            Apply();
        }

        /// <summary>개발용: 재료를 채워요.</summary>
        public void AddMaterialsForTesting(double amount)
        {
            game.AddMaterial(EquipmentTable.EnhanceStoneId, amount);
            game.AddMaterial(EquipmentTable.SkillBookId, amount);
            if (game.Growth != null) game.Growth.AddMaterialsForTesting(amount);
            Changed?.Invoke();
        }
    }
}
