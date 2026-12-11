using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>꾸미기(커스텀) 칸 종류.</summary>
    public enum LookSlot
    {
        Costume, // 의상: 캐릭터 그림 자체를 바꿔요
        Color    // 색감: 그림에 살짝 색을 입혀요
    }

    /// <summary>장비 칸 종류. 영웅마다 무기 2칸 + 장비 2칸.</summary>
    public enum EquipSlot { Weapon, Gear }

    /// <summary>스킬이 올려 주는 능력치 (지금은 패시브 효과로 전투 능력치에 더해져요).</summary>
    public enum SkillEffect
    {
        AttackPercent, // 공격력(성직자는 회복량) +%
        HpPercent      // 체력 +%
    }

    /// <summary>영웅 소개 (장비 창 위쪽 리본과 역할 글자).</summary>
    [Serializable]
    public class HeroProfile
    {
        public string heroId = "knight";
        [Tooltip("리본 아래 역할 설명 (예: 근접 탱커)")]
        public string roleText = "";
    }

    /// <summary>
    /// 꾸미기 선택지 하나. 의상은 artPath 의 그림으로 캐릭터를 바꿔요.
    /// 그림 위치: Assets/Resources/Art/{artPath}.png (예: Costumes/knight/knight_01)
    /// </summary>
    [Serializable]
    public class LookOption
    {
        [Tooltip("저장 데이터에 쓰는 id. 다른 선택지와 겹치지 않게")]
        public string id = "look";
        public LookSlot slot = LookSlot.Costume;
        [Tooltip("이 영웅만 쓸 수 있음. 비우면 모든 영웅")]
        public string heroId = "";
        public string displayName = "기본";
        [Tooltip("색감 선택지: 그림에 곱할 색 (흰색 = 원래 색)")]
        public Color color = Color.white;
        [Tooltip("0 이면 처음부터 사용 가능, 아니면 다이아로 한 번 사서 열어요")]
        [Min(0)] public long diamondPrice;
        [Tooltip("의상 그림 경로 (Resources/Art 아래, 확장자 없이). 비우면 원래 영웅 그림")]
        public string artPath = "";
    }

    /// <summary>장비 하나 (무기·방어구·장신구). 강화할수록 그 영웅의 공격력/체력이 올라가요.</summary>
    [Serializable]
    public class EquipmentItem
    {
        [Tooltip("저장 데이터와 아이콘 파일 이름에 쓰는 id (아이콘: Resources/Art/Icons/{id}.png)")]
        public string id = "item";
        public string heroId = "knight";
        public EquipSlot slot = EquipSlot.Weapon;
        [Tooltip("이 칸에 낄 수 있는 소환 장비 종류 (Any 면 아무 장비나)")]
        public GachaEquipType acceptType = GachaEquipType.Any;
        public string displayName = "장비";
        public string description = "";
        [Tooltip("아이콘 그림이 없을 때 쓰는 동그라미 색")]
        public Color iconColor = Color.white;
        [Min(1)] public int maxLevel = 50;

        [Header("강화 1회당 이 영웅 능력치 증가 (%)")]
        public float attackPercentPerLevel = 3f;
        public float hpPercentPerLevel = 3f;

        [Header("강화 비용: 골드 = base x growth^레벨, 재료 = materialBase + 레벨 / materialEveryLevels")]
        public double baseGoldCost = 200;
        public float goldCostGrowth = 1.15f;
        [Tooltip("강화 재료 id (비우면 골드만)")]
        public string materialId = "enhance_stone";
        [Min(0)] public int materialBase = 1;
        [Min(1)] public int materialEveryLevels = 5;

        public double GoldCost(int level) => Math.Ceiling(baseGoldCost * Math.Pow(goldCostGrowth, level));
        public int MaterialCost(int level) => string.IsNullOrEmpty(materialId) ? 0 : materialBase + level / Mathf.Max(1, materialEveryLevels);
    }

    /// <summary>스킬 하나. 스킬북으로 배우고 레벨을 올려요.</summary>
    [Serializable]
    public class SkillData
    {
        [Tooltip("저장 데이터와 아이콘 파일 이름에 쓰는 id (아이콘: Resources/Art/Icons/{id}.png)")]
        public string id = "skill";
        public string heroId = "knight";
        public string displayName = "스킬";
        public string description = "";
        public Color iconColor = Color.white;
        public SkillEffect effect = SkillEffect.AttackPercent;
        [Tooltip("레벨 1당 효과 (%)")]
        public float percentPerLevel = 5f;
        [Min(1)] public int maxLevel = 10;

        [Header("레벨업 비용: 스킬북 = bookBase + 레벨 x bookPerLevel, 골드 = base x growth^레벨")]
        [Min(0)] public int bookBase = 1;
        [Min(0)] public int bookPerLevel = 1;
        public double baseGoldCost = 1000;
        public float goldCostGrowth = 1.5f;

        public int BookCost(int level) => bookBase + level * bookPerLevel;
        public double GoldCost(int level) => Math.Ceiling(baseGoldCost * Math.Pow(goldCostGrowth, level));
    }

    /// <summary>
    /// 장비 창 데이터 전체: 영웅 소개, 꾸미기 선택지, 장비, 스킬.
    /// 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 Data/Equipment 폴더에 생겨요.
    /// </summary>
    [CreateAssetMenu(fileName = "EquipmentTable", menuName = "IdleGacha/Equipment Table")]
    public class EquipmentTable : ScriptableObject
    {
        public const string SkillBookId = "skill_book";
        public const string EnhanceStoneId = "enhance_stone";

        public List<HeroProfile> profiles = new List<HeroProfile>();
        public List<LookOption> looks = new List<LookOption>();
        public List<EquipmentItem> items = new List<EquipmentItem>();
        public List<SkillData> skills = new List<SkillData>();

        public bool IsValid() => items != null && items.Count > 0 && skills != null && looks != null;

        public HeroProfile Profile(string heroId)
        {
            foreach (var p in profiles) if (p != null && p.heroId == heroId) return p;
            return null;
        }

        public List<LookOption> LooksFor(string heroId, LookSlot slot)
        {
            var result = new List<LookOption>();
            foreach (var o in looks)
            {
                if (o != null && o.slot == slot && (string.IsNullOrEmpty(o.heroId) || o.heroId == heroId)) result.Add(o);
            }
            return result;
        }

        public List<EquipmentItem> ItemsFor(string heroId, EquipSlot slot)
        {
            var result = new List<EquipmentItem>();
            foreach (var i in items) if (i != null && i.heroId == heroId && i.slot == slot) result.Add(i);
            return result;
        }

        /// <summary>
        /// 그 영웅의 장비 칸 전부를 종류 순서대로 (무기, 보조, 투구, 갑옷, 장갑, 신발, 장신구).
        /// 종류가 같으면(또는 Any 면) 원래 순서대로.
        /// </summary>
        public List<EquipmentItem> AllItemsFor(string heroId)
        {
            var result = new List<EquipmentItem>();
            foreach (var i in items) if (i != null && i.heroId == heroId) result.Add(i);
            int Order(EquipmentItem i) => i.acceptType == GachaEquipType.Any ? (i.slot == EquipSlot.Weapon ? 0 : 50) : (int)i.acceptType;
            var indexed = new List<(EquipmentItem item, int index)>();
            for (int n = 0; n < result.Count; n++) indexed.Add((result[n], n));
            indexed.Sort((a, b) => Order(a.item) != Order(b.item) ? Order(a.item).CompareTo(Order(b.item)) : a.index.CompareTo(b.index));
            result.Clear();
            foreach (var e in indexed) result.Add(e.item);
            return result;
        }

        public List<SkillData> SkillsFor(string heroId)
        {
            var result = new List<SkillData>();
            foreach (var s in skills) if (s != null && s.heroId == heroId) result.Add(s);
            return result;
        }
    }
}
