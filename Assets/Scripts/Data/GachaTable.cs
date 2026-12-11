using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 소환으로 얻는 무기 하나. 가지고만 있어도 파티 전체 공격력·체력이 올라가요 (보유 효과).
    /// 같은 무기를 또 뽑으면 별(★)이 올라 보유 효과가 커지고, 별이 다 차면 무기 돌파 재료로 바뀌어요.
    /// 그림: Resources/Art/Icons/{id}.png 가 있으면 그걸, 없으면 {iconId}.png 를 써요.
    /// </summary>
    [Serializable]
    public class GachaWeapon
    {
        [Tooltip("저장 데이터에 쓰는 id. 다른 무기와 겹치지 않게")]
        public string id = "gw_weapon";
        public string displayName = "무기";
        public GachaRarity rarity = GachaRarity.R;
        [Tooltip("이 무기 전용 그림이 없을 때 빌려 쓸 아이콘 이름 (Art/Icons)")]
        public string iconId = "";
        [Tooltip("아이콘 그림도 없을 때 쓰는 동그라미 색")]
        public Color iconColor = Color.white;
        public string description = "";
    }

    /// <summary>등급별 보유 효과와 중복 처리.</summary>
    [Serializable]
    public class GachaRarityInfo
    {
        public GachaRarity rarity = GachaRarity.R;
        public string label = "R";
        public Color color = Color.gray;
        [Tooltip("★1 일 때 파티 공격력 +%")]
        public float attackPercent = 2f;
        [Tooltip("★1 일 때 파티 체력 +%")]
        public float hpPercent = 1f;
        [Tooltip("별이 하나 오를 때마다 보유 효과가 ★1 효과의 몇 배만큼 더 커지는지 (0.5 = 50%)")]
        public float bonusPerExtraStar = 0.5f;
        [Tooltip("별이 다 찬 뒤 또 뽑으면 받는 무기 돌파 재료 개수")]
        [Min(0)] public int overflowMaterial = 1;
    }

    /// <summary>
    /// 무기 소환 데이터: 가격, 확률·천장 규칙, 등급별 효과, 뽑을 수 있는 무기 목록.
    /// 확률표는 이 데이터에서 바로 계산해서 화면에 보여 주기 때문에, 공개된 확률과 실제 확률이 항상 같아요.
    /// </summary>
    [CreateAssetMenu(fileName = "GachaTable", menuName = "IdleGacha/Gacha Table")]
    public class GachaTable : ScriptableObject
    {
        public string bannerName = "무기 소환";
        [TextArea] public string bannerText = "전설 무기를 노려 보세요!";

        [Header("가격 (다이아)")]
        [Min(0)] public long singleCost = 300;
        [Min(0)] public long tenCost = 2700;

        [Header("확률 (%) · 천장")]
        public GachaRules rules = new GachaRules();

        [Header("별 (중복)")]
        [Range(1, 10)] public int maxStars = 5;
        [Tooltip("별이 다 찬 뒤 받는 재료 id")]
        public string overflowMaterialId = "breakthrough_ore";

        public List<GachaRarityInfo> rarities = new List<GachaRarityInfo>();
        public List<GachaWeapon> weapons = new List<GachaWeapon>();

        public bool IsValid()
        {
            if (weapons == null || weapons.Count == 0 || rules == null) return false;
            // 등급마다 무기가 하나는 있어야 뽑을 수 있어요
            foreach (GachaRarity r in Enum.GetValues(typeof(GachaRarity)))
                if (CountOf(r) == 0) return false;
            return true;
        }

        public GachaRarityInfo Info(GachaRarity rarity)
        {
            if (rarities != null)
                foreach (var info in rarities) if (info != null && info.rarity == rarity) return info;
            return new GachaRarityInfo { rarity = rarity, label = rarity.ToString() };
        }

        public GachaWeapon Weapon(string id)
        {
            foreach (var w in weapons) if (w != null && w.id == id) return w;
            return null;
        }

        public List<GachaWeapon> WeaponsOf(GachaRarity rarity)
        {
            var list = new List<GachaWeapon>();
            foreach (var w in weapons) if (w != null && w.rarity == rarity) list.Add(w);
            return list;
        }

        public int CountOf(GachaRarity rarity)
        {
            int n = 0;
            foreach (var w in weapons) if (w != null && w.rarity == rarity) n++;
            return n;
        }

        /// <summary>등급의 기본 확률 (%).</summary>
        public float RateOf(GachaRarity rarity)
        {
            switch (rarity)
            {
                case GachaRarity.SSR: return rules.ssrRate;
                case GachaRarity.SR: return rules.srRate;
                default: return rules.RRate;
            }
        }
    }
}
