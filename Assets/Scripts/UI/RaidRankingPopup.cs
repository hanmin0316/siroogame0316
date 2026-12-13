using System.Collections.Generic;
using System.Text;
using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 레이드 주간 랭킹 창. 월~토는 시즌 진행 중 순위, 일요일은 정산(최종 순위 + 보상 받기).
    /// 지금은 서버가 없어서 다른 참가자는 가상의 경쟁자예요 (RaidRanking.cs 참고).
    /// </summary>
    public class RaidRankingPopup : MonoBehaviour
    {
        const int TopRows = 10;

        GameManager game;
        RaidManager raid;

        Text statusText, boardText, rewardsText, claimText;
        Image claimImage;

        static readonly Color BoxColor = Theme.PopupBox;
        static readonly Color ClaimReady = Theme.Green;
        static readonly Color Locked = Theme.Locked;

        public static RaidRankingPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("RaidRankingPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim);
            var popup = dim.gameObject.AddComponent<RaidRankingPopup>();
            popup.Build(game, dim);
            return popup;
        }

        void Build(GameManager owner, RectTransform dim)
        {
            game = owner;
            raid = game.Raid;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -720), new Vector2(480, 720));
            UIFactory.RoundPanel(box, BoxColor);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(Area(box, 0.93f, 1f), "레이드 주간 랭킹", 60, TextAnchor.MiddleCenter, Color.white);
            statusText = UIFactory.Label(Area(box, 0.855f, 0.93f), "", 34, TextAnchor.MiddleCenter, new Color(0.85f, 0.75f, 1f));
            statusText.supportRichText = true;
            UIFactory.Label(Area(box, 0.825f, 0.855f), "※ 아직 서버가 없어서 다른 참가자는 가상의 경쟁자예요", 26, TextAnchor.MiddleCenter,
                new Color(0.7f, 0.7f, 0.75f));

            boardText = UIFactory.Label(Area(box, 0.44f, 0.82f), "", 34, TextAnchor.UpperLeft, Color.white);
            boardText.supportRichText = true;

            rewardsText = UIFactory.Label(Area(box, 0.235f, 0.44f), "", 30, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.9f));
            rewardsText.supportRichText = true;
            claimText = UIFactory.Label(Area(box, 0.165f, 0.235f), "", 32, TextAnchor.MiddleCenter, new Color(0.5f, 1f, 0.65f));

            var buttons = Area(box, 0.035f, 0.155f);
            var claim = UIFactory.CreateButton(UIFactory.Rect("Claim", buttons, new Vector2(0f, 0), new Vector2(0.6f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "보상 받기", 44, ClaimReady, OnClaim, out _);
            claimImage = claim.GetComponent<Image>();
            UIFactory.CreateButton(UIFactory.Rect("Close", buttons, new Vector2(0.6f, 0), new Vector2(1f, 1), new Vector2(6, 0), new Vector2(-6, 0)),
                "닫기", 44, Locked, Close, out _);

            raid.Changed += Refresh;
            GameClock.DayChanged += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (raid != null) raid.Changed -= Refresh;
            GameClock.DayChanged -= Refresh;
        }

        static RectTransform Area(RectTransform box, float yMin, float yMax)
        {
            return UIFactory.Rect("Area", box, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(40, 0), new Vector2(-40, 0));
        }

        void OnClaim() => raid.ClaimRankReward();

        void Close() => Destroy(gameObject);

        // 다음 갱신까지 (경쟁자 점수가 시간에 따라 오르니 가끔 다시 그림)
        float refreshTimer;

        void Update()
        {
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 5f) Refresh();
        }

        void Refresh()
        {
            refreshTimer = 0f;
            var data = raid.Raid;

            // 지난 시즌 보상을 아직 안 받았으면 그 시즌의 최종 순위를 보여 줘요
            bool showPrev = raid.IsClaimingPreviousSeason;
            List<RaidRankEntry> board = showPrev ? raid.ClaimableBoard() : raid.CurrentBoard();
            int myRank = RaidManager.MyRank(board);

            if (!raid.BoardReady(showPrev))
            {
                statusText.text = "<b>순위를 불러오는 중이에요...</b>\n인터넷이 연결돼 있어야 순위가 보여요";
            }
            else if (showPrev)
            {
                statusText.text = "<b>지난 시즌 최종 순위</b>\n보상을 받으면 이번 시즌 순위가 보여요";
            }
            else if (raid.IsSettlementDay)
            {
                statusText.text = "<b>일요일 정산 중</b> · 순위가 확정됐어요\n월요일 0시에 새 시즌이 시작돼요";
            }
            else
            {
                var end = raid.TimeUntilSeasonEnd;
                statusText.text = "시즌 진행 중 (월~토) · 마감까지 " + end.Days + "일 " + end.Hours + "시간 " + end.Minutes + "분\n"
                                  + "레이드에서 준 피해량을 모두 더한 점수로 순위를 매겨요";
            }

            var sb = new StringBuilder();
            bool meShown = false;
            for (int i = 0; i < board.Count && i < TopRows; i++)
            {
                sb.Append(Line(board[i])).Append('\n');
                if (board[i].isMe) meShown = true;
            }
            if (!meShown)
            {
                sb.Append("<color=#888888>   . . .</color>\n");
                foreach (var e in board)
                {
                    if (e.isMe) { sb.Append(Line(e)); break; }
                }
            }
            boardText.text = sb.ToString();

            var rewards = new StringBuilder("<b>순위 보상</b>  (총 " + raid.PlayerCount(board, showPrev) + "명)\n");
            int prevMax = 0;
            foreach (var r in data.rankRewards)
            {
                string range = r.maxRank == prevMax + 1 ? r.maxRank + "위" : (prevMax + 1) + "~" + r.maxRank + "위";
                bool mine = myRank > prevMax && myRank <= r.maxRank;
                string line = range + "   다이아 " + r.diamonds + " · 돌파 재료 " + r.material;
                rewards.Append(mine ? "<color=#ffd84d>" + line + "  ← 나</color>" : line).Append('\n');
                prevMax = r.maxRank;
            }
            rewardsText.text = rewards.ToString();

            bool claimable = raid.ClaimableSeason != null;
            claimImage.color = claimable ? ClaimReady : Locked;
            if (claimable)
            {
                var reward = data.RankReward(myRank);
                claimText.text = (showPrev ? "지난 시즌 " : "") + "최종 " + myRank + "위"
                                 + (reward != null ? " 보상을 받을 수 있어요!" : " (보상 구간 밖이에요)");
            }
            else if (raid.IsSettlementDay)
            {
                claimText.text = raid.SeasonScore > 0 ? "이번 시즌 보상을 받았어요" : "이번 시즌 기록이 없어서 보상이 없어요";
            }
            else
            {
                claimText.text = "보상은 일요일 정산 때 받을 수 있어요";
            }
        }

        static string Line(RaidRankEntry e)
        {
            string rank = e.rank <= 3 ? "<color=#ffd84d>" + e.rank + "위</color>" : e.rank + "위";
            string text = rank + "   " + e.name + "   " + NumberFormat.Short(e.score);
            return e.isMe ? "<color=#7dffa0><b>" + text + "  (나)</b></color>" : text;
        }
    }
}
