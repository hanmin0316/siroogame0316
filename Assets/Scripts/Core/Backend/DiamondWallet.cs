using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>레이드 순위 보상 결과 (서버가 순위를 계산해요).</summary>
    public class RaidRankClaim
    {
        public bool ok;
        public string error;   // 플레이어에게 보여 줄 말
        public int rank;
        public long diamonds;  // 받은 다이아
        public int material;   // 받은 돌파 재료 (게임이 넣어요)
    }

    /// <summary>
    /// 다이아를 넣고 빼는 곳. 게임의 다른 코드는 Save.diamonds 를 직접 바꾸지 말고 여기를 거쳐요.
    ///   · <see cref="LocalDiamondWallet"/>: 서버 없이 폰 저장만 바꿔요 (지금까지와 같아요).
    ///   · <see cref="UgsDiamondWallet"/>: 잔액은 서버 지갑(Cloud Code wallet)이 정해요. 폰의 Save.diamonds 는 보여 주기용이라,
    ///     저장 파일을 고쳐 다이아를 늘려도 다음 서버 확인 때 서버 잔액으로 돌아가요.
    ///     받기는 바로 화면에 더하고 서버에 보내요(기간마다 받을 수 있는 최대치를 서버가 확인). 쓰기는 서버가 빼 줘야 돼요.
    /// </summary>
    public interface IDiamondWallet
    {
        bool IsServer { get; }

        /// <summary>서버 잔액을 한 번이라도 받았는지 (로컬은 항상 true). 그 전에는 다이아를 쓸 수 없어요.</summary>
        bool Ready { get; }

        /// <summary>다이아 받기. source: quest_daily / quest_weekly / quest_monthly / attendance / weekend / raid_tier / iap / dev</summary>
        void Earn(string source, long amount, string refId = "");

        /// <summary>다이아 쓰기. kind: shop(상점 상품 id) / look(의상 id). done(null) 이면 성공, 아니면 이유.</summary>
        void Spend(string kind, string refId, long price, Action<string> done);

        /// <summary>서버가 알려 준 잔액으로 맞춰요 (소환·쿠폰 응답 등).</summary>
        void ApplyServerBalance(long diamonds);

        /// <summary>레이드 순위 보상 (서버 모드에서만). previousSeason: 지난 시즌 보상인지.</summary>
        void ClaimRaidRank(bool previousSeason, Action<RaidRankClaim> done);
    }

    public class LocalDiamondWallet : IDiamondWallet
    {
        readonly GameManager game;

        public LocalDiamondWallet(GameManager game) { this.game = game; }

        public bool IsServer => false;
        public bool Ready => true;

        public void Earn(string source, long amount, string refId = "") => game.AddDiamonds(amount);

        public void Spend(string kind, string refId, long price, Action<string> done)
        {
            if (game.Save.diamonds < price) { done?.Invoke("다이아가 부족해요 (" + price + "개 필요)"); return; }
            game.Save.diamonds -= price;
            game.NotifyChanged();
            done?.Invoke(null);
        }

        public void ApplyServerBalance(long diamonds) { }

        public void ClaimRaidRank(bool previousSeason, Action<RaidRankClaim> done) =>
            done?.Invoke(new RaidRankClaim { ok = false, error = "서버 모드에서만 써요" });
    }

    public class UgsDiamondWallet : IDiamondWallet
    {
        const string Script = "wallet";

        readonly UgsClient ugs;
        readonly GameManager game;
        bool sending;
        bool syncing;

        [Serializable] class GetParams { public string action = "get"; public long localDiamonds; }
        [Serializable] class EarnParams { public string action = "earn"; public List<DiamondEarn> earns = new List<DiamondEarn>(); }
        [Serializable] class SpendParams { public string action; public string @ref; }
        [Serializable] class ClaimParams { public string action = "raid_claim"; public bool previous; }
        [Serializable] class EarnResult { public string id; public long granted; public bool duplicate; }
        [Serializable]
        class Output
        {
            public bool ok;
            public string error;
            public long diamonds = -1;
            public List<EarnResult> results = new List<EarnResult>();
            public int rank;
            public long rewardDiamonds;
            public int material;
        }

        public UgsDiamondWallet(UgsClient ugs, GameManager game)
        {
            this.ugs = ugs;
            this.game = game;
            ugs.SignedIn += Sync;
        }

        public bool IsServer => true;
        public bool Ready { get; private set; }

        List<DiamondEarn> Pending => game.Save.pendingDiamondEarns;

        long PendingSum()
        {
            long sum = 0;
            foreach (var e in Pending) sum += e.amount;
            return sum;
        }

        /// <summary>화면에 보일 다이아 = 서버 잔액 + 아직 서버가 확인 안 한 받기.</summary>
        void SetBalance(long server)
        {
            if (server < 0) return;
            long shown = server + PendingSum();
            if (game.Save.diamonds != shown)
            {
                game.Save.diamonds = shown;
                game.NotifyChanged();
            }
        }

        public void ApplyServerBalance(long diamonds)
        {
            SetBalance(diamonds);
            game.SaveNow();
        }

        /// <summary>로그인하면 서버 잔액을 받고, 밀린 받기를 보내요.</summary>
        public void Sync()
        {
            if (syncing) return;
            syncing = true;
            var p = new GetParams { localDiamonds = Math.Max(0, game.Save.diamonds - PendingSum()) };
            ugs.Call(Script, JsonUtility.ToJson(p), r =>
            {
                syncing = false;
                var o = Parse(r);
                if (o == null || !o.ok) return;
                Ready = true;
                SetBalance(o.diamonds);
                game.SaveNow();
                Flush();
            });
        }

        public void Earn(string source, long amount, string refId = "")
        {
            if (amount <= 0) return;
            game.AddDiamonds(amount); // 화면에는 바로 (서버가 확인하면 서버 잔액으로 맞춰요)
            Pending.Add(new DiamondEarn { id = Guid.NewGuid().ToString("N"), source = source, amount = amount, @ref = refId ?? "" });
            game.SaveNow();
            Flush();
        }

        void Flush()
        {
            if (!Ready) { Sync(); return; }
            if (sending || Pending.Count == 0) return;
            sending = true;
            var p = new EarnParams();
            for (int i = 0; i < Pending.Count && i < 50; i++) p.earns.Add(Pending[i]);
            ugs.Call(Script, JsonUtility.ToJson(p), r =>
            {
                sending = false;
                var o = Parse(r);
                if (o == null || !o.ok) return; // 다음 받기나 다음 로그인 때 다시 보내요
                long asked = 0, granted = 0;
                var done = new HashSet<string>();
                foreach (var e in o.results)
                {
                    done.Add(e.id);
                    if (!e.duplicate) granted += e.granted;
                }
                foreach (var e in p.earns) if (done.Contains(e.id)) asked += e.amount;
                Pending.RemoveAll(e => done.Contains(e.id));
                SetBalance(o.diamonds);
                game.SaveNow();
                if (granted < asked)
                    Debug.LogWarning("[Wallet] 서버가 기간 한도를 넘은 다이아 " + (asked - granted) + "개는 주지 않았어요.");
                if (Pending.Count > 0) Flush();
            });
        }

        public void Spend(string kind, string refId, long price, Action<string> done)
        {
            if (!Ready)
            {
                Sync();
                done?.Invoke("서버와 연결하는 중이에요. 잠시 뒤 다시 해 주세요");
                return;
            }
            if (game.Save.diamonds < price) { done?.Invoke("다이아가 부족해요 (" + price + "개 필요)"); return; }
            var p = new SpendParams { action = kind == "look" ? "spend_look" : "spend_shop", @ref = refId };
            ugs.Call(Script, JsonUtility.ToJson(p), r =>
            {
                var o = Parse(r);
                if (o == null) { done?.Invoke(r.error == "network" ? "인터넷 연결을 확인해 주세요" : "서버에 연결하지 못했어요. 다이아는 그대로예요"); return; }
                SetBalance(o.diamonds);
                game.SaveNow();
                if (o.ok) { done?.Invoke(null); return; }
                done?.Invoke(ErrorText(o.error));
            });
        }

        public void ClaimRaidRank(bool previousSeason, Action<RaidRankClaim> done)
        {
            if (!Ready) { Sync(); done?.Invoke(new RaidRankClaim { error = "서버와 연결하는 중이에요. 잠시 뒤 다시 해 주세요" }); return; }
            ugs.Call(Script, JsonUtility.ToJson(new ClaimParams { previous = previousSeason }), r =>
            {
                var o = Parse(r);
                if (o == null) { done?.Invoke(new RaidRankClaim { error = "인터넷 연결을 확인해 주세요" }); return; }
                SetBalance(o.diamonds);
                game.SaveNow();
                if (!o.ok) { done?.Invoke(new RaidRankClaim { error = ErrorText(o.error) }); return; }
                done?.Invoke(new RaidRankClaim { ok = true, rank = o.rank, diamonds = o.rewardDiamonds, material = o.material });
            });
        }

        static string ErrorText(string error)
        {
            switch (error)
            {
                case "not_enough_diamonds": return "다이아가 부족해요";
                case "limit": return "오늘은 더 살 수 없어요 (자정에 초기화)";
                case "already_claimed": return "이미 받은 보상이에요";
                case "no_record": return "이번 시즌 기록이 없어서 보상이 없어요";
                case "unknown_product":
                case "unknown_look": return "서버 가격표가 게임과 달라요 (서버 경제표를 다시 올려 주세요)";
                case "busy": return "잠시 뒤 다시 해 주세요";
                default: return "서버에서 처리하지 못했어요. 다이아는 그대로예요";
            }
        }

        static Output Parse(ServerResult r)
        {
            if (!r.ok) return null;
            try { return JsonUtility.FromJson<Output>(r.output); }
            catch (Exception) { return null; }
        }
    }
}
