using System;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 상점 규칙: 가격 계산, 하루 구매 제한(자정 초기화), 구매와 보상 지급.
    /// 현금 상품은 아직 진짜 결제가 없어요.
    ///  - comingSoon 이 켜진 상품(다이아 패키지)은 '준비 중' 으로만 보여요.
    ///  - comingSoon 이 꺼진 현금 상품(2배속 이용권)은 에디터·개발용 빌드에서만 '테스트 구매' 로 바로 받아요.
    ///    정식 빌드에서는 '결제 준비 중' 이에요.
    /// 나중에 결제(Unity IAP → 구글 플레이 / 앱스토어)를 붙일 때는 BuyRealMoney 한 곳만 바꾸면 돼요.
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

        // ---------- 영구 해금 (2배속 이용권 등) ----------

        public bool IsUnlocked(string unlockId) => Save.unlocks.Contains(unlockId);

        public bool HasBattleSpeed => IsUnlocked(ShopTable.BattleSpeedUnlockId);

        /// <summary>이미 가지고 있는 영구 해금 상품인지.</summary>
        public bool IsOwned(ShopProduct product) => product.rewardType == ShopRewardType.Unlock && IsUnlocked(product.rewardId);

        /// <summary>진짜 결제 없이 현금 상품을 받아 볼 수 있는지 (에디터와 개발용 빌드만).</summary>
        public static bool TestPurchaseAllowed => Application.isEditor || Debug.isDebugBuild;

        /// <summary>현금 상품을 지금 (테스트로라도) 살 수 있는지.</summary>
        public bool CanBuyRealMoney(ShopProduct product) => !product.comingSoon && TestPurchaseAllowed;

        // ---------- 하루 구매 횟수 ----------

        void ResetIfNewDay()
        {
            string today = GameClock.DateKey();
            if (!GameClock.IsAfter(today, Save.shopDate)) return; // 날짜가 앞으로 갈 때만 (시계 되돌리기 방지)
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
                case ShopRewardType.Unlock: return product.displayName + " 획득";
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
            if (IsOwned(product)) return "이미 가지고 있어요";
            if (product.currency == ShopCurrency.RealMoney && !CanBuyRealMoney(product)) return "결제는 아직 준비 중이에요";
            if (product.comingSoon) return "아직 준비 중이에요";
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

            if (product.currency == ShopCurrency.RealMoney) return BuyRealMoney(product);

            double price = Price(product);
            if (product.currency == ShopCurrency.Diamond)
            {
                // 다이아는 지갑이 빼요 (서버 모드면 서버가 가격·하루 횟수를 확인하고 빼요)
                if (buying) return false;
                buying = true;
                game.Backend.Wallet.Spend("shop", product.id, (long)price, error =>
                {
                    buying = false;
                    if (error != null) { game.UI.Toast(error, new Color(1f, 0.6f, 0.6f)); return; }
                    FinishBuy(product);
                });
                return true;
            }

            Save.gold -= price;
            FinishBuy(product);
            return true;
        }

        bool buying; // 서버 응답을 기다리는 중

        void FinishBuy(ShopProduct product)
        {
            double reward = RewardAmount(product);
            SaveData.Set(Save.shopPurchases, product.id, PurchasedToday(product) + 1);
            game.Quests.Report(QuestEvent.ShopBuy); // 골드·다이아 상품만 (현금 결제는 세지 않아요)
            GrantReward(product, reward);
            game.SaveNow();
            game.UI.Toast("구매 완료!  " + RewardText(product), product.iconColor);
            Changed?.Invoke();
        }

        /// <summary>
        /// 현금 상품 구매. 지금은 결제가 없어서 테스트 구매(바로 지급)만 해요.
        /// 진짜 결제를 붙일 때: 여기서 Unity IAP 로 product.storeProductId 결제를 요청하고,
        /// 결제 성공 콜백에서 CompleteRealMoneyPurchase(product) 를 부르면 돼요.
        /// </summary>
        bool BuyRealMoney(ShopProduct product)
        {
            CompleteRealMoneyPurchase(product);
            game.UI.Toast("[테스트 구매] 실제 결제 없이 받았어요!  " + RewardText(product), product.iconColor);
            return true;
        }

        /// <summary>결제가 끝난 현금 상품을 지급해요 (나중에 결제 성공 콜백에서 호출).</summary>
        public void CompleteRealMoneyPurchase(ShopProduct product)
        {
            SaveData.Set(Save.shopPurchases, product.id, PurchasedToday(product) + 1);
            GrantReward(product, RewardAmount(product));
            game.SaveNow();
            Changed?.Invoke();
        }

        void GrantReward(ShopProduct product, double amount)
        {
            switch (product.rewardType)
            {
                case ShopRewardType.Material: game.AddMaterial(product.rewardId, amount); break;
                case ShopRewardType.Diamond: game.Backend.Wallet.Earn("iap", (long)amount, product.id); break; // 서버 모드: 결제 확인 전에는 테스트 환경에서만 지급
                case ShopRewardType.Gold:
                case ShopRewardType.IdleGold: game.AddGold(amount); break;
                case ShopRewardType.Unlock:
                    if (!Save.unlocks.Contains(product.rewardId)) Save.unlocks.Add(product.rewardId);
                    if (product.rewardId == ShopTable.BattleSpeedUnlockId) game.SetFastSpeed(true); // 사자마자 2배속 켜기
                    break;
            }
            game.NotifyChanged(); // 재화를 뺀 것도 화면에 반영
        }

        /// <summary>개발용: 영구 해금(2배속 이용권 등)을 지워서 다시 잠가요.</summary>
        public void ResetUnlocksForTesting()
        {
            Save.unlocks.Clear();
            game.SetFastSpeed(false);
            Changed?.Invoke();
        }

        /// <summary>개발용: 오늘 구매 횟수를 되돌려요.</summary>
        public void ResetForTesting()
        {
            Save.shopPurchases.Clear();
            Changed?.Invoke();
        }
    }
}
