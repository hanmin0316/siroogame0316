using System.Collections;
using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 무기 소환 창. 위쪽 탭: 소환 / 무기 도감 / 확률 보기.
    ///   소환: 배너, 천장 카운트, 1회·10회 소환 버튼 → 결과 화면(카드가 하나씩 튀어나와요)
    ///   무기 도감: 무기 20종, 가진 무기는 별(★)과 보유 효과
    ///   확률 보기: GachaTable 숫자에서 바로 계산한 확률표와 천장 규칙
    /// </summary>
    public class GachaPopup : MonoBehaviour
    {
        enum Page { Summon, Collection, Odds }

        GameManager game;
        GachaManager gacha;
        RectTransform dim, box, content;
        Text infoText, pityText;
        Text singleLabel, tenLabel;
        Image singleImage, tenImage;
        Page page = Page.Summon;
        readonly List<(Page page, Image image)> tabs = new List<(Page, Image)>();
        RectTransform resultLayer;

        static readonly Color BoxColor = Theme.Purple;
        static readonly Color Ready = Theme.Orange;
        static readonly Color Locked = Theme.Locked;

        public static GachaPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("GachaPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<GachaPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dimRect)
        {
            game = owner;
            gacha = game.Gacha;
            dim = dimRect;

            box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -700), new Vector2(480, 700));
            UIFactory.RoundPanel(box, BoxColor);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(Area(box, 0.93f, 1f), gacha.Table.bannerName, 64, TextAnchor.MiddleCenter, Color.white);
            infoText = UIFactory.Label(Area(box, 0.875f, 0.93f), "", 30, TextAnchor.MiddleCenter, Color.white);
            infoText.supportRichText = true;

            var tabRow = Area(box, 0.8f, 0.87f);
            AddTab(tabRow, 0, "소환", Page.Summon);
            AddTab(tabRow, 1, "무기 도감", Page.Collection);
            AddTab(tabRow, 2, "확률 보기", Page.Odds);

            content = Area(box, 0.14f, 0.795f);

            var close = UIFactory.Rect("Close", box, new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.12f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(close, "닫기", 46, Locked, Close, out _);

            gacha.Changed += OnGachaChanged;
            game.Changed += RefreshTexts;
            ShowPage(Page.Summon);
        }

        void OnDestroy()
        {
            if (gacha != null) gacha.Changed -= OnGachaChanged;
            if (game != null) game.Changed -= RefreshTexts;
        }

        static RectTransform Area(RectTransform parent, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", parent, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void AddTab(RectTransform parent, int index, string label, Page target)
        {
            var rt = UIFactory.Rect("Tab" + index, parent, new Vector2(index / 3f, 0), new Vector2((index + 1) / 3f, 1), new Vector2(6, 0), new Vector2(-6, 0));
            var button = UIFactory.CreateButton(rt, label, 36, Theme.Mint, () => ShowPage(target), out _);
            tabs.Add((target, button.GetComponent<Image>()));
        }

        void Close() => Destroy(gameObject);

        void OnGachaChanged()
        {
            if (page == Page.Collection) ShowPage(Page.Collection); // 별이 바뀌었으면 도감을 다시 그려요
            RefreshTexts();
        }

        // ---------- 페이지 ----------

        void ShowPage(Page target)
        {
            page = target;
            foreach (Transform child in content) Destroy(child.gameObject);
            pityText = null;
            singleLabel = tenLabel = null;

            switch (target)
            {
                case Page.Summon: BuildSummonPage(); break;
                case Page.Collection: BuildCollectionPage(); break;
                case Page.Odds: BuildOddsPage(); break;
            }
            foreach (var tab in tabs) tab.image.color = tab.page == page ? Theme.Yellow : Theme.Mint;
            RefreshTexts();
        }

        void BuildSummonPage()
        {
            var table = gacha.Table;

            // 배너: 노란 코믹 카드 + SSR 무기 4종 진열
            var banner = UIFactory.Rect("Banner", content, new Vector2(0, 0.44f), Vector2.one, Vector2.zero, new Vector2(0, -6));
            UIFactory.RoundPanel(banner, Theme.StarYellow);
            banner.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            UIFactory.ComicDecor(banner);
            UIFactory.TitleLabel(UIFactory.Rect("Text", banner, new Vector2(0, 0.66f), Vector2.one, new Vector2(30, 0), new Vector2(-30, -14)),
                table.bannerText, 36, TextAnchor.MiddleCenter, Theme.Outline);

            var ssr = table.WeaponsOf(GachaRarity.SSR);
            var shelf = UIFactory.Rect("Shelf", banner, Vector2.zero, new Vector2(1, 0.66f), new Vector2(24, 20), new Vector2(-24, 0));
            int shown = Mathf.Min(4, ssr.Count);
            for (int i = 0; i < shown; i++)
            {
                var cell = UIFactory.Rect("SSR" + i, shelf, new Vector2(i / (float)shown, 0), new Vector2((i + 1) / (float)shown, 1),
                    new Vector2(8, 0), new Vector2(-8, 0));
                BuildCard(cell, ssr[i], 0, true, ssr[i].displayName, 24);
            }

            pityText = UIFactory.Label(UIFactory.Rect("Pity", content, new Vector2(0, 0.28f), new Vector2(1, 0.43f), Vector2.zero, Vector2.zero),
                "", 32, TextAnchor.MiddleCenter, Color.white);
            pityText.supportRichText = true;

            var single = UIFactory.Rect("Single", content, new Vector2(0, 0.03f), new Vector2(0.48f, 0.27f), Vector2.zero, Vector2.zero);
            singleImage = UIFactory.CreateButton(single, "", 38, Ready, () => DoSummon(1), out singleLabel).GetComponent<Image>();
            singleLabel.supportRichText = true;
            var ten = UIFactory.Rect("Ten", content, new Vector2(0.52f, 0.03f), new Vector2(1, 0.27f), Vector2.zero, Vector2.zero);
            tenImage = UIFactory.CreateButton(ten, "", 38, Theme.ComicRed, () => DoSummon(10), out tenLabel).GetComponent<Image>();
            tenLabel.supportRichText = true;
            ten.localRotation = Quaternion.Euler(0f, 0f, 2f);
        }

        void BuildCollectionPage()
        {
            var weapons = gacha.Table.weapons;
            const int cols = 4;
            int rows = Mathf.Max(1, Mathf.CeilToInt(weapons.Count / (float)cols));

            var summary = UIFactory.Label(UIFactory.Rect("Summary", content, new Vector2(0, 0.9f), Vector2.one, Vector2.zero, Vector2.zero),
                "", 30, TextAnchor.MiddleCenter, Color.white);
            summary.supportRichText = true;
            summary.text = "모은 무기 " + gacha.OwnedCount() + " / " + weapons.Count
                           + "   ·   <color=#ffe04a>공격력 +" + gacha.AttackPercent.ToString("0.#") + "%  체력 +" + gacha.HpPercent.ToString("0.#") + "%</color>";

            var grid = UIFactory.Rect("Grid", content, Vector2.zero, new Vector2(1, 0.89f), Vector2.zero, Vector2.zero);
            // 등급 높은 순서로 보여 줘요
            var sorted = new List<GachaWeapon>(weapons);
            sorted.Sort((a, b) => b.rarity.CompareTo(a.rarity));
            for (int i = 0; i < sorted.Count; i++)
            {
                var w = sorted[i];
                int c = i % cols, r = i / cols;
                var cell = UIFactory.Rect("W" + i, grid,
                    new Vector2(c / (float)cols, 1f - (r + 1) / (float)rows), new Vector2((c + 1) / (float)cols, 1f - r / (float)rows),
                    new Vector2(6, 6), new Vector2(-6, -6));
                int stars = gacha.Stars(w);
                BuildCard(cell, w, stars, stars > 0, stars > 0 ? StarText(stars) : "미보유", 22);

                var button = cell.gameObject.AddComponent<Button>();
                var weapon = w;
                button.onClick.AddListener(() => ShowWeaponInfo(weapon));
            }
        }

        void BuildOddsPage()
        {
            var panel = UIFactory.Rect("Odds", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(panel, Theme.Cream);
            var text = UIFactory.Label(UIFactory.Rect("Text", panel, Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -24)),
                gacha.ProbabilityText(), 27, TextAnchor.UpperLeft, Theme.Outline);
            text.supportRichText = true;
            text.lineSpacing = 1.05f;
        }

        void ShowWeaponInfo(GachaWeapon w)
        {
            int stars = gacha.Stars(w);
            int shownStars = Mathf.Max(1, stars);
            string effect = "공격력 +" + gacha.WeaponAttackPercent(w, shownStars).ToString("0.#") + "%, 체력 +" + gacha.WeaponHpPercent(w, shownStars).ToString("0.#") + "%";
            string msg = "[" + gacha.Table.Info(w.rarity).label + "] " + w.displayName + "\n"
                         + (stars > 0 ? StarText(stars) + "  보유 효과: " + effect : "얻으면 보유 효과: " + effect);
            game.UI.Toast(msg, Color.white);
        }

        // ---------- 글자 갱신 ----------

        void RefreshTexts()
        {
            infoText.text = "보유 다이아 <color=#7fd6ff>" + NumberFormat.Short(game.Save.diamonds) + "</color>"
                            + "   ·   소환 무기 효과 <color=#ffe04a>공격력 +" + gacha.AttackPercent.ToString("0.#") + "%</color>";

            if (pityText != null)
            {
                pityText.text = "SSR 확정까지 <color=#ffe04a>" + gacha.PullsUntilGuarantee + "회</color>"
                                + "   ·   다음 소환 SSR 확률 " + gacha.NextSsrPercent.ToString("0.#") + "%"
                                + "\n<size=26>지금까지 " + game.Save.gachaTotalPulls + "회 소환</size>";
            }
            if (singleLabel != null)
            {
                singleLabel.text = "1회 소환\n<size=30>다이아 " + NumberFormat.Short(gacha.Cost(1)) + "</size>";
                singleImage.color = gacha.CheckSummon(1) == null ? Ready : Locked;
                tenLabel.text = "10회 소환\n<size=30>다이아 " + NumberFormat.Short(gacha.Cost(10)) + "</size>"
                                + (gacha.Table.rules.tenPullGuaranteeSR ? "\n<size=22>SR 이상 1개 확정</size>" : "");
                tenImage.color = gacha.CheckSummon(10) == null ? Theme.ComicRed : Locked;
            }
        }

        // ---------- 소환 ----------

        void DoSummon(int count)
        {
            if (resultLayer != null) return; // 결과 화면이 떠 있는 동안은 무시
            var results = gacha.Summon(count);
            if (results == null) return; // 다이아 부족 등 (토스트로 알려 줘요)
            ShowResults(results, count);
        }

        void ShowResults(List<GachaPull> results, int count)
        {
            resultLayer = UIFactory.Stretch("Result", dim);
            UIFactory.Panel(resultLayer, new Color(0.08f, 0.05f, 0.12f, 0.92f));

            bool gotSsr = false;
            foreach (var p in results) if (p.rarity == GachaRarity.SSR) gotSsr = true;

            UIFactory.TitleLabel(UIFactory.Rect("Title", resultLayer, new Vector2(0, 0.8f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero),
                gotSsr ? "SSR 획득!" : "소환 결과", 72, TextAnchor.MiddleCenter, gotSsr ? Theme.StarYellow : Color.white);

            var cards = new List<RectTransform>();
            if (results.Count == 1)
            {
                var cell = UIFactory.Rect("Card0", resultLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, -230), new Vector2(170, 230));
                cards.Add(cell);
                BuildResultCard(cell, results[0], 32);
            }
            else
            {
                const int cols = 5;
                int rows = Mathf.CeilToInt(results.Count / (float)cols);
                var grid = UIFactory.Rect("Grid", resultLayer, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(30, -300 * rows / 2f), new Vector2(-30, 300 * rows / 2f));
                for (int i = 0; i < results.Count; i++)
                {
                    int c = i % cols, r = i / cols;
                    var cell = UIFactory.Rect("Card" + i, grid,
                        new Vector2(c / (float)cols, 1f - (r + 1) / (float)rows), new Vector2((c + 1) / (float)cols, 1f - r / (float)rows),
                        new Vector2(6, 8), new Vector2(-6, -8));
                    cards.Add(cell);
                    BuildResultCard(cell, results[i], 22);
                }
            }

            var ok = UIFactory.Rect("Ok", resultLayer, new Vector2(0.08f, 0.08f), new Vector2(0.46f, 0.16f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(ok, "확인", 44, Theme.Green, CloseResults, out _);
            var again = UIFactory.Rect("Again", resultLayer, new Vector2(0.54f, 0.08f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero);
            UIFactory.CreateButton(again, "한 번 더 (" + count + "회)", 40, Ready, () => { CloseResults(); DoSummon(count); }, out _);

            StartCoroutine(PopIn(cards, results));
        }

        void CloseResults()
        {
            if (resultLayer != null) Destroy(resultLayer.gameObject);
            resultLayer = null;
        }

        /// <summary>카드가 하나씩 튀어나와요. 배속·히트스톱 영향을 안 받게 실제 시간으로 움직여요.</summary>
        IEnumerator PopIn(List<RectTransform> cards, List<GachaPull> results)
        {
            foreach (var card in cards) card.localScale = Vector3.zero;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                bool ssr = results[i].rarity == GachaRarity.SSR;
                float duration = ssr ? 0.35f : 0.18f;
                for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
                {
                    if (card == null) yield break;
                    float k = t / duration;
                    float s = k < 0.7f ? Mathf.Lerp(0f, 1.18f, k / 0.7f) : Mathf.Lerp(1.18f, 1f, (k - 0.7f) / 0.3f);
                    card.localScale = Vector3.one * s;
                    if (ssr) card.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 25f);
                    yield return null;
                }
                if (card == null) yield break;
                card.localScale = Vector3.one;
                card.localRotation = Quaternion.identity;
                if (ssr) game.UI.Toast("SSR " + results[i].weapon.displayName + "!", Theme.StarYellow);
            }
        }

        // ---------- 카드 ----------

        void BuildResultCard(RectTransform cell, GachaPull pull, int fontSize)
        {
            string bottom = pull.overflow > 0
                ? "돌파 재료 +" + pull.overflow
                : (pull.isNew ? "NEW!" : StarText(pull.stars));
            BuildCard(cell, pull.weapon, pull.stars, true, bottom, fontSize);
            if (pull.rarity == GachaRarity.SSR)
            {
                // SSR 은 뒤에 노란 빛을 깔아요
                var glow = UIFactory.Rect("Glow", cell, Vector2.zero, Vector2.one, new Vector2(-14, -14), new Vector2(14, 14));
                var img = UIFactory.Panel(glow, new Color(1f, 0.88f, 0.3f, 0.55f));
                img.sprite = SpriteFactory.Star;
                img.raycastTarget = false;
                glow.SetAsFirstSibling();
            }
        }

        /// <summary>무기 카드: 등급 색 바탕, 왼쪽 위 등급 글자, 가운데 그림, 아래 이름과 한 줄.</summary>
        void BuildCard(RectTransform cell, GachaWeapon w, int stars, bool owned, string bottomLine, int fontSize)
        {
            var info = gacha.Table.Info(w.rarity);
            var frame = UIFactory.Rect("Frame", cell, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.RoundPanel(frame, owned ? info.color : Locked);

            var iconRect = UIFactory.Rect("Icon", frame, new Vector2(0.12f, 0.38f), new Vector2(0.88f, 0.92f), Vector2.zero, Vector2.zero);
            var sprite = ArtLibrary.Icon(w.id);
            if (sprite == null && !string.IsNullOrEmpty(w.iconId)) sprite = ArtLibrary.Icon(w.iconId);
            if (sprite != null)
            {
                var img = iconRect.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (!owned) img.color = new Color(0.3f, 0.3f, 0.3f, 0.8f); // 아직 없으면 실루엣
            }
            else
            {
                UIFactory.Icon(iconRect, owned ? w.iconColor : new Color(0.4f, 0.4f, 0.4f));
            }

            var badge = UIFactory.Rect("Rarity", frame, new Vector2(0, 0.84f), new Vector2(0.55f, 1f), new Vector2(6, -4), new Vector2(0, -4));
            UIFactory.TitleLabel(badge, info.label, fontSize + 4, TextAnchor.UpperLeft, Color.white);

            UIFactory.TitleLabel(UIFactory.Rect("Name", frame, new Vector2(0, 0.17f), new Vector2(1, 0.38f), new Vector2(6, 0), new Vector2(-6, 0)),
                w.displayName, fontSize, TextAnchor.MiddleCenter, Color.white);
            var line = UIFactory.Label(UIFactory.Rect("Line", frame, new Vector2(0, 0.02f), new Vector2(1, 0.18f), new Vector2(6, 4), new Vector2(-6, 0)),
                bottomLine, fontSize - 2, TextAnchor.MiddleCenter, Theme.StarYellow);
            line.supportRichText = true;
        }

        string StarText(int stars)
        {
            int max = gacha.Table.maxStars;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < stars ? '★' : '☆');
            return sb.ToString();
        }
    }
}
