using System;
using System.Collections.Generic;

namespace IdleGacha.Core
{
    /// <summary>랭킹 한 줄.</summary>
    public struct RaidRankEntry
    {
        public int rank;
        public string name;
        public double score;
        public bool isMe;
    }

    /// <summary>
    /// 레이드 주간 랭킹을 가져오는 곳.
    /// 지금은 서버가 없어서 <see cref="LocalRaidRanking"/> 이 가상의 경쟁자를 만들어 순위를 보여 줘요.
    /// 서버 버전은 <see cref="UgsRaidRanking"/> (Unity Gaming Services) 이고, GameBackend 가 설정에 맞춰 골라 끼워요.
    /// </summary>
    public interface IRaidRanking
    {
        /// <param name="seasonKey">시즌(주) 이름 = 그 주 월요일 날짜</param>
        /// <param name="myScore">내 이번 시즌 누적 피해량</param>
        /// <param name="baseline">경쟁자 점수의 기준값 (내 전투력으로 추정한 한 주 피해량)</param>
        /// <param name="progress">시즌 진행도 0~1 (월요일 0시=0, 토요일 24시=1)</param>
        List<RaidRankEntry> GetBoard(string seasonKey, double myScore, double baseline, float progress);

        /// <summary>그 시즌 순위표를 받아 왔는지. 서버 버전은 처음 받기 전까지 false (그동안 보상 받기를 막아요).</summary>
        bool HasBoard(string seasonKey);

        /// <summary>그 시즌에 참가한 사람 수 (모르면 0 → 순위표 줄 수로 대신해요).</summary>
        int TotalPlayers(string seasonKey);

        /// <summary>내 이번 시즌 누적 점수를 올려요 (레이드를 끝낼 때마다).</summary>
        void SubmitScore(string seasonKey, double score);
    }

    /// <summary>
    /// 서버 없이 쓰는 가짜 랭킹. 시즌마다 같은 경쟁자(같은 이름, 같은 최종 점수)가 나오고,
    /// 경쟁자 점수는 월요일부터 토요일까지 조금씩 올라가서 토요일 밤에 최종 점수가 돼요.
    /// </summary>
    public class LocalRaidRanking : IRaidRanking
    {
        readonly int rivalCount;

        static readonly string[] Front = { "용감한", "졸린", "빛나는", "번개", "달빛", "강철", "푸른", "붉은", "조용한", "전설의", "방치왕", "새벽", "황금", "수상한", "꼬마" };
        static readonly string[] Back = { "기사", "궁수", "마법사", "고양이", "토끼", "드래곤", "검객", "용사", "곰", "여우", "늑대", "슬라임", "수호자", "모험가", "대장장이" };

        public LocalRaidRanking(int rivalCount)
        {
            this.rivalCount = Math.Max(1, rivalCount);
        }

        public bool HasBoard(string seasonKey) => true;

        public int TotalPlayers(string seasonKey) => 0;

        public void SubmitScore(string seasonKey, double score) { }

        public List<RaidRankEntry> GetBoard(string seasonKey, double myScore, double baseline, float progress)
        {
            var rng = new Random(StableHash(seasonKey));
            var list = new List<RaidRankEntry>();
            float p = Math.Max(0f, Math.Min(1f, progress));
            for (int i = 0; i < rivalCount; i++)
            {
                string name = Front[rng.Next(Front.Length)] + Back[rng.Next(Back.Length)] + rng.Next(1, 100);
                // 최종 점수: 기준값의 약 0.2배 ~ 2.5배 (가운데쯤이 많음)
                double factor = 0.2 + 2.3 * Math.Pow(rng.NextDouble(), 1.6);
                // 하루하루 오르는 정도가 사람마다 조금씩 달라요
                double pace = 0.7 + 0.6 * rng.NextDouble();
                double shown = baseline * factor * Math.Min(1.0, Math.Pow(p, pace));
                list.Add(new RaidRankEntry { name = name, score = Math.Floor(shown), isMe = false });
            }
            list.Add(new RaidRankEntry { name = "나", score = Math.Floor(myScore), isMe = true });

            // 점수가 같으면 내가 위로
            list.Sort((a, b) =>
            {
                int c = b.score.CompareTo(a.score);
                if (c != 0) return c;
                return b.isMe.CompareTo(a.isMe);
            });
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                e.rank = i + 1;
                list[i] = e;
            }
            return list;
        }

        /// <summary>string.GetHashCode 는 실행마다 달라질 수 있어 직접 계산해요.</summary>
        static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char ch in s ?? "") h = h * 31 + ch;
                return h & 0x7fffffff;
            }
        }
    }
}
