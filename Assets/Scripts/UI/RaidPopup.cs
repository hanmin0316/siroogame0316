using System.Text;
using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 레이드 창. 이번 주 남은 입장 횟수, 시즌(랭킹) 상태, 피해량 단계별 보상표, 도전/소탕/랭킹/닫기 버튼.
    /// </summary>
    public class RaidPopup : MonoBehaviour
    {
        GameManager game;
        RaidManager raid;
        RectTransform canvasRoot;

        Text entriesText, seasonText, testText, detailText, tiersText, enterLabel, sweepLabel, rankLabel;
        Image enterImage, sweepImage, rankImage;
        RaidRankingPopup rankingPopup;

        static readonly Color BoxColor = Theme.PopupBox;
        static readonly Color Ready = Theme.Orange;
        static readonly Color SweepReady = Theme.Blue;
        static readonly Color RankColor = Theme.Purple;
        static readonly Color ClaimColor = Theme.Green;
        static readonly Color Locked = Theme.Locked;

        public static RaidPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("RaidPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<RaidPopup>();
            popup.Build(game, dim, canvasRoot);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim, RectTransform root)
        {
            game = owner;
            raid = game.Raid;
            canvasRoot = root;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -700), new Vector2(480, 700));
            UIFactory.RoundPanel(box, BoxColor);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(Area(box, 0.925f, 1f), raid.Raid.displayName, 60, TextAnchor.MiddleCenter, Color.white);
            entriesText = UIFactory.Label(Area(box, 0.875f, 0.925f), "", 36, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            seasonText = UIFactory.Label(Area(box, 0.79f, 0.875f), "", 34, TextAnchor.MiddleCenter, new Color(0.85f, 0.75f, 1f));
            seasonText.supportRichText = true;
            testText = UIFactory.Label(Area(box, 0.75f, 0.79f), "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.4f));
            detailText = UIFactory.Label(Area(box, 0.64f, 0.75f), "", 34, TextAnchor.MiddleCenter, Color.white);
            detailText.supportRichText = true;

            UIFactory.Label(Area(box, 0.595f, 0.64f), "피해량 단계별 보상 (한 판 기준)", 34, TextAnchor.MiddleCenter, new Color(0.8f, 0.8f, 0.85f));
            tiersText = UIFactory.Label(Area(box, 0.19f, 0.595f), "", 25, TextAnchor.UpperCenter, Color.white);
            tiersText.supportRichText = true;

            // 도전 / 소탕 / 랭킹 / 닫기
            var buttons = Area(box, 0.035f, 0.165f);
            enterImage = MakeButton(buttons, 0f, 0.27f, "도전", Ready, OnEnter, out enterLabel);
            sweepImage = MakeButton(buttons, 0.27f, 0.52f, "소탕", SweepReady, OnSweep, out sweepLabel);
            rankImage = MakeButton(buttons, 0.52f, 0.77f, "랭킹", RankColor, OpenRanking, out rankLabel);
            MakeButton(buttons, 0.77f, 1f, "닫기", Locked, Close, out _);

            raid.Changed += Refresh;
            game.Changed += Refresh;
            GameClock.DayChanged += Refresh;
            Refresh();
        }

        Image MakeButton(RectTransform parent, float xMin, float xMax, string text, Color color, UnityEngine.Events.UnityAction onClick, out Text label)
        {
            var rt = UIFactory.Rect(text, parent, new Vector2(xMin, 0), new Vector2(xMax, 1), new Vector2(6, 0), new Vector2(-6, 0));
            return UIFactory.CreateButton(rt, text, 42, color, onClick, out label).GetComponent<Image>();
        }

        void OnDestroy()
        {
            if (raid != null) raid.Changed -= Refresh;
            if (game != null) game.Changed -= Refresh;
            GameClock.DayChanged -= Refresh;
            if (rankingPopup != null) Destroy(rankingPopup.gameObject);
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(30, 0), new Vector2(-30, 0));
        }

        void OnEnter()
        {
            if (raid.Enter()) Close();
        }

        void OnSweep() => raid.Sweep();

        void OpenRanking()
        {
            if (rankingPopup == null) rankingPopup = RaidRankingPopup.Open(game, canvasRoot);
        }

        void Close() => Destroy(gameObject);

        void Refresh()
        {
            var data = raid.Raid;
            var reset = raid.TimeUntilWeeklyReset;
            entriesText.text = "이번 주 남은 입장  " + raid.EntriesLeft + "/" + raid.EntriesPerWeek
                               + "   (월요일 초기화까지 " + reset.Days + "일 " + reset.Hours + "시간)";

            var board = raid.CurrentBoard();
            int myRank = RaidManager.MyRank(board);
            string season;
            if (raid.IsSettlementDay)
            {
                season = "<b>오늘은 랭킹 정산일 (일요일)</b>  ·  레이드는 쉬어요\n"
                         + "이번 시즌 최종 " + myRank + "위 / " + raid.PlayerCount(board, false) + "명";
            }
            else
            {
                var end = raid.TimeUntilSeasonEnd;
                season = "시즌 진행 중 (월~토)  ·  마감까지 " + end.Days + "일 " + end.Hours + "시간\n"
                         + "내 누적 피해량 " + NumberFormat.Short(raid.SeasonScore) + "  ·  현재 " + myRank + "위 / " + raid.PlayerCount(board, false) + "명";
            }
            if (raid.ClaimableSeason != null) season += "\n<color=#7dffa0>받을 랭킹 보상이 있어요! [랭킹] 을 눌러 주세요</color>";
            seasonText.text = season;

            var notes = new StringBuilder();
            if (GameClock.IsOverridden) notes.Append("[테스트] 오늘을 " + GameClock.KoreanDay(GameClock.Today) + "요일로 보고 있어요  ");
            if (RaidManager.DebugIgnoreUnlock) notes.Append("[테스트] 스테이지 조건 무시 중");
            testText.text = notes.ToString();

            if (!raid.IsUnlocked)
            {
                detailText.text = "<color=#ff9999>스테이지 " + game.Config.stageTable.StageLabel(data.unlockStage) + " 도달 시 열려요</color>\n"
                                  + "제한 시간 " + data.timeLimitSeconds.ToString("0") + "초 동안 보스에게 준 피해량으로 보상을 받아요";
            }
            else
            {
                int best = raid.BestTier;
                detailText.text = "제한 시간 <b>" + data.timeLimitSeconds.ToString("0") + "초</b> · 보스에게 준 피해량으로 보상\n"
                                  + "최고 기록 " + (raid.BestDamage > 0 ? NumberFormat.Short(raid.BestDamage) + " (" + best + "단계)" : "없음");
            }

            var sb = new StringBuilder();
            int bestTier = raid.BestTier;
            for (int i = 0; i < data.tiers.Count; i++)
            {
                var t = data.tiers[i];
                int tier = i + 1;
                string line = tier + "단계   " + NumberFormat.Short(t.damage) + " 이상   다이아 " + t.diamonds + " · 돌파 재료 " + t.material;
                if (tier == data.ImmortalTier) line += "  <color=#ff7de0>★불사</color>";
                if (tier == bestTier) line = "<color=#ffd84d>" + line + "  ← 최고</color>";
                else if (tier > bestTier) line = "<color=#9a9aa8>" + line + "</color>";
                sb.Append(line).Append('\n');
            }
            if (data.ImmortalTier > 0)
                sb.Append("<color=#ff7de0>★" + data.ImmortalTier + "단계부터 보스가 죽지 않아요. 피해량이 끝없이 쌓여 랭킹 점수가 돼요</color>");
            tiersText.text = sb.ToString();

            SetButton(enterImage, raid.CheckEnter() == null, Ready);
            SetButton(sweepImage, raid.CheckSweep() == null, SweepReady);
            rankImage.color = raid.ClaimableSeason != null ? ClaimColor : RankColor;
            rankLabel.text = raid.ClaimableSeason != null ? "보상!" : "랭킹";
        }

        static void SetButton(Image image, bool enabled, Color color)
        {
            // 비활성이어도 눌리게 두어서, 누르면 이유를 토스트로 보여 줍니다.
            image.color = enabled ? color : Locked;
        }
    }
}
