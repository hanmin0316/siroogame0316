using System;
using System.Collections.Generic;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    // Unity Gaming Services 버전의 서비스들. 모두 Cloud Code 스크립트(Server/cloud-code/*.js)를 불러요.
    // 스크립트 이름을 바꾸면 여기 이름도 같이 바꿔야 해요.
    static class UgsScripts
    {
        public const string NicknameCheck = "nickname-check";
        public const string NicknameRegister = "nickname-register";
        public const string CouponRedeem = "coupon-redeem";
        public const string NoticesGet = "notices-get";
        public const string RaidSubmit = "raid-submit";
        public const string RaidBoard = "raid-board";
        public const string GachaSummon = "gacha-summon";
        public const string SavePut = "save-put";
        public const string ServerTime = "server-time";
        public const string AccountDelete = "account-delete";
    }

    // ---------- 닉네임 ----------

    /// <summary>
    /// 서버 닉네임: 형식·금지어는 폰에서 먼저 보고(빠른 안내), 게임 전체 중복 확인과 등록은 서버에서 해요.
    /// 서버도 글자 수·글자 종류를 다시 검사해요 (금지어 전체 검사는 다음 단계).
    /// </summary>
    public class UgsNicknameService : INicknameService
    {
        readonly UgsClient ugs;
        readonly NicknameFilter filter;

        [Serializable] class Params { public string name; public string key; }
        [Serializable] class Output { public bool ok; public string error; public string name; }

        public UgsNicknameService(UgsClient ugs, NicknameFilter filter)
        {
            this.ugs = ugs;
            this.filter = filter ?? NicknameFilter.Parse("");
        }

        public void CheckAvailable(string nickname, Action<NicknameCheck> done) => Ask(UgsScripts.NicknameCheck, nickname, done);

        public void Register(string nickname, Action<NicknameCheck> done) => Ask(UgsScripts.NicknameRegister, nickname, done);

        void Ask(string script, string nickname, Action<NicknameCheck> done)
        {
            var local = filter.Check(nickname);
            if (!local.Ok) { done?.Invoke(local); return; }
            string json = JsonUtility.ToJson(new Params { name = local.name, key = NicknameFilter.DuplicateKey(local.name) });
            ugs.Call(script, json, r =>
            {
                if (!r.ok) { done?.Invoke(NicknameCheck.Fail(NicknameProblem.ServiceError, local.name)); return; }
                Output o = null;
                try { o = JsonUtility.FromJson<Output>(r.output); } catch (Exception) { }
                if (o == null) { done?.Invoke(NicknameCheck.Fail(NicknameProblem.ServiceError, local.name)); return; }
                if (o.ok) { done?.Invoke(NicknameCheck.Pass(local.name)); return; }
                switch (o.error)
                {
                    case "taken": done?.Invoke(NicknameCheck.Fail(NicknameProblem.Taken, local.name)); break;
                    case "too_short": done?.Invoke(NicknameCheck.Fail(NicknameProblem.TooShort, local.name)); break;
                    case "too_long": done?.Invoke(NicknameCheck.Fail(NicknameProblem.TooLong, local.name)); break;
                    case "bad_character": done?.Invoke(NicknameCheck.Fail(NicknameProblem.BadCharacter, local.name)); break;
                    case "empty": done?.Invoke(NicknameCheck.Fail(NicknameProblem.Empty, local.name)); break;
                    default: done?.Invoke(NicknameCheck.Fail(NicknameProblem.ServiceError, local.name)); break;
                }
            });
        }
    }

    // ---------- 쿠폰 ----------

    /// <summary>
    /// 서버 쿠폰: 번호·기간·"이 계정이 이미 썼는지" 를 서버가 보고, 받을 보상을 알려 줘요.
    /// 쿠폰 목록은 게임 파일이 아니라 서버(Cloud Save 게임 데이터 config / coupons)에만 있어서 앱을 뜯어봐도 안 보여요.
    /// </summary>
    public class UgsCouponService : ICouponService
    {
        readonly UgsClient ugs;
        readonly GameManager game;

        [Serializable] class Params { public string code; }
        [Serializable] class Output { public string status; public double gold; public long diamonds; public long balance = -1; }

        public UgsCouponService(UgsClient ugs, GameManager game)
        {
            this.ugs = ugs;
            this.game = game;
        }

        public void Redeem(string raw, Action<CouponResult> done)
        {
            string code = LocalCouponService.Normalize(raw);
            var result = new CouponResult { code = code };
            if (code.Length == 0) { result.status = CouponStatus.Empty; done?.Invoke(result); return; }

            ugs.Call(UgsScripts.CouponRedeem, JsonUtility.ToJson(new Params { code = code }), r =>
            {
                Output o = null;
                if (r.ok) { try { o = JsonUtility.FromJson<Output>(r.output); } catch (Exception) { } }
                result.status = o == null ? CouponStatus.ServiceError : ToStatus(o.status);
                if (result.status == CouponStatus.Ok)
                {
                    result.gold = Math.Max(0, o.gold);
                    result.diamonds = Math.Max(0, o.diamonds);
                    if (!game.Save.redeemedCoupons.Contains(code)) game.Save.redeemedCoupons.Add(code);
                    game.AddGold(result.gold);
                    game.Backend.Wallet.ApplyServerBalance(o.balance); // 다이아는 서버 지갑에 이미 들어갔어요
                    game.SaveNow();
                    game.NotifyChanged();
                }
                done?.Invoke(result);
            });
        }

        static CouponStatus ToStatus(string s)
        {
            switch (s)
            {
                case "ok": return CouponStatus.Ok;
                case "empty": return CouponStatus.Empty;
                case "not_found": return CouponStatus.NotFound;
                case "expired": return CouponStatus.Expired;
                case "not_started": return CouponStatus.NotStarted;
                case "already_used": return CouponStatus.AlreadyUsed;
                default: return CouponStatus.ServiceError;
            }
        }
    }

    // ---------- 공지 ----------

    /// <summary>서버 공지: 서버(Cloud Save 게임 데이터 config / notices)에서 받아요. 실패하면 게임 안 파일로 보여 줘요.</summary>
    public class UgsNoticeService : INoticeService
    {
        readonly UgsClient ugs;

        [Serializable] class Output { public List<Notice> notices = new List<Notice>(); }

        public UgsNoticeService(UgsClient ugs) { this.ugs = ugs; }

        public void Fetch(Action<List<Notice>> done)
        {
            ugs.Call(UgsScripts.NoticesGet, null, r =>
            {
                Output o = null;
                if (r.ok) { try { o = JsonUtility.FromJson<Output>(r.output); } catch (Exception) { } }
                if (o == null || o.notices == null) { done?.Invoke(LocalNoticeService.LoadLocal()); return; }
                done?.Invoke(LocalNoticeService.Sorted(o.notices));
            });
        }
    }

    // ---------- 레이드 랭킹 ----------

    /// <summary>
    /// 서버 레이드 랭킹 (UGS Leaderboards "raid_weekly", 매주 월요일 0시(한국) 초기화).
    /// 창은 몇 초마다 GetBoard 를 부르니까, 마지막으로 받은 순위표를 바로 돌려주고 30초가 지났으면 뒤에서 새로 받아요.
    /// 순위표를 아직 못 받았으면 HasBoard 가 false 예요 (그동안 보상 받기를 막아요).
    /// </summary>
    public class UgsRaidRanking : IRaidRanking
    {
        const double RefreshSeconds = 30;

        readonly UgsClient ugs;

        class Cache
        {
            public List<RaidRankEntry> board;
            public int total;
            public double fetchedAt = -999;
            public bool loading;
        }

        readonly Cache current = new Cache();
        readonly Cache previous = new Cache();
        string cachedWeek = "";

        [Serializable] class SubmitParams { public double score; public string season; }
        [Serializable] class BoardParams { public bool previous; }
        [Serializable] class Entry { public int rank; public string name; public double score; public bool isMe; }
        [Serializable] class BoardOutput { public bool ok; public int total; public List<Entry> entries = new List<Entry>(); }

        public UgsRaidRanking(UgsClient ugs) { this.ugs = ugs; }

        static double Realtime => Time.realtimeSinceStartupAsDouble;

        Cache CacheFor(string seasonKey)
        {
            string week = GameClock.WeekKey();
            if (week != cachedWeek)
            {
                // 새 주가 됐어요: 지난 주 순위표는 이제 "지난 시즌" 이에요
                cachedWeek = week;
                current.board = null; current.fetchedAt = -999;
                previous.board = null; previous.fetchedAt = -999;
            }
            return seasonKey == week ? current : previous;
        }

        public bool HasBoard(string seasonKey) => CacheFor(seasonKey).board != null;

        public int TotalPlayers(string seasonKey) => CacheFor(seasonKey).total;

        public List<RaidRankEntry> GetBoard(string seasonKey, double myScore, double baseline, float progress)
        {
            var cache = CacheFor(seasonKey);
            if (!cache.loading && Realtime - cache.fetchedAt >= RefreshSeconds) Fetch(cache, cache == previous);

            var list = new List<RaidRankEntry>();
            bool meFound = false;
            if (cache.board != null)
            {
                foreach (var e in cache.board)
                {
                    var copy = e;
                    if (copy.isMe)
                    {
                        meFound = true;
                        if (myScore > copy.score) copy.score = Math.Floor(myScore); // 방금 친 기록이 아직 서버 순위표에 안 들어갔으면
                    }
                    list.Add(copy);
                }
            }
            if (!meFound)
                list.Add(new RaidRankEntry { rank = Math.Max(1, cache.total + 1), name = "나", score = Math.Floor(myScore), isMe = true });
            return list;
        }

        void Fetch(Cache cache, bool prev)
        {
            cache.loading = true;
            ugs.Call(UgsScripts.RaidBoard, JsonUtility.ToJson(new BoardParams { previous = prev }), r =>
            {
                cache.loading = false;
                cache.fetchedAt = Realtime; // 실패해도 30초 뒤에 다시 (서버를 너무 자주 부르지 않게)
                BoardOutput o = null;
                if (r.ok) { try { o = JsonUtility.FromJson<BoardOutput>(r.output); } catch (Exception) { } }
                if (o == null || !o.ok) return;
                var board = new List<RaidRankEntry>();
                foreach (var e in o.entries)
                    board.Add(new RaidRankEntry { rank = e.rank, name = e.name, score = e.score, isMe = e.isMe });
                cache.board = board;
                cache.total = o.total;
            });
        }

        public void SubmitScore(string seasonKey, double score)
        {
            if (score <= 0) return;
            ugs.Call(UgsScripts.RaidSubmit, JsonUtility.ToJson(new SubmitParams { score = Math.Floor(score), season = seasonKey }), r =>
            {
                CacheFor(seasonKey).fetchedAt = -999; // 다음에 볼 때 새로 받아요
            });
        }
    }

    // ---------- 소환 ----------

    /// <summary>서버 소환: Cloud Code gacha-summon 이 확률을 굴리고 천장·소환 기록을 서버에 남겨요.</summary>
    public class UgsGachaService : IGachaService
    {
        readonly UgsClient ugs;
        readonly IDiamondWallet wallet;

        [Serializable] class Params { public string bannerId; public int count; public long localPulls; public int localPity; }
        [Serializable] class Output { public bool ok; public string error; public int[] grades; public string[] itemIds; public int pity; public long pulls; public long diamonds = -1; }

        public UgsGachaService(UgsClient ugs, IDiamondWallet wallet)
        {
            this.ugs = ugs;
            this.wallet = wallet;
        }

        public bool IsServer => true;

        public void Roll(GachaTable t, int count, long pullsBefore, int pityBefore, Action<GachaRoll> done)
        {
            var p = new Params { bannerId = t.id, count = count, localPulls = pullsBefore, localPity = pityBefore };
            ugs.Call(UgsScripts.GachaSummon, JsonUtility.ToJson(p), r =>
            {
                if (!r.ok)
                {
                    done?.Invoke(new GachaRoll { ok = false, error = r.error == "network" ? "인터넷 연결을 확인해 주세요" : "소환 서버에 연결하지 못했어요. 잠시 뒤 다시 해 주세요" });
                    return;
                }
                Output o = null;
                try { o = JsonUtility.FromJson<Output>(r.output); } catch (Exception) { }
                if (o != null && o.diamonds >= 0) wallet.ApplyServerBalance(o.diamonds);
                if (o == null || !o.ok || o.grades == null || o.itemIds == null || o.grades.Length != o.itemIds.Length)
                {
                    string why;
                    switch (o != null ? o.error : null)
                    {
                        case "unknown_banner": why = "서버 소환표가 게임과 달라요 (서버 소환표를 다시 올려 주세요)"; break;
                        case "not_enough_diamonds": why = "다이아가 부족해요"; break;
                        case "wallet_not_ready": (wallet as UgsDiamondWallet)?.Sync(); why = "서버와 연결하는 중이에요. 잠시 뒤 다시 해 주세요"; break;
                        case "busy": why = "잠시 뒤 다시 해 주세요"; break;
                        default: why = "소환에 실패했어요. 다이아는 그대로예요"; break;
                    }
                    done?.Invoke(new GachaRoll { ok = false, error = why });
                    return;
                }
                var roll = new GachaRoll { ok = true, pityAfter = o.pity, pullsAfter = o.pulls, diamondsAfter = o.diamonds };
                for (int i = 0; i < o.grades.Length; i++)
                {
                    roll.grades.Add((GachaGrade)Mathf.Clamp(o.grades[i], 0, GachaRules.GradeCount - 1));
                    roll.itemIds.Add(o.itemIds[i]);
                }
                done?.Invoke(roll);
            });
        }
    }

    // ---------- 저장 ----------

    /// <summary>진행 상황을 서버에도 보관하는 곳. 로컬 버전은 아무것도 안 해요.</summary>
    public interface ICloudSave
    {
        /// <summary>저장할 게 생겼어요 (자주 불려도 괜찮아요, 몰아서 올려요).</summary>
        void MarkDirty();

        /// <summary>매 프레임 (실제 시간).</summary>
        void Tick(float unscaledDeltaTime);

        /// <summary>지금 바로 올려요 (앱을 내릴 때).</summary>
        void FlushNow();
    }

    public class NoCloudSave : ICloudSave
    {
        public void MarkDirty() { }
        public void Tick(float dt) { }
        public void FlushNow() { }
    }

    /// <summary>
    /// 서버 저장 (Cloud Save, 플레이어 보호 데이터 "save"). 저장은 폰에 바로 하고, 서버에는 최대 1분에 한 번 몰아서 올려요.
    /// 지금은 백업이에요. 기기를 바꿔도 이어 하기(구글/애플 로그인)와 재화의 서버 관리는 다음 단계예요.
    /// </summary>
    public class UgsCloudSave : ICloudSave
    {
        const float UploadInterval = 60f;

        readonly UgsClient ugs;
        readonly GameManager game;
        bool dirty;
        bool uploading;
        float timer;

        [Serializable] class Params { public string json; public long savedAtTicks; }

        public UgsCloudSave(UgsClient ugs, GameManager game)
        {
            this.ugs = ugs;
            this.game = game;
        }

        public void MarkDirty() => dirty = true;

        public void Tick(float dt)
        {
            timer += dt;
            if (dirty && !uploading && timer >= UploadInterval) Upload();
        }

        public void FlushNow()
        {
            if (dirty && !uploading) Upload();
        }

        void Upload()
        {
            if (game.Save == null) return;
            timer = 0f;
            dirty = false;
            uploading = true;
            var p = new Params { json = JsonUtility.ToJson(game.Save), savedAtTicks = game.Save.lastSaveUtcTicks };
            ugs.Call(UgsScripts.SavePut, JsonUtility.ToJson(p), r =>
            {
                uploading = false;
                if (!r.ok) dirty = true; // 실패하면 다음에 다시
            });
        }
    }
}
