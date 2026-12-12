using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace IdleGacha.Core
{
    public enum CouponStatus { Ok, Empty, NotFound, Expired, NotStarted, AlreadyUsed, ServiceError }

    /// <summary>쿠폰 등록 결과. Ok 면 받은 보상이 들어 있어요.</summary>
    public struct CouponResult
    {
        public CouponStatus status;
        public string code;
        public double gold;
        public long diamonds;

        public bool Ok => status == CouponStatus.Ok;
    }

    /// <summary>쿠폰 한 개 (보상 + 쓸 수 있는 기간).</summary>
    [Serializable]
    public class CouponDef
    {
        public string code;
        public double gold;
        public long diamonds;
        public string start = ""; // 이 날짜부터 (yyyy-MM-dd, 비우면 바로)
        public string end = "";   // 이 날짜까지 (yyyy-MM-dd, 비우면 계속)
    }

    [Serializable]
    class CouponList
    {
        public List<CouponDef> coupons = new List<CouponDef>();
    }

    /// <summary>
    /// 쿠폰 등록.
    ///
    /// ⚠️ 진짜 쿠폰은 서버에서 확인해야 해요. 지금 <see cref="LocalCouponService"/> 는 게임 파일
    /// (Resources/Settings/coupons.json) 의 목록과 비교하는 시험용이라, 앱을 뜯어보면 쿠폰 번호가 보여요.
    /// 서버가 생기면 서버 버전을 하나 더 만들어 GameManager 에서 바꿔 끼우면 돼요. 서버 버전이 할 일:
    ///  · 번호 확인, 기간 확인, "이 계정이 이미 썼는지" 확인을 서버에서 하고 보상도 서버에서 지급
    ///  · 결과는 나중에 와도 돼요 (done 을 응답이 왔을 때 불러요). 실패하면 ServiceError.
    /// </summary>
    public interface ICouponService
    {
        void Redeem(string code, Action<CouponResult> done);
    }

    public class LocalCouponService : ICouponService
    {
        public const string ResourcePath = "Settings/coupons";
        readonly GameManager game;
        readonly List<CouponDef> coupons = new List<CouponDef>();

        public LocalCouponService(GameManager game)
        {
            this.game = game;
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null) return;
            try
            {
                var list = JsonUtility.FromJson<CouponList>(asset.text);
                if (list != null && list.coupons != null) coupons.AddRange(list.coupons);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Coupon] 쿠폰 파일을 읽지 못했어요: " + e.Message);
            }
        }

        /// <summary>대문자로 바꾸고 띄어쓰기·- 를 빼요 (abcd-1234 = ABCD1234).</summary>
        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            var sb = new StringBuilder(code.Length);
            foreach (char c in code)
            {
                if (char.IsWhiteSpace(c) || c == '-') continue;
                sb.Append(char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }

        public void Redeem(string code, Action<CouponResult> done)
        {
            done?.Invoke(RedeemNow(code));
        }

        CouponResult RedeemNow(string raw)
        {
            string code = Normalize(raw);
            var result = new CouponResult { code = code };
            if (code.Length == 0) { result.status = CouponStatus.Empty; return result; }

            CouponDef def = null;
            foreach (var c in coupons)
                if (Normalize(c.code) == code) { def = c; break; }
            if (def == null) { result.status = CouponStatus.NotFound; return result; }

            if (game.Save.redeemedCoupons.Contains(code)) { result.status = CouponStatus.AlreadyUsed; return result; }

            // 기간은 한국 날짜 기준 (GameClock.Now = 게임 시각, 폰 시계를 바꿔도 소용없어요)
            var today = GameClock.Now.Date;
            if (TryDate(def.start, out var start) && today < start) { result.status = CouponStatus.NotStarted; return result; }
            if (TryDate(def.end, out var end) && today > end) { result.status = CouponStatus.Expired; return result; }

            game.Save.redeemedCoupons.Add(code);
            result.gold = Math.Max(0, def.gold);
            result.diamonds = Math.Max(0, def.diamonds);
            game.AddGold(result.gold);
            game.AddDiamonds(result.diamonds);
            game.SaveNow(); // 보상과 "썼음" 을 같이 저장 (두 번 못 받게)
            game.NotifyChanged();
            result.status = CouponStatus.Ok;
            return result;
        }

        static bool TryDate(string text, out DateTime date)
        {
            return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
