using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 소환 장비 종류. 장비 창 칸마다 받는 종류가 정해져 있어요 (투구 칸에는 투구만).
    /// Any 는 칸 쪽에서 "아무 장비나" 라는 뜻이에요 (예전에 만든 데이터 에셋과 호환).
    /// </summary>
    public enum GachaEquipType { Any = 0, Weapon, Offhand, Helmet, Armor, Gloves, Boots, Accessory }

    public static class GachaEquipTypes
    {
        public static string Name(GachaEquipType type)
        {
            switch (type)
            {
                case GachaEquipType.Weapon: return "무기";
                case GachaEquipType.Offhand: return "보조";
                case GachaEquipType.Helmet: return "투구";
                case GachaEquipType.Armor: return "갑옷";
                case GachaEquipType.Gloves: return "장갑";
                case GachaEquipType.Boots: return "신발";
                case GachaEquipType.Accessory: return "장신구";
                default: return "장비";
            }
        }
    }

    /// <summary>
    /// 소환으로 얻는 직업별 아이템(장비 또는 스킬) 하나. 가지고만 있어도 그 직업 영웅이 강해져요 (보유 효과).
    /// 같은 아이템을 또 뽑으면 별(★)이 올라 보유 효과가 커지고, 별이 다 차면 재료로 바뀌어요.
    /// 그림: Resources/Art/Icons/{id}.png 가 있으면 그걸, 없으면 {iconId}.png 를 써요.
    /// </summary>
    [Serializable]
    public class GachaItem
    {
        [Tooltip("저장 데이터에 쓰는 id. 다른 아이템과 겹치지 않게")]
        public string id = "gi_item";
        [Tooltip("이 아이템의 직업 (영웅 id: knight, mage, archer, priest). 보유 효과는 그 영웅에게만 붙어요")]
        public string heroId = "knight";
        public string displayName = "아이템";
        public GachaGrade grade = GachaGrade.Low;
        [Tooltip("장비 종류 (장비 소환만). 장비 창에서 이 종류를 받는 칸에만 낄 수 있어요")]
        public GachaEquipType equipType = GachaEquipType.Any;
        [Tooltip("이 아이템 전용 그림이 없을 때 빌려 쓸 아이콘 이름 (Art/Icons)")]
        public string iconId = "";
        [Tooltip("아이콘 그림도 없을 때 쓰는 동그라미 색")]
        public Color iconColor = Color.white;
        public string description = "";
    }

    /// <summary>등급 하나의 이름·색·보유 효과·중복 처리.</summary>
    [Serializable]
    public class GachaGradeInfo
    {
        public GachaGrade grade = GachaGrade.Low;
        public string label = "하급";
        public Color color = Color.gray;
        [Tooltip("★1 일 때 그 직업 영웅 공격력 +%")]
        public float attackPercent = 1f;
        [Tooltip("★1 일 때 그 직업 영웅 체력 +%")]
        public float hpPercent = 0.5f;
        [Tooltip("★1 일 때 장착하면 그 직업 영웅 공격력 +% (보유 효과에 더해져요)")]
        public float equipAttackPercent = 5f;
        [Tooltip("★1 일 때 장착하면 그 직업 영웅 체력 +%")]
        public float equipHpPercent = 5f;
        [Tooltip("별이 하나 오를 때마다 보유 효과가 ★1 효과의 몇 배만큼 더 커지는지 (0.5 = 50%)")]
        public float bonusPerExtraStar = 0.5f;
        [Tooltip("별이 다 찬 뒤 또 뽑으면 받는 재료 개수")]
        [Min(0)] public int overflowMaterial = 1;

        [Header("레벨업 (스킬 소환만): 스킬북 = levelBooks x 지금 레벨, 골드 = levelGold x 1.6^(레벨-1)")]
        [Min(0)] public int levelBooks = 1;
        [Min(0)] public double levelGold = 500;

        [Tooltip("세트 효과 배율 (세트 단계 효과 x 이 숫자)")]
        public float setMultiplier = 1f;
    }

    /// <summary>세트 단계 하나: 같은 세트를 pieces 개 이상 끼우면 공격력·체력 +% (등급의 setMultiplier 를 곱해요).</summary>
    [Serializable]
    public class GachaSetTier
    {
        [Min(2)] public int pieces = 2;
        public float attackPercent;
        public float hpPercent;
    }

    /// <summary>
    /// 장비 세트: 같은 직업·같은 등급 줄(시트의 한 줄)이 하나의 테마 세트예요 (예: 기사 최상급 = 화룡 세트).
    /// 장비 창에 그 세트 장비를 여러 개 끼우면 세트 효과가 붙어요.
    /// </summary>
    [Serializable]
    public class GachaSet
    {
        public string heroId = "knight";
        public GachaGrade grade = GachaGrade.Low;
        public string displayName = "세트";
    }

    /// <summary>
    /// 소환 하나(장비 소환, 스킬 소환)의 데이터: 가격, 레벨별 확률·천장, 등급별 효과, 뽑을 수 있는 아이템 목록.
    /// 확률표는 이 데이터에서 바로 계산해서 화면에 보여 주기 때문에, 공개된 확률과 실제 확률이 항상 같아요.
    /// </summary>
    [CreateAssetMenu(fileName = "GachaTable", menuName = "IdleGacha/Gacha Table")]
    public class GachaTable : ScriptableObject
    {
        [Tooltip("저장 데이터에 쓰는 소환 id (equipment, skill …)")]
        public string id = "equipment";
        public string bannerName = "장비 소환";
        [Tooltip("아이템을 부르는 말 (장비, 스킬)")]
        public string itemWord = "장비";
        [TextArea] public string bannerText = "";

        [Header("가격 (다이아)")]
        [Min(0)] public long singleCost = 50;
        [Min(0)] public long tenCost = 450;

        [Header("소환 레벨별 확률 (%) · 천장")]
        public GachaRules rules = new GachaRules();

        [Header("별 (중복)")]
        [Range(1, 10)] public int maxStars = 5;
        [Tooltip("별이 다 찬 뒤 받는 재료 id")]
        public string overflowMaterialId = "breakthrough_ore";

        [Header("레벨 (스킬 소환): 뽑으면 Lv.1, 골드와 스킬북으로 올려요. 0 이면 레벨 없음")]
        [Min(0)] public int maxItemLevel;
        [Tooltip("레벨이 하나 오를 때마다 장착 효과가 Lv.1 효과의 몇 배만큼 더 커지는지 (0.2 = 20%)")]
        public float bonusPerItemLevel = 0.2f;
        [Tooltip("레벨업 재료 id")]
        public string levelMaterialId = "skill_book";

        [Header("세트 (장비 소환)")]
        public List<GachaSet> sets = new List<GachaSet>();
        public List<GachaSetTier> setTiers = new List<GachaSetTier>();

        public List<GachaGradeInfo> grades = new List<GachaGradeInfo>();
        public List<GachaItem> items = new List<GachaItem>();

        public bool IsValid()
        {
            if (items == null || items.Count == 0 || rules == null || rules.levels == null || rules.levels.Count == 0) return false;
            // 확률이 있는 등급에는 아이템이 하나는 있어야 뽑을 수 있어요
            for (int g = 0; g < GachaRules.GradeCount; g++)
            {
                bool hasRate = false;
                for (int lv = 1; lv <= rules.MaxLevel; lv++) if (rules.Rate(lv, (GachaGrade)g) > 0) hasRate = true;
                if (hasRate && CountOf((GachaGrade)g) == 0) return false;
            }
            return true;
        }

        /// <summary>아이템이 속한 세트 (같은 직업·같은 등급). 없으면 null.</summary>
        public GachaSet SetOf(GachaItem item)
        {
            if (item == null || sets == null) return null;
            foreach (var s in sets) if (s != null && s.heroId == item.heroId && s.grade == item.grade) return s;
            return null;
        }

        public GachaGradeInfo Info(GachaGrade grade)
        {
            if (grades != null)
                foreach (var info in grades) if (info != null && info.grade == grade) return info;
            return new GachaGradeInfo { grade = grade, label = grade.ToString() };
        }

        public GachaItem Item(string itemId)
        {
            foreach (var w in items) if (w != null && w.id == itemId) return w;
            return null;
        }

        /// <summary>한 직업의 한 등급 아이템 (시트 순서).</summary>
        public List<GachaItem> ItemsOf(string heroId, GachaGrade grade)
        {
            var list = new List<GachaItem>();
            foreach (var w in items) if (w != null && w.heroId == heroId && w.grade == grade) list.Add(w);
            return list;
        }

        public List<GachaItem> ItemsOf(GachaGrade grade)
        {
            var list = new List<GachaItem>();
            foreach (var w in items) if (w != null && w.grade == grade) list.Add(w);
            return list;
        }

        public int CountOf(GachaGrade grade)
        {
            int n = 0;
            foreach (var w in items) if (w != null && w.grade == grade) n++;
            return n;
        }
    }
}
