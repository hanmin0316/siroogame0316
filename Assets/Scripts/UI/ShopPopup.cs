using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 상점 창. 위쪽 탭(골드 상점 / 다이아 상점 / 다이아 패키지)과 상품 목록, 상품마다 가격 버튼.
    /// 상품과 가격은 ShopTable 데이터에서 읽어요.
    /// </summary>
    public class ShopPopup : MonoBehaviour
    {
        GameManager game;
        ShopManager shop;

        ShopCategory category = ShopCategory.Gold;
        Text infoText;
        RectTransform list;
        readonly List<(ShopCategory category, Image image)> tabs = new List<(ShopCategory, Image)>();
        readonly List<Row> rows = new List<Row>();

        class Row
        {
            public ShopProduct product;
            public Text detail, priceLabel;
            public Image priceImage;
        }

        const int RowsPerPage = 5;
        static readonly Color BoxColor = Theme.PopupBox;
        static readonly Color RowColor = Theme.PopupRow;
        static readonly Color Ready = Theme.Orange;
        static readonly Color Locked = Theme.Locked;

        public static ShopPopup Open(GameManager game, RectTransform canvasRoot, ShopCategory startCategory = ShopCategory.Gold)
        {
            var dim = UIFactory.Stretch("ShopPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<ShopPopup>();
            popup.Build(game, dim, startCategory);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim, ShopCategory startCategory)
        {
            game = owner;
            shop = game.Shop;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -680), new Vector2(480, 680));
            UIFactory.RoundPanel(box, BoxColor);

            UIFactory.TitleLabel(Area(box, 0.92f, 1f), "상점", 64, TextAnchor.MiddleCenter, Color.white);
            infoText = UIFactory.Label(Area(box, 0.865f, 0.92f), "", 32, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            infoText.supportRichText = true;

            // 탭 3개
            var tabRow = Area(box, 0.77f, 0.86f);
            AddTab(tabRow, 0, "골드 상점", ShopCategory.Gold);
            AddTab(tabRow, 1, "다이아 상점", ShopCategory.Diamond);
            AddTab(tabRow, 2, "다이아 패키지", ShopCategory.Package);

            list = Area(box, 0.16f, 0.765f);

            var close = UIFactory.Rect("Close", box, new Vector2(0.3f, 0.035f), new Vector2(0.7f, 0.135f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(close, "닫기", 46, Locked, Close, out _);

            shop.Changed += Refresh;
            game.Changed += Refresh;
            ShowCategory(startCategory);
        }

        void OnDestroy()
        {
            if (shop != null) shop.Changed -= Refresh;
            if (game != null) game.Changed -= Refresh;
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void AddTab(RectTransform parent, int index, string label, ShopCategory cat)
        {
            var rt = UIFactory.Rect("Tab" + index, parent, new Vector2(index / 3f, 0), new Vector2((index + 1) / 3f, 1), new Vector2(6, 0), new Vector2(-6, 0));
            var button = UIFactory.CreateButton(rt, label, 36, Theme.Mint, () => ShowCategory(cat), out _);
            tabs.Add((cat, button.GetComponent<Image>()));
        }

        void ShowCategory(ShopCategory cat)
        {
            category = cat;
            foreach (Transform child in list) Destroy(child.gameObject);
            rows.Clear();

            int i = 0;
            foreach (var product in shop.Table.InCategory(cat))
            {
                if (i >= RowsPerPage) break; // 한 화면에 5개까지 (더 넣으려면 스크롤을 붙여야 해요)
                rows.Add(BuildRow(product, i));
                i++;
            }
            Refresh();
        }

        Row BuildRow(ShopProduct product, int index)
        {
            float h = 1f / RowsPerPage;
            var rt = UIFactory.Rect("Row" + index, list, new Vector2(0, 1f - h * (index + 1)), new Vector2(1, 1f - h * index),
                new Vector2(0, 8), new Vector2(0, -8));
            UIFactory.RoundPanel(rt, RowColor);

            // 왼쪽 아이콘: 다이아 상품은 보석 모양, 나머지는 동그라미
            var icon = UIFactory.Rect("Icon", rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, -48), new Vector2(118, 48));
            if (product.rewardType == ShopRewardType.Diamond)
            {
                UIFactory.RoundPanel(icon, product.iconColor).raycastTarget = false;
                icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
                icon.localScale = Vector3.one * 0.75f;
            }
            else
            {
                UIFactory.Icon(icon, product.iconColor);
            }

            UIFactory.TitleLabel(UIFactory.Rect("Name", rt, new Vector2(0, 0.52f), new Vector2(0.66f, 1), new Vector2(138, 0), new Vector2(0, -10)),
                product.displayName, 38, TextAnchor.MiddleLeft, Color.white);
            var detail = UIFactory.Label(UIFactory.Rect("Detail", rt, new Vector2(0, 0), new Vector2(0.66f, 0.52f), new Vector2(138, 10), Vector2.zero),
                "", 28, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.95f));
            detail.supportRichText = true;

            var priceRect = UIFactory.Rect("Price", rt, new Vector2(0.66f, 0.14f), new Vector2(1, 0.86f), Vector2.zero, new Vector2(-18, 0));
            var button = UIFactory.CreateButton(priceRect, "", 36, Ready, () => OnBuy(product), out var priceLabel);

            return new Row { product = product, detail = detail, priceLabel = priceLabel, priceImage = button.GetComponent<Image>() };
        }

        void OnBuy(ShopProduct product) => shop.Buy(product);

        void Close() => Destroy(gameObject);

        void Refresh()
        {
            foreach (var tab in tabs) tab.image.color = tab.category == category ? Theme.Yellow : Theme.Mint;

            if (category == ShopCategory.Package)
            {
                infoText.text = ShopManager.TestPurchaseAllowed
                    ? "<color=#ffd84d>[테스트]</color> 진짜 결제 없이 바로 받아요"
                    : "결제 기능은 아직 <color=#ffd84d>준비 중</color>이에요";
            }
            else
            {
                var reset = shop.TimeUntilReset;
                string owned = category == ShopCategory.Gold
                    ? "보유 골드 " + NumberFormat.Short(game.Save.gold)
                    : "보유 다이아 " + NumberFormat.Short(game.Save.diamonds);
                infoText.text = owned + "   ·   초기화까지 " + (int)reset.TotalHours + "시간 " + reset.Minutes + "분";
            }

            foreach (var row in rows)
            {
                var p = row.product;
                // 방치 골드 상품은 지금 스테이지 기준 받는 골드를 보여 줘요
                string detail = p.rewardType == ShopRewardType.IdleGold
                    ? "<color=#ffd84d>" + shop.RewardText(p) + "</color> (방치 " + p.rewardAmount + "시간분)"
                    : p.description;

                if (shop.IsOwned(p))
                {
                    row.detail.text = detail;
                    row.priceLabel.text = "보유 중";
                    row.priceImage.color = Theme.Green;
                    continue;
                }

                if (p.currency == ShopCurrency.RealMoney && shop.CanBuyRealMoney(p))
                {
                    row.detail.text = p.rewardType == ShopRewardType.Unlock ? detail + "\n<color=#ffd84d>한 번 사면 영구</color>" : detail;
                    row.priceLabel.text = shop.PriceText(p);
                    row.priceImage.color = Ready;
                    continue;
                }

                if (p.comingSoon || p.currency == ShopCurrency.RealMoney)
                {
                    row.detail.text = detail;
                    row.priceLabel.text = "준비 중\n<size=28>" + shop.PriceText(p) + "</size>";
                    row.priceLabel.supportRichText = true;
                    row.priceImage.color = Locked;
                    continue;
                }

                int left = shop.PurchasesLeft(p);
                if (left >= 0)
                {
                    string color = left > 0 ? "#bff3e6" : "#ff8a96";
                    detail += "\n<color=" + color + ">오늘 " + left + "/" + p.dailyLimit + "회 남음</color>";
                }
                row.detail.text = detail;
                row.priceLabel.text = left == 0 ? "매진" : shop.PriceText(p);
                // 못 사도 눌리게 두어서, 누르면 이유를 토스트로 보여 줍니다.
                row.priceImage.color = shop.CheckBuy(p) == null ? Ready : Locked;
            }
        }
    }
}
