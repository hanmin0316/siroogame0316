using System;

namespace IdleGacha.Core
{
    /// <summary>
    /// 계정 레벨과 경험치 규칙. 숫자를 바꾸고 싶으면 여기만 고치면 돼요.
    ///  · 몬스터 1마리 = 경험치 1 (보스는 10), 최고 스테이지를 10개 깰 때마다 +100% (첫 스테이지 x1, 11번째 x2 …)
    ///  · 다음 레벨까지 필요한 경험치 = 30 x 레벨^1.5 (Lv.1 → 30, Lv.10 → 948, Lv.50 → 10,606)
    /// 지금은 레벨이 보여 주기용이에요 (레벨 보상은 아직 없어요).
    /// </summary>
    public static class AccountLevel
    {
        public const int MaxLevel = 999;
        const double BaseExp = 30;
        const double Growth = 1.5;
        const double BossMultiplier = 10;

        /// <summary>이 레벨에서 다음 레벨로 가는 데 필요한 경험치.</summary>
        public static double ExpToNext(int level)
        {
            level = Math.Max(1, level);
            return Math.Floor(BaseExp * Math.Pow(level, Growth));
        }

        /// <summary>몬스터 한 마리를 잡았을 때 받는 경험치.</summary>
        public static double MonsterExp(int stage, bool boss)
        {
            double stageScale = 1.0 + Math.Max(0, stage - 1) / 10.0;
            return Math.Max(1, Math.Floor((boss ? BossMultiplier : 1) * stageScale));
        }
    }
}
