using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 주말 던전 창. 토(다이아)/일(골드) 던전, 오늘 남은 입장 횟수, 이번 주 다이아 한도, 단계 선택, 입장/소탕 버튼.
    /// 오늘 요일의 던전만 들어갈 수 있어요. (요일 던전 창과 같은 모양)
    /// </summary>
    public class WeekendDungeonPopup : MonoBehaviour
    {
        GameManager game;
        WeekendDungeonManager dungeons;
        WeekendDungeonTable table;

        WeekendDungeonData selected;
        int selectedTier = 1;

        Text entriesText, capText, testText, detailText, tierText, enterLabel, sweepLabel;
        Image enterImage, sweepImage;
        readonly List<(WeekendDungeonData data, Image image, Text label)> rows = new List<(WeekendDungeonData, Image, Text)>();

        static readonly Color BoxColor = new Color(0.15f, 0.16f, 0.22f);
        static readonly Color RowOff = new Color(0.20f, 0.21f, 0.27f);
        static readonly Color Ready = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color SweepReady = new Color(0.30f, 0.60f, 0.95f);
        static readonly Color Locked = new Color(0.35f, 0.35f, 0.4f);

        public static WeekendDungeonPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("WeekendDungeonPopup", canvasRoot);
            UIFactory.Panel(dim, new Color(0f, 0f, 0f, 0.7f)); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<WeekendDungeonPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim)
        {
            game = owner;
            dungeons = game.WeekendDungeon;
            table = game.Config.weekendDungeons;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -680), new Vector2(480, 680));
            UIFactory.Panel(box, BoxColor);

            UIFactory.Label(Area(box, 0.92f, 1f), "주말 던전", 64, TextAnchor.MiddleCenter, Color.white);
            entriesText = UIFactory.Label(Area(box, 0.86f, 0.92f), "", 38, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            capText = UIFactory.Label(Area(box, 0.80f, 0.86f), "", 36, TextAnchor.MiddleCenter, new Color(0.55f, 0.85f, 1f));

            // 토 / 일 목록
            var days = new[] { System.DayOfWeek.Saturday, System.DayOfWeek.Sunday };
            float top = 0.79f, rowH = 0.10f;
            for (int i = 0; i < days.Length; i++)
            {
                var data = table.ForDay(days[i]);
                if (data == null) continue;
                var rt = UIFactory.Rect("Row" + i, box, new Vector2(0, top - rowH * (i + 1)), new Vector2(1, top - rowH * i),
                    new Vector2(30, 6), new Vector2(-30, -6));
                var button = UIFactory.CreateButton(rt, "", 38, RowOff, () => Select(data), out var label);
                label.alignment = TextAnchor.MiddleLeft;
                label.supportRichText = true;
                rows.Add((data, button.GetComponent<Image>(), label));
            }

            // 테스트 요일 안내 (에디터 메뉴로 요일을 바꿨을 때만 보임)
            testText = UIFactory.Label(Area(box, 0.50f, 0.58f), "", 32, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.4f));

            detailText = UIFactory.Label(Area(box, 0.30f, 0.49f), "", 38, TextAnchor.MiddleCenter, Color.white);
            detailText.supportRichText = true;

            // 단계 선택  <  N단계  >
            var tierRow = Area(box, 0.205f, 0.295f);
            UIFactory.CreateButton(UIFactory.Rect("Prev", tierRow, new Vector2(0.05f, 0), new Vector2(0.25f, 1), Vector2.zero, Vector2.zero),
                "<", 56, RowOff, () => ChangeTier(-1), out _);
            tierText = UIFactory.Label(UIFactory.Rect("Tier", tierRow, new Vector2(0.25f, 0), new Vector2(0.75f, 1), Vector2.zero, Vector2.zero),
                "", 48, TextAnchor.MiddleCenter, Color.white);
            UIFactory.CreateButton(UIFactory.Rect("Next", tierRow, new Vector2(0.75f, 0), new Vector2(0.95f, 1), Vector2.zero, Vector2.zero),
                ">", 56, RowOff, () => ChangeTier(1), out _);

            // 입장 / 소탕 / 닫기
            var buttons = Area(box, 0.04f, 0.175f);
            var enter = UIFactory.CreateButton(UIFactory.Rect("Enter", buttons, new Vector2(0f, 0), new Vector2(0.36f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "입장", 46, Ready, OnEnter, out enterLabel);
            enterImage = enter.GetComponent<Image>();
            var sweep = UIFactory.CreateButton(UIFactory.Rect("Sweep", buttons, new Vector2(0.36f, 0), new Vector2(0.72f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "소탕", 46, SweepReady, OnSweep, out sweepLabel);
            sweepImage = sweep.GetComponent<Image>();
            UIFactory.CreateButton(UIFactory.Rect("Close", buttons, new Vector2(0.72f, 0), new Vector2(1f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "닫기", 46, Locked, Close, out _);

            // 처음엔 오늘 던전을 고르고, 열린 가장 높은 단계로
            selected = dungeons.TodayDungeon;
            selectedTier = dungeons.MaxUnlockedTier;

            dungeons.Changed += Refresh;
            game.Changed += Refresh;
            GameClock.DayChanged += OnDayChanged;
            Refresh();
        }

        void OnDestroy()
        {
            if (dungeons != null) dungeons.Changed -= Refresh;
            if (game != null) game.Changed -= Refresh;
            GameClock.DayChanged -= OnDayChanged;
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void OnDayChanged()
        {
            selected = dungeons.TodayDungeon;
            Refresh();
        }

        void Select(WeekendDungeonData data)
        {
            if (!dungeons.IsOpen(data))
            {
                game.UI.Toast(GameClock.KoreanDay(data.day) + "요일에만 열려요", Color.white);
                return;
            }
            selected = data;
            Refresh();
        }

        void ChangeTier(int delta)
        {
            int next = Mathf.Clamp(selectedTier + delta, 1, dungeons.MaxTier);
            if (next > dungeons.MaxUnlockedTier)
            {
                game.UI.Toast(next + "단계는 스테이지 " + game.Config.stageTable.StageLabel(dungeons.UnlockStage(next)) + " 도달 시 열려요", Color.white);
                return;
            }
            selectedTier = next;
            Refresh();
        }

        void OnEnter()
        {
            if (selected == null) return;
            if (dungeons.Enter(selected, selectedTier)) Close();
        }

        void OnSweep()
        {
            if (selected == null) return;
            dungeons.Sweep(selected, selectedTier);
        }

        void Close() => Destroy(gameObject);

        void Refresh()
        {
            int left = dungeons.EntriesLeft;
            var reset = dungeons.TimeUntilReset;
            entriesText.text = "오늘 남은 입장  " + left + "/" + dungeons.EntriesPerDay
                               + "   (초기화까지 " + (int)reset.TotalHours + "시간 " + reset.Minutes + "분)";
            capText.text = "이번 주 다이아  " + NumberFormat.Short(dungeons.DiamondsEarnedThisWeek)
                           + " / " + NumberFormat.Short(dungeons.WeeklyDiamondCap) + "  (월요일 초기화)";
            testText.text = GameClock.IsOverridden
                ? "[테스트] 오늘을 " + GameClock.KoreanDay(GameClock.Today) + "요일로 보고 있어요\n메뉴 IdleGacha > 테스트 요일 > 실제 날짜로 를 누르면 돌아와요"
                : "";

            foreach (var row in rows)
            {
                var d = row.data;
                bool open = dungeons.IsOpen(d);
                bool isSelected = d == selected;
                string dayTag = "[" + GameClock.KoreanDay(d.day) + "] ";
                row.label.text = "  " + dayTag + d.displayName + "  ·  " + d.RewardName + " 보상"
                                 + (open ? "" : "  <color=#888888>(잠김)</color>");
                row.label.color = open ? Color.white : new Color(0.6f, 0.6f, 0.65f);
                var c = open ? d.themeColor * 0.55f : RowOff;
                if (isSelected) c = d.themeColor * 0.85f;
                c.a = 1f;
                row.image.color = c;
            }

            if (selected == null)
            {
                detailText.text = "주말 던전은 토·일요일에 열려요\n토: 다이아   ·   일: 골드";
                tierText.text = "-";
                SetButton(enterImage, enterLabel, "입장", false, Ready);
                SetButton(sweepImage, sweepLabel, "소탕", false, SweepReady);
                return;
            }

            int best = dungeons.BestClearedTier(selected);
            double baseReward = dungeons.BaseReward(selected, selectedTier);
            double reward = dungeons.RewardFor(selected, selectedTier);
            string rewardText = selected.RewardName + " +" + NumberFormat.Short(reward);
            if (reward < baseReward) rewardText += "  <color=#ff9999>(주간 한도 적용)</color>";
            detailText.text = "<b>" + selected.displayName + " " + selectedTier + "단계</b>\n"
                              + "보상: " + rewardText + "\n"
                              + "최고 클리어 " + (best > 0 ? best + "단계" : "없음");
            tierText.text = selectedTier + "단계 / " + dungeons.MaxUnlockedTier;

            SetButton(enterImage, enterLabel, "입장", dungeons.CheckEnter(selected, selectedTier) == null, Ready);
            SetButton(sweepImage, sweepLabel, "소탕", dungeons.CheckSweep(selected, selectedTier) == null, SweepReady);
        }

        static void SetButton(Image image, Text label, string text, bool enabled, Color color)
        {
            label.text = text;
            image.color = enabled ? color : Locked;
            // 비활성이어도 눌리게 두어서, 누르면 이유를 토스트로 보여 줍니다.
        }
    }
}
