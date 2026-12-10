using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>상점 탭 (골드 상점 / 다이아 상점 / 다이아 패키지).</summary>
    public enum ShopCategory { Gold, Diamond, Package }

    /// <summary>값을 무엇으로 치르는지.</summary>
    public enum ShopCurrency { Gold, Diamond, RealMoney }

    /// <summary>사면 무엇을 받는지.</summary>
    public enum ShopRewardType
    {
        Material,   // 성장 재료 (rewardId 의 재료를 rewardAmount 개)
        Diamond,    // 다이아 rewardAmount 개
        Gold,       // 골드 rewardAmount 개
        IdleGold,   // 지금 스테이지 방치 수익 rewardAmount 시간분 골드
        Unlock      // 기능 영구 해금 (rewardId 예: battle_speed = 2배속). 한 번만 살 수 있어요
    }

    /// <summary>상점 상품 하나. 인스펙터에서 이름, 가격, 하루 구매 제한, 보상을 바꿀 수 있어요.</summary>
    [Serializable]
    public class ShopProduct
    {
        [Tooltip("저장 데이터에 쓰는 상품 id. 다른 상품과 겹치지 않게")]
        public string id = "product";
        public string displayName = "상품";
        [Tooltip("이름 아래 작은 설명")]
        public string description = "";
        public ShopCategory category = ShopCategory.Gold;
        public Color iconColor = Color.white;

        [Header("가격")]
        public ShopCurrency currency = ShopCurrency.Gold;
        [Min(0)] public double price = 1000;
        [Tooltip("켜면 골드 가격이 최고 스테이지의 골드 성장률만큼 비싸져요 (스테이지가 오를수록 골드를 많이 버니까)")]
        public bool scalePriceWithStage = true;
        [Tooltip("현금 상품에 보여 줄 가격 글자 (예: 1,200원)")]
        public string realPriceLabel = "";
        [Tooltip("현금 상품의 스토어 상품 id (구글 플레이 / 앱스토어에 등록할 이름). 결제를 붙일 때 써요")]
        public string storeProductId = "";

        [Header("보상")]
        public ShopRewardType rewardType = ShopRewardType.Material;
        [Tooltip("rewardType 이 Material 일 때 재료 id (요일 던전 재료 id 와 같게)")]
        public string rewardId = "";
        [Min(0)] public double rewardAmount = 1;

        [Header("제한")]
        [Tooltip("하루에 살 수 있는 횟수 (0 = 무제한). 자정에 초기화")]
        [Min(0)] public int dailyLimit = 5;
        [Tooltip("켜면 '준비 중' 으로 보이고 살 수 없어요 (진짜 결제를 붙이기 전)")]
        public bool comingSoon;
    }
}
