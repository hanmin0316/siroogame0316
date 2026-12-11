using System;
using System.Collections.Generic;

namespace IdleGacha.Data
{
    /// <summary>소환 등급 5단계. 숫자가 클수록 귀해요.</summary>
    public enum GachaGrade { Low = 0, Mid = 1, High = 2, Top = 3, Myth = 4 }

    /// <summary>소환 레벨 하나: 이 레벨이 되는 누적 소환 횟수와 등급별 확률(%).</summary>
    [Serializable]
    public class GachaLevel
    {
        public int pullsToReach;                 // 누적 소환이 이만큼이면 이 레벨
        public float[] rates = new float[5];     // 하급, 중급, 상급, 최상급, 신화 (%), 합 100
    }

    /// <summary>
    /// 소환 확률 규칙 (숫자만). 인스펙터에서 GachaTable 안에 보여요.
    /// 이 파일은 UnityEngine 을 쓰지 않아서, 유니티 밖에서도 100만 회 시뮬레이션으로 확률을 검증할 수 있어요.
    ///
    ///  - 소환 레벨: 1~10. 소환할 때마다 경험치 1 (= 누적 소환 1회). 레벨이 오를수록 높은 등급 확률이 올라요.
    ///    10회 소환 중간에 레벨이 오르면 그다음 소환부터 새 확률이 적용돼요.
    ///  - 신화 천장: 신화 없이 mythPity 번째 소환은 신화 확정. 신화가 나오면 0부터 다시 세요.
    ///  - 10회 소환: 앞 9개가 모두 상급 미만이면 마지막 1개는 상급 이상 확정
    ///    (그때도 최상급·신화 확률은 그대로, 하급·중급 자리가 상급으로 바뀌어요).
    /// </summary>
    [Serializable]
    public class GachaRules
    {
        public List<GachaLevel> levels = new List<GachaLevel>();
        public int mythPity = 300;               // 0 이면 천장 없음
        public bool tenPullGuaranteeHigh = true; // 10회 소환 시 상급 이상 1개 확정

        public const int GradeCount = 5;

        public int MaxLevel => Math.Max(1, levels.Count);

        /// <summary>누적 소환 횟수로 소환 레벨 (1부터).</summary>
        public int LevelFor(long totalPulls)
        {
            int level = 1;
            for (int i = 0; i < levels.Count; i++)
                if (totalPulls >= levels[i].pullsToReach) level = i + 1;
            return level;
        }

        /// <summary>다음 레벨이 되는 누적 소환 횟수. 최고 레벨이면 -1.</summary>
        public long PullsForNextLevel(long totalPulls)
        {
            int level = LevelFor(totalPulls);
            return level >= levels.Count ? -1 : levels[level].pullsToReach;
        }

        /// <summary>레벨(1부터)의 등급 확률 (%).</summary>
        public float Rate(int level, GachaGrade grade)
        {
            if (levels.Count == 0) return grade == GachaGrade.Low ? 100f : 0f;
            var l = levels[Math.Max(0, Math.Min(levels.Count - 1, level - 1))];
            int g = (int)grade;
            return l.rates != null && g < l.rates.Length ? l.rates[g] : 0f;
        }

        /// <summary>
        /// 한 번 뽑아요. pity = 지금까지 신화 없이 소환한 횟수 (뽑은 뒤 갱신돼요).
        /// forceHigh 면 상급 미만이 나올 자리를 상급으로 바꿔요. random 은 0 이상 1 미만 숫자를 돌려주는 함수.
        /// </summary>
        public GachaGrade Roll(int level, ref int pity, bool forceHigh, Func<double> random)
        {
            GachaGrade result;
            if (mythPity > 0 && pity + 1 >= mythPity)
            {
                result = GachaGrade.Myth;
            }
            else
            {
                // 신화부터 차례로 확률을 쌓아서 비교 (남는 확률은 하급)
                double u = random() * 100.0, acc = 0;
                result = GachaGrade.Low;
                for (int g = GradeCount - 1; g >= 1; g--)
                {
                    acc += Rate(level, (GachaGrade)g);
                    if (u < acc) { result = (GachaGrade)g; break; }
                }
                if (forceHigh && result < GachaGrade.High) result = GachaGrade.High;
            }
            pity = result == GachaGrade.Myth ? 0 : pity + 1;
            return result;
        }

        /// <summary>count 번 연속으로 뽑아요. 레벨은 소환마다 누적 횟수로 다시 계산해요.</summary>
        public GachaGrade[] RollMany(int count, long totalPullsBefore, ref int pity, Func<double> random)
        {
            var results = new GachaGrade[count];
            bool gotHigh = false;
            for (int i = 0; i < count; i++)
            {
                bool force = tenPullGuaranteeHigh && count >= 10 && i == count - 1 && !gotHigh;
                int level = LevelFor(totalPullsBefore + i);
                results[i] = Roll(level, ref pity, force, random);
                if (results[i] >= GachaGrade.High) gotHigh = true;
            }
            return results;
        }

        /// <summary>천장까지 포함한 신화 실제 평균 확률 (그 레벨에 머문다고 칠 때, 0~1).</summary>
        public double EffectiveMythRate(int level)
        {
            double p = Rate(level, GachaGrade.Myth) / 100.0;
            if (mythPity <= 0) return p;
            if (p <= 0) return 1.0 / mythPity;
            // 신화가 처음 나올 때까지 평균 소환 수 = (1 - (1-p)^N) / p
            double expected = (1 - Math.Pow(1 - p, mythPity)) / p;
            return 1.0 / expected;
        }

        /// <summary>확률표가 맞는지 (레벨마다 합이 100%).</summary>
        public string Validate()
        {
            for (int i = 0; i < levels.Count; i++)
            {
                double sum = 0;
                foreach (var r in levels[i].rates) sum += r;
                if (Math.Abs(sum - 100.0) > 0.001) return "레벨 " + (i + 1) + " 확률 합이 " + sum + "% 예요 (100% 여야 해요)";
            }
            return null;
        }
    }
}
