using System;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 서버가 필요한 기능을 한곳에 모아 둔 곳. 설정(Resources/Settings/backend.json)에 따라
    /// 로컬(서버 없음) 또는 Unity Gaming Services 버전을 골라 끼워요. 게임 코드는 어느 쪽인지 몰라도 돼요.
    ///
    ///   기능          로컬 (지금까지)                     서버 (UGS)
    ///   저장          폰(PlayerPrefs)                     폰 + 서버 백업 (Cloud Save), 구글·애플 계정으로 다른 기기에서 이어 하기
    ///   다이아        폰 저장                             서버 지갑이 잔액을 정해요 (wallet). 저장 파일을 고쳐도 소용없어요
    ///   소환          폰에서 확률 굴림                    서버에서 굴리고 천장·기록 보관 (gacha-summon)
    ///   레이드 랭킹   가상 경쟁자                         진짜 플레이어 주간 순위 (Leaderboards)
    ///   닉네임 중복   이 폰 안에서만                      게임 전체 (nickname-check / register)
    ///   쿠폰          게임 파일 목록                      서버 목록, 계정당 1번 (coupon-redeem)
    ///   공지          게임 파일                           서버에서 받아요 (notices-get)
    ///   서버 시각     구글 등 사이트 시각                 + 게임 서버 시각 (server-time)
    /// </summary>
    public class GameBackend
    {
        public BackendSettings Settings { get; private set; }

        /// <summary>서버 연결 (로컬이면 null).</summary>
        public UgsClient Ugs { get; private set; }

        public bool IsServer => Ugs != null;

        /// <summary>
        /// 회원번호(PID): 이 플레이어를 가리키는 하나뿐인 id. 서버 모드면 서버 계정 id(로그인 전에는 빈 글자),
        /// 로컬이면 이 기기에서 만든 id. 설정 > 계정에 보여 주고, 문의·환불 때 이 번호로 찾아요.
        /// 서버 데이터는 이 id 로만 나뉘고, 서버 스크립트는 로그인 토큰의 id 만 써서 다른 사람 데이터를 읽거나 쓸 수 없어요.
        /// </summary>
        public string PlayerId => Ugs != null ? Ugs.PlayerId : LocalPlayerId.Get();

        public INicknameService Nicknames { get; private set; }
        public INoticeService Notices { get; private set; }
        public ICouponService Coupons { get; private set; }
        public IRaidRanking Ranking { get; private set; }
        public IGachaService Gacha { get; private set; }
        public ICloudSave CloudSave { get; private set; }
        public IDiamondWallet Wallet { get; private set; }

        /// <summary>설정 > 계정 연동 (구글·애플). 로컬 모드에서도 있지만 서버가 없으면 "서버 연결 뒤" 라고 알려 줘요.</summary>
        public AccountService Account { get; private set; }

        [Serializable] class TimeOutput { public double utcMs; }

        public static GameBackend Create(GameManager game, GameObject host)
        {
            var b = new GameBackend { Settings = BackendSettings.Load() };
            var filter = NicknameRules.Load();
            if (b.Settings.UseUgs)
            {
                var ugs = host.AddComponent<UgsClient>();
                ugs.Init(b.Settings);
                b.Ugs = ugs;
                b.Nicknames = new UgsNicknameService(ugs, filter);
                b.Notices = new UgsNoticeService(ugs);
                b.Coupons = new UgsCouponService(ugs, game);
                b.Ranking = new UgsRaidRanking(ugs);
                b.Wallet = new UgsDiamondWallet(ugs, game);
                b.Gacha = new UgsGachaService(ugs, b.Wallet);
                b.CloudSave = new UgsCloudSave(ugs, game);
                b.Account = new AccountService(ugs, game);
                ugs.SignedIn += b.FetchServerTime;
                Debug.Log("[Backend] Unity Gaming Services 서버를 써요 (project " + b.Settings.projectId + ", " + b.Settings.environment + ")");
            }
            else
            {
                b.Nicknames = new LocalNicknameService(filter);
                b.Notices = new LocalNoticeService();
                b.Coupons = new LocalCouponService(game);
                b.Ranking = new LocalRaidRanking(game.Config.raid.rankingRivals);
                b.Gacha = new LocalGachaService();
                b.CloudSave = new NoCloudSave();
                b.Wallet = new LocalDiamondWallet(game);
                b.Account = new AccountService(null, game);
            }
            return b;
        }

        /// <summary>로그인하면 게임 서버 시각을 받아 GameClock 에 넣어요 (구글 시각보다 믿을 만해요).</summary>
        void FetchServerTime()
        {
            double sentAt = Time.realtimeSinceStartupAsDouble;
            Ugs.Call(UgsScripts.ServerTime, null, r =>
            {
                if (!r.ok) return;
                TimeOutput o = null;
                try { o = JsonUtility.FromJson<TimeOutput>(r.output); } catch (Exception) { }
                if (o == null || o.utcMs <= 0) return;
                double half = (Time.realtimeSinceStartupAsDouble - sentAt) / 2.0;
                var utc = DateTimeOffset.FromUnixTimeMilliseconds((long)o.utcMs).UtcDateTime.AddSeconds(half);
                GameClock.SetNetworkTime(utc);
            });
        }
    }
}
