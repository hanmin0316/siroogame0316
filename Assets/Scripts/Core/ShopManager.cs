using System;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 상점 규칙: 가격 계산, 하루 구매 제한(자정 초기화), 구매와 보상 지급.
    /// 현금 상품(다이아 패키지)은 아직 결제가 없어서 '준비 중' 으로만 보여요.
    /// 나중에 결제(Unity IAP 등)를 붙일 때는 BuyRealMoney 한 곳만 바꾸면 돼요.
    /// </summary>
    public class ShopManager
    {
        readonly GameManager game;

        /// <summary>구매 횟수나 가격이 바뀌면 호출 (창 갱신용)</summary>
        public event Action Changed;

        public ShopManager(GameManager game)
        {
            this.game = game;
        }

        public ShopTable Table => game.Config.shop;
        SaveData Save => game.Save;

        // ---------- 하루 구매 횟수 ----------

        void ResetIfNewDay()
        {
            string today = GameClock.Now.ToString("yyyy-MM-dd");
            if (Save.shopDate == today) return;
            Save.shopDate = today;
            Save.shopPurchases.Clear();
        }

        public int PurchasedToday(ShopProduct product)
        {
            ResetIfNewDay();
            return (int)SaveData.Get(Save.shopPurchases, product.id);
        }

        /// <summary>오늘 더 살 수 있는 횟수. 무제한이면 -1.</summary>
        public int PurchasesLeft(ShopProduct product)
        {
            if (product.dailyLimit <= 0) return -1;
            return Mathf.Max(0, product.dailyLimit - PurchasedToday(product));
        }

        public TimeSpan TimeUntilReset => GameClock.Now.Date.AddDays(1) - GameClock.Now;

        // ---------- 가격 / 보상 ----------

        /// <summary>지금 가격. 골드 상품은 최고 스테이지가 오를수록 비싸져요.</summary>
        public double Price(ShopProduct product)
        {
            double price = product.price;
            if (product.currency == ShopCurrency.Gold && product.scalePriceWithStage)
                price *= game.Config.stageTable.GoldScale(Save.bestStage);
            return Math.Ceiling(price);
        }

        /// <summary>실제로 받는 개수 (방치 골드 상품은 지금 스테이지 기준으로 계산).</summary>
        public double RewardAmount(ShopProduct product)
        {
            if (product.rewardType == ShopRewardType.IdleGold)
                return Math.Floor(game.IdleGoldPerSecond() * 3600.0 * product.rewardAmount);
            return product.rewardAmount;
        }

        public string PriceText(ShopProduct product)
        {
            switch (product.currency)
            {
                case ShopCurrency.Gold: return NumberFormat.Short(Price(product)) + " 골드";
                case ShopCurrency.Diamond: return NumberFormat.Short(Price(product)) + " 다이아";
                default: return string.IsNullOrEmpty(product.realPriceLabel) ? "현금" : product.realPriceLabel;
            }
        }

        public string RewardText(ShopProduct product)
        {
            double amount = RewardAmount(product);
            switch (product.rewardType)
            {
                case ShopRewardType.Diamond: return "다이아 +" + NumberFormat.Short(amount);
                case ShopRewardType.Gold:
                case ShopRewardType.IdleGold: return "골드 +" + NumberFormat.Short(amount);
                default: return product.displayName;
            }
        }

        // ---------- 구매 ----------

        /// <summary>살 수 없으면 이유를, 살 수 있으면 null 을 돌려줍니다.</summary>
        public string CheckBuy(ShopProduct product)
        {
            if (product == null) return "상품이 없어요";
            if (product.comingSoon || product.currency == ShopCurrency.RealMoney) return "결제는 아직 준비 중이에요";
            if (PurchasesLeft(product) == 0) return "오늘은 더 살 수 없어요 (자정에 초기화)";
            double price = Price(product);
            if (product.currency == ShopCurrency.Gold && Save.gold < price) return "골드가 부족해요";
            if (product.currency == ShopCurrency.Diamond && Save.diamonds < (long)price) return "다이아가 부족해요";
            return null;
        }

        public bool Buy(ShopProduct product)
        {
            string reason = CheckBuy(product);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }

            double price = Price(product);
            double reward = RewardAmount(product);
            if (product.currency == ShopCurrency.Gold) Save.gold -= price;
            else Save.diamonds -= (long)price;

            SaveData.Set(Save.shopPurchases, product.id, PurchasedToday(product) + 1);
            GrantReward(product, reward);
            game.SaveNow();
            game.UI.Toast("구매 완료!  " + RewardText(product), product.iconColor);
            Changed?.Invoke();
            return true;
        }

        void GrantReward(ShopProduct product, double amount)
        {
            switch (product.rewardType)
            {
                case ShopRewardType.Material: game.AddMaterial(product.rewardId, amount); break;
                case ShopRewardType.Diamond: game.AddDiamonds((long)amount); break;
                case ShopRewardType.Gold:
                case ShopRewardType.IdleGold: game.AddGold(amount); break;
            }
            game.NotifyChanged(); // 재화를 뺀 것도 화면에 반영
        }

        /// <summary>개발용: 오늘 구매 횟수를 되돌려요.</summary>
        public void ResetForTesting()
        {
            Save.shopPurchases.Clear();
            Changed?.Invoke();
        }
    }
}
