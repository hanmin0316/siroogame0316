using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 요일 던전 창. 월~금 던전 목록, 오늘 남은 입장 횟수, 단계 선택, 입장/소탕 버튼.
    /// 오늘 요일의 던전만 들어갈 수 있어요.
    /// </summary>
    public class DailyDungeonPopup : MonoBehaviour
    {
        GameManager game;
        DailyDungeonManager dungeons;
        DailyDungeonTable table;

        DailyDungeonData selected;
        int selectedTier = 1;

        Text entriesText, detailText, tierText, enterLabel, sweepLabel;
        Image enterImage, sweepImage;
        readonly List<(DailyDungeonData data, Image image, Text label)> rows = new List<(DailyDungeonData, Image, Text)>();

        static readonly Color BoxColor = new Color(0.15f, 0.16f, 0.22f);
        static readonly Color RowOff = new Color(0.20f, 0.21f, 0.27f);
        static readonly Color Ready = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color SweepReady = new Color(0.30f, 0.60f, 0.95f);
        static readonly Color Locked = new Color(0.35f, 0.35f, 0.4f);

        public static DailyDungeonPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("DailyDungeonPopup", canvasRoot);
            UIFactory.Panel(dim, new Color(0f, 0f, 0f, 0.7f)); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<DailyDungeonPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim)
        {
            game = owner;
            dungeons = game.DailyDungeon;
            table = game.Config.dailyDungeons;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -680), new Vector2(480, 680));
            UIFactory.Panel(box, BoxColor);

            UIFactory.Label(Area(box, 0.92f, 1f), "요일 던전", 64, TextAnchor.MiddleCenter, Color.white);
            entriesText = UIFactory.Label(Area(box, 0.86f, 0.92f), "", 38, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));

            // 월~금 목록
            var days = new[] { System.DayOfWeek.Monday, System.DayOfWeek.Tuesday, System.DayOfWeek.Wednesday, System.DayOfWeek.Thursday, System.DayOfWeek.Friday };
            float top = 0.85f, rowH = 0.082f;
            for (int i = 0; i < days.Length; i++)
            {
                var data = table.ForDay(days[i]);
                if (data == null) continue;
                var rt = UIFactory.Rect("Row" + i, box, new Vector2(0, top - rowH * (i + 1)), new Vector2(1, top - rowH * i),
                    new Vector2(30, 6), new Vector2(-30, -6));
                var button = UIFactory.CreateButton(rt, "", 36, RowOff, () => Select(data), out var label);
                label.alignment = TextAnchor.MiddleLeft;
                label.supportRichText = true;
                rows.Add((data, button.GetComponent<Image>(), label));
            }

            detailText = UIFactory.Label(Area(box, 0.30f, 0.43f), "", 38, TextAnchor.MiddleCenter, Color.white);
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
            if (selected == null && table.openAllDaysForTesting && rows.Count > 0) selected = rows[0].data;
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

        void OnDayChanged()
        {
            selected = dungeons.TodayDungeon;
            if (selected == null && table.openAllDaysForTesting && rows.Count > 0) selected = rows[0].data;
            Refresh();
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void Select(DailyDungeonData data)
        {
            if (!dungeons.IsOpen(data))
            {
                game.UI.Toast(DailyDungeonManager.KoreanDay(data.day) + "요일에만 열려요", Color.white);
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

            foreach (var row in rows)
            {
                var d = row.data;
                bool open = dungeons.IsOpen(d);
                bool isSelected = d == selected;
                string owned = NumberFormat.Short(game.GetMaterial(d.materialId));
                string dayTag = "[" + DailyDungeonManager.KoreanDay(d.day) + "] ";
                row.label.text = "  " + dayTag + d.displayName + "  ·  " + d.materialName + " " + owned + "개"
                                 + (open ? "" : "  <color=#888888>(잠김)</color>");
                row.label.color = open ? Color.white : new Color(0.6f, 0.6f, 0.65f);
                var c = open ? d.themeColor * 0.55f : RowOff;
                if (isSelected) c = d.themeColor * 0.85f;
                c.a = 1f;
                row.image.color = c;
            }

            if (selected == null)
            {
                detailText.text = DailyDungeonManager.IsWeekday(dungeons.Today)
                    ? "오늘 열린 요일 던전이 없어요"
                    : "주말에는 요일 던전이 쉬어요\n주말 던전을 이용해 주세요";
                tierText.text = "-";
                SetButton(enterImage, enterLabel, "입장", false, Ready);
                SetButton(sweepImage, sweepLabel, "소탕", false, SweepReady);
                return;
            }

            int best = dungeons.BestClearedTier(selected);
            double reward = selected.Reward(selectedTier);
            detailText.text = "<b>" + selected.displayName + " " + selectedTier + "단계</b>\n"
                              + "보상: " + selected.materialName + " +" + NumberFormat.Short(reward)
                              + "   ·   최고 클리어 " + (best > 0 ? best + "단계" : "없음");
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
