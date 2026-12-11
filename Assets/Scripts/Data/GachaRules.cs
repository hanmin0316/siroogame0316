using System;

namespace IdleGacha.Data
{
    /// <summary>소환 등급. 숫자가 클수록 귀해요.</summary>
    public enum GachaRarity { R = 0, SR = 1, SSR = 2 }

    /// <summary>
    /// 소환 확률과 천장 규칙 (숫자만). 인스펙터에서 GachaTable 안에 보여요.
    /// 이 파일은 UnityEngine 을 쓰지 않아서, 유니티 밖에서도 100만 회 시뮬레이션으로 확률을 검증할 수 있어요.
    ///
    ///  - 1회 소환: 0~1 사이 숫자를 하나 뽑아 SSR 확률 → SR 확률 → 나머지는 R 순서로 정해요.
    ///  - 소프트 천장: SSR 없이 softPityStart 번째 소환부터 SSR 확률이 소환마다 softPityStep(%p)씩 올라요.
    ///  - 하드 천장: SSR 없이 hardPity 번째 소환은 SSR 100%.
    ///  - 10회 소환: 앞 9개가 모두 R 이면 마지막 1개는 SR 이상 확정 (그때도 SSR 확률은 그대로, 나머지는 SR).
    ///  - SSR 이 나오면 천장 카운트는 0 으로 돌아가요.
    /// </summary>
    [Serializable]
    public class GachaRules
    {
        // 기본 확률 (%)
        public float ssrRate = 1.5f;
        public float srRate = 18.5f;

        // 천장
        public int softPityStart = 51;   // 이 번째 소환부터 SSR 확률 상승
        public float softPityStep = 5f;  // 소환마다 오르는 SSR 확률 (%p)
        public int hardPity = 70;        // 이 번째 소환은 SSR 확정

        public bool tenPullGuaranteeSR = true; // 10회 소환 시 SR 이상 1개 확정

        public float RRate => Math.Max(0f, 100f - ssrRate - srRate);

        /// <summary>SSR 없이 n 번째 소환(1부터)일 때 SSR 확률 (0~1).</summary>
        public double SsrChanceAt(int n)
        {
            if (hardPity > 0 && n >= hardPity) return 1.0;
            double p = ssrRate;
            if (softPityStart > 0 && n >= softPityStart) p += softPityStep * (n - softPityStart + 1);
            return Math.Min(100.0, Math.Max(0.0, p)) / 100.0;
        }

        /// <summary>
        /// 한 번 뽑아요. pity = 지금까지 SSR 없이 소환한 횟수 (뽑은 뒤 갱신돼요).
        /// forceSrOrBetter 면 R 이 나올 자리를 SR 로 바꿔요. random 은 0 이상 1 미만 숫자를 돌려주는 함수.
        /// </summary>
        public GachaRarity Roll(ref int pity, bool forceSrOrBetter, Func<double> random)
        {
            double pSsr = SsrChanceAt(pity + 1);
            double u = random();
            GachaRarity result;
            if (u < pSsr) result = GachaRarity.SSR;
            else if (forceSrOrBetter || u < pSsr + srRate / 100.0) result = GachaRarity.SR;
            else result = GachaRarity.R;

            pity = result == GachaRarity.SSR ? 0 : pity + 1;
            return result;
        }

        /// <summary>count 번 연속으로 뽑아요 (10회면 SR 이상 1개 확정 규칙 적용).</summary>
        public GachaRarity[] RollMany(int count, ref int pity, Func<double> random)
        {
            var results = new GachaRarity[count];
            bool gotSrOrBetter = false;
            for (int i = 0; i < count; i++)
            {
                bool force = tenPullGuaranteeSR && count >= 10 && i == count - 1 && !gotSrOrBetter;
                results[i] = Roll(ref pity, force, random);
                if (results[i] != GachaRarity.R) gotSrOrBetter = true;
            }
            return results;
        }

        /// <summary>천장까지 포함한 실제 평균 SSR 확률 (1회 소환 기준, 0~1). 확률 공개 화면에 보여 줘요.</summary>
        public double EffectiveSsrRate()
        {
            // SSR 이 처음 나올 때까지의 평균 소환 수 = 1 / (실제 확률)
            double expected = 0, notYet = 1;
            int limit = hardPity > 0 ? hardPity : 100000;
            for (int n = 1; n <= limit && notYet > 1e-12; n++)
            {
                expected += notYet;          // n 번째 소환까지 갈 확률만큼 더해요
                notYet *= 1.0 - SsrChanceAt(n);
            }
            return expected > 0 ? 1.0 / expected : 0;
        }
    }
}
