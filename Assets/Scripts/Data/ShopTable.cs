using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 상점 전체 상품 목록. 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 Data/Shop 폴더에 생겨요.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopTable", menuName = "IdleGacha/Shop Table")]
    public class ShopTable : ScriptableObject
    {
        public List<ShopProduct> products = new List<ShopProduct>();

        public IEnumerable<ShopProduct> InCategory(ShopCategory category)
        {
            foreach (var p in products)
            {
                if (p != null && p.category == category) yield return p;
            }
        }

        public bool IsValid() => products != null && products.Count > 0;
    }
}
