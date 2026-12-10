using System;

namespace IdleGacha.Core
{
    /// <summary>큰 숫자를 1.23K, 4.5M 처럼 줄여서 보여줍니다.</summary>
    public static class NumberFormat
    {
        static readonly string[] Units = { "K", "M", "B", "T", "aa", "ab", "ac", "ad", "ae", "af" };

        public static string Short(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            if (value < 1000) return Math.Floor(value).ToString("0");
            int unit = -1;
            while (value >= 1000 && unit < Units.Length - 1)
            {
                value /= 1000;
                unit++;
            }
            string format = value < 10 ? "0.00" : value < 100 ? "0.0" : "0";
            return value.ToString(format) + Units[unit];
        }

        public static string Duration(double seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            if (t.TotalHours >= 1) return (int)t.TotalHours + "시간 " + t.Minutes + "분";
            return t.Minutes + "분 " + t.Seconds + "초";
        }
    }
}
