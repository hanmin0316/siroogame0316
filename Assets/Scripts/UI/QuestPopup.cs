using System;
using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 출석 · 퀘스트 창. 위쪽 탭: 출석 / 일일 / 주간 / 월간.
    /// 출석: 28칸 출석부 + 오늘 보상 받기. 퀘스트: 목록(진행 막대, 보상, 받기 버튼) + 모두 받기.
    /// 받을 수 있는 게 있는 탭에는 빨간 점이 떠요.
    /// </summary>
    public class QuestPopup : MonoBehaviour
    {
        public enum Tab { Attendance, Daily, Weekly, Monthly }

        GameManager game;
        QuestManager quests;
        Tab tab;

        RectTransform content;
        Text infoText;
        Button claimAllButton;
        Image claimAllImage;
        Text claimAllLabel;
        readonly List<(Tab tab, Image image, GameObject dot)> tabs = new List<(Tab, Image, GameObject)>();

        bool dirty;
        float refreshTimer;

        static readonly string[] TabNames = { "출석", "일일", "주간", "월간" };
        static readonly Color TabOn = Theme.Yellow;
        static readonly Color TabOff = Theme.PopupRow;
        static readonly Color Ready = Theme.Green;
        static readonly Color Locked = Theme.Locked;

        public static QuestPopup Open(GameManager game, RectTransform canvasRoot, Tab startTab)
        {
            var dim = UIFactory.Stretch("QuestPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<QuestPopup>();
            popup.Build(game, dim, startTab);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim, Tab startTab)
        {
            game = owner;
            quests = game.Quests;
            quests.CheckReset();

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-500, -780), new Vector2(500, 780));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -120), new Vector2(-30, -20)),
                "출석 · 퀘스트", 60, TextAnchor.MiddleCenter, Color.white);

            // 탭 4개
            var tabRow = UIFactory.Rect("Tabs", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -240), new Vector2(-30, -130));
            for (int i = 0; i < TabNames.Length; i++)
            {
                var t = (Tab)i;
                float w = 1f / TabNames.Length;
                var rt = UIFactory.Rect("Tab" + i, tabRow, new Vector2(i * w, 0), new Vector2((i + 1) * w, 1), new Vector2(6, 0), new Vector2(-6, 0));
                var button = UIFactory.CreateButton(rt, TabNames[i], 40, TabOff, () => SelectTab(t), out _);
                tabs.Add((t, button.GetComponent<Image>(), Dot(rt)));
            }

            infoText = UIFactory.Label(UIFactory.Rect("Info", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -310), new Vector2(-30, -245)),
                "", 32, TextAnchor.MiddleCenter, Theme.CreamDeep);
            infoText.supportRichText = true;

            content = UIFactory.Rect("Content", box, Vector2.zero, Vector2.one, new Vector2(30, 160), new Vector2(-30, -320));

            // 아래: 모두 받기 / 닫기
            var bottom = UIFactory.Rect("Bottom", box, Vector2.zero, new Vector2(1, 0), new Vector2(30, 30), new Vector2(-30, 140));
            claimAllButton = UIFactory.CreateButton(UIFactory.Rect("ClaimAll", bottom, Vector2.zero, new Vector2(0.62f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "모두 받기", 44, Ready, OnClaimAll, out claimAllLabel);
            claimAllImage = claimAllButton.GetComponent<Image>();
            UIFactory.CreateButton(UIFactory.Rect("Close", bottom, new Vector2(0.62f, 0), Vector2.one, new Vector2(6, 0), new Vector2(-6, 0)),
                "닫기", 44, Theme.ComicRed, Close, out _);

            quests.Changed += MarkDirty;
            game.Changed += MarkDirty;
            GameClock.DayChanged += MarkDirty;
            SelectTab(startTab);
        }

        void OnDestroy()
        {
            if (quests != null) quests.Changed -= MarkDirty;
            if (game != null) game.Changed -= MarkDirty;
            GameClock.DayChanged -= MarkDirty;
        }

        /// <summary>몬스터를 잡을 때마다 다시 그리지 않도록 모아서 0.3초에 한 번만 갱신해요.</summary>
        void MarkDirty() => dirty = true;

        void Update()
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.3f;
            if (dirty)
            {
                dirty = false;
                Rebuild();
            }
            else UpdateInfo(); // 남은 시간 글자만
        }

        void Close() => Destroy(gameObject);

        void SelectTab(Tab t)
        {
            tab = t;
            Rebuild();
        }

        static GameObject Dot(RectTransform parent)
        {
            var rt = UIFactory.Rect("Dot", parent, Vector2.one, Vector2.one, new Vector2(-38, -30), new Vector2(6, 14));
            var img = UIFactory.Panel(rt, Theme.ComicRed);
            img.sprite = SpriteFactory.OutlinedCircle;
            img.preserveAspect = true;
            img.raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Mark", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "!", 28, TextAnchor.MiddleCenter, Color.white);
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        // ---------- 그리기 ----------

        void Rebuild()
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);

            foreach (var t in tabs)
            {
                t.image.color = t.tab == tab ? TabOn : TabOff;
                bool claimable = t.tab == Tab.Attendance ? quests.CanClaimAttendance : quests.ClaimableCount(PeriodOf(t.tab)) > 0;
                t.dot.SetActive(claimable);
            }

            if (tab == Tab.Attendance) BuildAttendance();
            else BuildQuestList(PeriodOf(tab));
            UpdateInfo();
        }

        static QuestPeriod PeriodOf(Tab t) => t == Tab.Weekly ? QuestPeriod.Weekly : t == Tab.Monthly ? QuestPeriod.Monthly : QuestPeriod.Daily;

        void UpdateInfo()
        {
            if (tab == Tab.Attendance)
            {
                var left = quests.TimeUntilReset(QuestPeriod.Daily);
                infoText.text = quests.CanClaimAttendance
                    ? "오늘 출석 보상을 받을 수 있어요!"
                    : "다음 출석까지 " + Remain(left);
                claimAllImage.color = quests.CanClaimAttendance ? Ready : Locked;
                claimAllLabel.text = quests.CanClaimAttendance ? "출석 보상 받기" : "내일 또 만나요";
            }
            else
            {
                var period = PeriodOf(tab);
                string reset = period == QuestPeriod.Daily ? "매일 0시" : period == QuestPeriod.Weekly ? "매주 월요일 0시" : "매달 1일 0시";
                infoText.text = reset + " 초기화 (한국 시간)  ·  남은 시간 " + Remain(quests.TimeUntilReset(period));
                claimAllImage.color = quests.ClaimableCount(period) > 0 ? Ready : Locked;
                claimAllLabel.text = "모두 받기";
            }
        }

        static string Remain(TimeSpan t)
        {
            if (t.TotalDays >= 1) return (int)t.TotalDays + "일 " + t.Hours + "시간";
            return t.Hours + "시간 " + t.Minutes + "분";
        }

        void BuildAttendance()
        {
            int days = quests.AttendanceDays;
            const int cols = 7;
            int rows = Mathf.CeilToInt(days / (float)cols);
            int today = quests.AttendanceToday;
            bool canClaim = quests.CanClaimAttendance;
            var table = game.Config.quests;

            UIFactory.Label(UIFactory.Rect("Help", content, new Vector2(0, 1), Vector2.one, new Vector2(0, -70), Vector2.zero),
                "하루에 한 칸씩! 이어서 오지 않아도 칸은 그대로 남아요", 30, TextAnchor.MiddleCenter, Color.white);

            var grid = UIFactory.Rect("Grid", content, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -80));
            for (int i = 0; i < days; i++)
            {
                int day = i + 1;
                int r = i / cols, c = i % cols;
                float x0 = c / (float)cols, x1 = (c + 1) / (float)cols;
                float y1 = 1f - r / (float)rows, y0 = 1f - (r + 1) / (float)rows;
                var cell = UIFactory.Rect("Day" + day, grid, new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(5, 5), new Vector2(-5, -5));

                var info = table.attendance[i];
                bool claimed = quests.IsAttendanceClaimed(day);
                bool isToday = canClaim && day == today;
                Color bg = claimed ? Theme.Locked : isToday ? Theme.StarYellow : info.highlight ? Theme.Purple : Theme.CreamDeep;
                var img = UIFactory.RoundPanel(cell, bg);
                if (isToday)
                {
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = img;
                    button.onClick.AddListener(OnClaimAttendance);
                }

                Color ink = claimed ? Color.white : info.highlight && !isToday ? Color.white : Theme.Outline;
                UIFactory.TitleLabel(UIFactory.Rect("Num", cell, new Vector2(0, 0.62f), Vector2.one, new Vector2(4, 0), new Vector2(-8, -6)),
                    day + "일", 30, TextAnchor.MiddleCenter, ink);
                var reward = UIFactory.Label(UIFactory.Rect("Reward", cell, Vector2.zero, new Vector2(1, 0.62f), new Vector2(6, 10), new Vector2(-10, 0)),
                    claimed ? "받음" : ShortReward(info.rewards), 22, TextAnchor.MiddleCenter, ink);
                reward.resizeTextForBestFit = true;
                reward.resizeTextMinSize = 14;
                reward.resizeTextMaxSize = 22;
                reward.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        /// <summary>출석 칸에 들어갈 짧은 보상 글자 (첫 보상 + 나머지 개수).</summary>
        string ShortReward(List<QuestReward> rewards)
        {
            if (rewards == null || rewards.Count == 0) return "";
            string first = quests.RewardText(rewards[0]);
            return rewards.Count > 1 ? first + "\n외 " + (rewards.Count - 1) + "개" : first;
        }

        void BuildQuestList(QuestPeriod period)
        {
            var list = new List<QuestData>(quests.Quests(period));
            // 받을 수 있는 것 → 진행 중 → 받은 것 순서
            list.Sort((a, b) => Order(a).CompareTo(Order(b)));
            int slots = Mathf.Max(8, list.Count);
            float rowH = 1f / slots;
            for (int i = 0; i < list.Count; i++)
            {
                var row = UIFactory.Rect("Quest" + i, content, new Vector2(0, 1f - rowH * (i + 1)), new Vector2(1, 1f - rowH * i),
                    new Vector2(0, 5), new Vector2(0, -5));
                BuildQuestRow(row, list[i]);
            }
        }

        int Order(QuestData q)
        {
            int index = game.Config.quests.quests.IndexOf(q);
            if (quests.CanClaim(q)) return index;
            if (!quests.IsClaimed(q)) return 1000 + index;
            return 2000 + index;
        }

        void BuildQuestRow(RectTransform row, QuestData q)
        {
            bool claimed = quests.IsClaimed(q);
            bool canClaim = quests.CanClaim(q);
            int progress = quests.Progress(q), target = quests.Target(q);

            UIFactory.RoundPanel(row, claimed ? Theme.Locked : q.type == QuestEvent.ClearAll ? Theme.Purple : Theme.CreamDeep);
            Color ink = claimed || q.type == QuestEvent.ClearAll ? Color.white : Theme.Outline;

            var name = UIFactory.TitleLabel(UIFactory.Rect("Name", row, new Vector2(0, 0.52f), new Vector2(0.72f, 1), new Vector2(20, 0), new Vector2(0, -8)),
                q.displayName, 32, TextAnchor.MiddleLeft, ink);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 20;
            name.resizeTextMaxSize = 32;

            // 진행 막대 + 숫자
            var bar = UIFactory.Rect("Bar", row, new Vector2(0, 0.12f), new Vector2(0.4f, 0.46f), new Vector2(20, 0), new Vector2(0, 0));
            var bg = UIFactory.Panel(bar, Theme.Outline);
            bg.sprite = SpriteFactory.RoundedPanel;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            float ratio = Mathf.Clamp01(progress / (float)Mathf.Max(1, target));
            if (ratio > 0.001f)
            {
                var fill = UIFactory.Rect("Fill", bar, Vector2.zero, new Vector2(ratio, 1), new Vector2(4, 4), new Vector2(-4, -4));
                var fillImg = UIFactory.Panel(fill, Theme.StarYellow);
                fillImg.sprite = SpriteFactory.RoundedPanel;
                fillImg.type = Image.Type.Sliced;
                fillImg.raycastTarget = false;
            }
            UIFactory.Label(UIFactory.Rect("Count", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                progress.ToString("N0") + " / " + target.ToString("N0"), 22, TextAnchor.MiddleCenter, Color.white);

            var reward = UIFactory.Label(UIFactory.Rect("Reward", row, new Vector2(0.4f, 0.08f), new Vector2(0.72f, 0.5f), new Vector2(12, 0), new Vector2(0, 0)),
                quests.RewardText(q.rewards), 24, TextAnchor.MiddleLeft, ink);
            reward.resizeTextForBestFit = true;
            reward.resizeTextMinSize = 14;
            reward.resizeTextMaxSize = 24;
            reward.verticalOverflow = VerticalWrapMode.Truncate;

            string label = claimed ? "완료" : canClaim ? "받기" : "진행 중";
            var rt = UIFactory.Rect("Claim", row, new Vector2(0.72f, 0.1f), new Vector2(1, 0.9f), new Vector2(8, 0), new Vector2(-14, 0));
            var button = UIFactory.CreateButton(rt, label, 34, canClaim ? Ready : Locked, () => quests.Claim(q), out _);
            button.interactable = canClaim || !claimed; // 진행 중이어도 누르면 남은 횟수를 알려 줘요
        }

        // ---------- 버튼 ----------

        void OnClaimAttendance() => quests.ClaimAttendance();

        void OnClaimAll()
        {
            if (tab == Tab.Attendance) quests.ClaimAttendance();
            else quests.ClaimAll(PeriodOf(tab));
        }
    }
}
