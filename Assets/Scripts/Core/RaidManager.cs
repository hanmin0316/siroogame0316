using System;
using System.Collections.Generic;
using IdleGacha.Content;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 레이드 규칙.
    /// - 기본 사냥 최고 스테이지가 unlockStage 이상이면 열려요.
    /// - 월~토요일에만 도전할 수 있고, 한 주에 entriesPerWeek 번 (월요일 0시 초기화).
    /// - 제한 시간 동안 보스에게 준 피해량으로 보상 단계가 정해져요. 1단계에도 못 미치면 입장 횟수를 쓰지 않아요.
    /// - 한 주(시즌) 동안 준 피해량을 모두 더한 값으로 주간 랭킹을 매기고, 일요일은 정산일이에요.
    ///   일요일에 순위 보상을 받을 수 있고, 일요일에 못 받았으면 다음 주에 지난 시즌 보상으로 받을 수 있어요.
    /// </summary>
    public class RaidManager
    {
        readonly GameManager game;
        readonly IRaidRanking ranking;

        /// <summary>입장 횟수, 기록, 랭킹 보상 상태가 바뀌면 호출 (창 갱신용)</summary>
        public event Action Changed;

        public RaidManager(GameManager game)
        {
            this.game = game;
            // 로컬(가상 경쟁자) / 서버(UGS) 랭킹은 GameBackend 가 설정(backend.json)에 맞춰 골라 줘요.
            ranking = game.Backend.Ranking;
        }

        public RaidData Raid => game.Config.raid;
        SaveData Save => game.Save;

        // ---------- 테스트용: 스테이지 조건 무시 ----------

        const string IgnoreUnlockKey = "idlegacha_debug_raid_ignore_unlock";
        static bool DebugAllowed => Application.isEditor || Debug.isDebugBuild;

        /// <summary>테스트용: 켜면 스테이지가 낮아도 레이드가 열려요 (에디터/개발용 빌드에서만).</summary>
        public static bool DebugIgnoreUnlock
        {
            get => DebugAllowed && PlayerPrefs.GetInt(IgnoreUnlockKey, 0) == 1;
            set
            {
                if (value) PlayerPrefs.SetInt(IgnoreUnlockKey, 1);
                else PlayerPrefs.DeleteKey(IgnoreUnlockKey);
                PlayerPrefs.Save();
            }
        }

        // ---------- 시즌 (주) ----------

        public string SeasonKey
        {
            get
            {
                ResetIfNewWeek();
                return Save.raidWeek;
            }
        }

        void ResetIfNewWeek()
        {
            string week = GameClock.WeekKey();
            if (!GameClock.IsAfter(week, Save.raidWeek)) return; // 주가 앞으로 갈 때만 (시계 되돌리기 방지)

            // 지난 시즌 보상을 아직 안 받았으면 보관해 둬요
            if (!string.IsNullOrEmpty(Save.raidWeek) && Save.raidSeasonScore > 0 && Save.raidRankClaimedWeek != Save.raidWeek)
            {
                Save.raidPrevWeek = Save.raidWeek;
                Save.raidPrevScore = Save.raidSeasonScore;
                Save.raidPrevBaseline = Save.raidSeasonBaseline;
            }

            Save.raidWeek = week;
            Save.raidEntriesUsed = 0;
            Save.raidSeasonScore = 0;
            Save.raidSeasonBaseline = EstimateWeeklyDamage();
        }

        /// <summary>
        /// 지금 파티로 한 주 동안 낼 법한 피해량 추정치. 가상 경쟁자 점수의 기준이에요.
        /// 시즌이 시작될 때 한 번 정해서 그 주 동안은 바뀌지 않아요.
        /// </summary>
        double EstimateWeeklyDamage()
        {
            double dps = 0;
            foreach (var h in game.Config.party)
            {
                double one = h.attack / Math.Max(0.1, h.attackInterval);
                if (h.role == HeroRole.Healer) one *= 0.5;
                dps += one;
            }
            dps *= game.WeaponAttackMultiplier;
            return Math.Max(100, dps * Raid.timeLimitSeconds * 0.7 * Raid.entriesPerWeek);
        }

        /// <summary>일요일은 정산일: 레이드는 닫히고 순위가 확정돼요.</summary>
        public bool IsSettlementDay => GameClock.Today == DayOfWeek.Sunday;

        /// <summary>시즌 진행도 0~1. 월요일 0시 = 0, 토요일 24시(일요일) = 1.</summary>
        public float SeasonProgress
        {
            get
            {
                if (IsSettlementDay) return 1f;
                int sinceMonday = ((int)GameClock.Today + 6) % 7; // 월=0 … 토=5
                double days = sinceMonday + GameClock.Now.TimeOfDay.TotalDays;
                return Mathf.Clamp01((float)(days / 6.0));
            }
        }

        /// <summary>이번 시즌이 끝날 때까지 (토요일 24시) 남은 시간. 일요일이면 0.</summary>
        public TimeSpan TimeUntilSeasonEnd
        {
            get
            {
                if (IsSettlementDay) return TimeSpan.Zero;
                int sinceMonday = ((int)GameClock.Today + 6) % 7;
                var end = GameClock.Now.Date.AddDays(6 - sinceMonday);
                return end - GameClock.Now;
            }
        }

        /// <summary>다음 주 월요일 0시 (입장 횟수 초기화, 새 시즌)까지 남은 시간.</summary>
        public TimeSpan TimeUntilWeeklyReset
        {
            get
            {
                var today = GameClock.Now.Date;
                int sinceMonday = ((int)today.DayOfWeek + 6) % 7;
                return today.AddDays(7 - sinceMonday) - GameClock.Now;
            }
        }

        public double SeasonScore
        {
            get
            {
                ResetIfNewWeek();
                return Save.raidSeasonScore;
            }
        }

        public List<RaidRankEntry> CurrentBoard()
        {
            ResetIfNewWeek();
            return WithMyName(ranking.GetBoard(Save.raidWeek, Save.raidSeasonScore, Save.raidSeasonBaseline, SeasonProgress));
        }

        /// <summary>랭킹의 내 줄에 "나" 대신 내 닉네임을 써요.</summary>
        List<RaidRankEntry> WithMyName(List<RaidRankEntry> board)
        {
            if (board == null || string.IsNullOrEmpty(Save.nickname)) return board;
            for (int i = 0; i < board.Count; i++)
            {
                if (!board[i].isMe) continue;
                var e = board[i];
                e.name = Save.nickname;
                board[i] = e;
            }
            return board;
        }

        /// <summary>순위표를 받아 왔는지 (서버 랭킹은 처음 열 때 잠깐 걸려요).</summary>
        public bool BoardReady(bool previousSeason)
        {
            string season = previousSeason ? ClaimableSeason : Save.raidWeek;
            return season == null || ranking.HasBoard(season);
        }

        /// <summary>참가 인원 (서버 랭킹은 전체 인원, 가상 랭킹은 순위표 줄 수).</summary>
        public int PlayerCount(List<RaidRankEntry> board, bool previousSeason)
        {
            string season = previousSeason ? ClaimableSeason : Save.raidWeek;
            int total = season != null ? ranking.TotalPlayers(season) : 0;
            return Mathf.Max(total, board != null ? board.Count : 0);
        }

        public static int MyRank(List<RaidRankEntry> board)
        {
            foreach (var e in board) if (e.isMe) return e.rank;
            return board.Count;
        }

        // ---------- 랭킹 보상 ----------

        /// <summary>지금 받을 수 있는 랭킹 보상이 어느 시즌 것인지. 없으면 null.</summary>
        public string ClaimableSeason
        {
            get
            {
                ResetIfNewWeek();
                if (IsSettlementDay && Save.raidSeasonScore > 0 && Save.raidRankClaimedWeek != Save.raidWeek) return Save.raidWeek;
                if (!string.IsNullOrEmpty(Save.raidPrevWeek) && Save.raidPrevScore > 0 && Save.raidRankClaimedWeek != Save.raidPrevWeek)
                    return Save.raidPrevWeek;
                return null;
            }
        }

        public bool IsClaimingPreviousSeason => ClaimableSeason != null && ClaimableSeason != Save.raidWeek;

        /// <summary>받을 수 있는 시즌의 최종 순위표.</summary>
        public List<RaidRankEntry> ClaimableBoard()
        {
            string season = ClaimableSeason;
            if (season == null) return null;
            if (season == Save.raidWeek) return WithMyName(ranking.GetBoard(season, Save.raidSeasonScore, Save.raidSeasonBaseline, 1f));
            return WithMyName(ranking.GetBoard(season, Save.raidPrevScore, Save.raidPrevBaseline, 1f));
        }

        public bool ClaimRankReward()
        {
            string season = ClaimableSeason;
            if (season == null)
            {
                game.UI.Toast(IsSettlementDay ? "받을 랭킹 보상이 없어요 (이번 주 기록이 없음)" : "랭킹 보상은 일요일 정산 때 받을 수 있어요",
                    new Color(1f, 0.6f, 0.6f));
                return false;
            }
            if (game.Backend.Wallet.IsServer)
            {
                ClaimRankRewardOnServer(season);
                return true;
            }
            if (!ranking.HasBoard(season))
            {
                game.UI.Toast("순위를 불러오는 중이에요. 잠시 뒤 다시 눌러 주세요", new Color(1f, 0.6f, 0.6f));
                ClaimableBoard(); // 아직 안 받았으면 받기 시작
                return false;
            }
            var board = ClaimableBoard();
            int rank = MyRank(board);
            var reward = Raid.RankReward(rank);

            Save.raidRankClaimedWeek = season;
            if (season == Save.raidPrevWeek)
            {
                Save.raidPrevWeek = "";
                Save.raidPrevScore = 0;
            }

            if (reward == null)
            {
                game.SaveNow();
                game.UI.Toast("최종 " + rank + "위! 이번에는 보상 구간 밖이에요", Color.white);
            }
            else
            {
                game.Backend.Wallet.Earn("raid_rank", reward.diamonds);
                game.AddMaterial(Raid.materialId, reward.material);
                game.SaveNow();
                game.UI.Toast("최종 " + rank + "위 보상!  다이아 +" + reward.diamonds + "  " + Raid.materialName + " +" + reward.material,
                    Raid.themeColor);
            }
            Changed?.Invoke();
            return true;
        }

        bool claiming; // 서버 응답을 기다리는 중

        /// <summary>서버 모드: 순위와 보상을 서버가 리더보드에서 직접 계산해요 (폰 기록을 고쳐도 소용없어요).</summary>
        void ClaimRankRewardOnServer(string season)
        {
            if (claiming) return;
            claiming = true;
            bool previous = season != Save.raidWeek;
            game.Backend.Wallet.ClaimRaidRank(previous, r =>
            {
                claiming = false;
                if (r == null || !r.ok)
                {
                    string why = r != null ? r.error : "보상을 받지 못했어요";
                    game.UI.Toast(why, new Color(1f, 0.6f, 0.6f));
                    // 서버가 이미 받았다거나 기록이 없다고 하면 다시 안 띄워요
                    if (why == "이미 받은 보상이에요" || why == "이번 시즌 기록이 없어서 보상이 없어요") MarkClaimed(season);
                    Changed?.Invoke();
                    return;
                }
                MarkClaimed(season);
                if (r.material > 0) game.AddMaterial(Raid.materialId, r.material);
                game.SaveNow();
                if (r.diamonds <= 0 && r.material <= 0)
                    game.UI.Toast("최종 " + r.rank + "위! 이번에는 보상 구간 밖이에요", Color.white);
                else
                    game.UI.Toast("최종 " + r.rank + "위 보상!  다이아 +" + r.diamonds + "  " + Raid.materialName + " +" + r.material, Raid.themeColor);
                Changed?.Invoke();
            });
        }

        void MarkClaimed(string season)
        {
            Save.raidRankClaimedWeek = season;
            if (season == Save.raidPrevWeek)
            {
                Save.raidPrevWeek = "";
                Save.raidPrevScore = 0;
            }
            game.SaveNow();
        }

        // ---------- 입장 횟수 ----------

        public int EntriesPerWeek => Raid.entriesPerWeek;

        public int EntriesLeft
        {
            get
            {
                ResetIfNewWeek();
                return Mathf.Max(0, Raid.entriesPerWeek - Save.raidEntriesUsed);
            }
        }

        void UseEntry()
        {
            ResetIfNewWeek();
            Save.raidEntriesUsed++;
            game.Quests.Report(QuestEvent.Raid); // 도전·소탕 1회 (1단계 미만이면 안 세요)
        }

        // ---------- 기록 ----------

        public bool IsUnlocked => Save.bestStage >= Raid.unlockStage || DebugIgnoreUnlock;
        public double BestDamage => Save.raidBestDamage;
        public int BestTier => Raid.TierFor(Save.raidBestDamage);
        public bool IsInRaid => game.Battle.Content is RaidContent;

        // ---------- 입장 / 소탕 ----------

        public string CheckEnter()
        {
            if (!IsUnlocked) return "스테이지 " + game.Config.stageTable.StageLabel(Raid.unlockStage) + " 도달 시 열려요";
            if (IsSettlementDay) return "일요일은 랭킹 정산일이라 레이드가 닫혀요";
            if (EntriesLeft <= 0) return "이번 주 입장 횟수를 다 썼어요 (월요일 초기화)";
            if (game.IsInDungeon) return "이미 던전에 있어요";
            if (!game.Battle.IsRunning) return "전투 정리 중이에요. 잠시 후 다시 눌러 주세요";
            return null;
        }

        public string CheckSweep()
        {
            string reason = CheckEnter();
            if (reason != null) return reason;
            if (BestTier <= 0) return "한 번 보상 단계에 도달해야 소탕할 수 있어요";
            return null;
        }

        public bool Enter()
        {
            string reason = CheckEnter();
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            game.Battle.StartContent(new RaidContent(game, Raid));
            Changed?.Invoke();
            return true;
        }

        /// <summary>소탕: 전투 없이 최고 기록만큼 피해를 준 걸로 쳐요 (보상과 시즌 점수 모두).</summary>
        public bool Sweep()
        {
            string reason = CheckSweep();
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            Record(BestDamage, "소탕 완료!");
            return true;
        }

        /// <summary>레이드를 포기하고 사냥으로 돌아갑니다. 입장 횟수는 쓰지 않아요.</summary>
        public bool Leave()
        {
            if (!IsInRaid || !game.Battle.IsRunning) return false;
            game.StartStage();
            Changed?.Invoke();
            return true;
        }

        // ---------- 전투 결과 (RaidContent 가 호출) ----------

        public void OnFinished(double damage, string reason)
        {
            damage = Math.Floor(damage);
            if (Raid.TierFor(damage) <= 0)
            {
                game.UI.Toast(reason + "  피해량 " + NumberFormat.Short(damage) + " (1단계 미만, 입장 횟수는 그대로예요)",
                    new Color(1f, 0.6f, 0.6f));
            }
            else
            {
                if (damage > Save.raidBestDamage) Save.raidBestDamage = damage;
                Record(damage, reason);
            }
            game.StartStage();
            Changed?.Invoke();
        }

        void Record(double damage, string title)
        {
            UseEntry();
            Save.raidSeasonScore += damage;
            ranking.SubmitScore(Save.raidWeek, Save.raidSeasonScore);
            int tier = Raid.TierFor(damage);
            var reward = Raid.Reward(tier);
            string text = title + "  피해량 " + NumberFormat.Short(damage) + " (" + tier + "단계)";
            if (reward != null)
            {
                game.Backend.Wallet.Earn("raid_tier", reward.diamonds);
                game.AddMaterial(Raid.materialId, reward.material);
                text += "\n다이아 +" + reward.diamonds + "  " + Raid.materialName + " +" + reward.material;
            }
            game.SaveNow();
            game.UI.Toast(text, Raid.themeColor);
            Changed?.Invoke();
        }

        // ---------- 테스트 ----------

        public void NotifyChanged() => Changed?.Invoke();

        /// <summary>개발용: 이번 주 입장 횟수를 되돌려요.</summary>
        public void ResetEntriesForTesting()
        {
            ResetIfNewWeek();
            Save.raidEntriesUsed = 0;
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 이번 시즌 점수, 최고 기록, 랭킹 보상 수령 기록을 지우고 경쟁자 기준값을 다시 계산해요.</summary>
        public void ResetSeasonForTesting()
        {
            ResetIfNewWeek();
            Save.raidEntriesUsed = 0;
            Save.raidSeasonScore = 0;
            Save.raidBestDamage = 0;
            Save.raidRankClaimedWeek = "";
            Save.raidPrevWeek = "";
            Save.raidPrevScore = 0;
            Save.raidSeasonBaseline = EstimateWeeklyDamage();
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 이번 시즌 점수를 올려 순위가 바뀌는지 봐요.</summary>
        public void AddSeasonScoreForTesting(double amount)
        {
            ResetIfNewWeek();
            Save.raidSeasonScore += amount;
            ranking.SubmitScore(Save.raidWeek, Save.raidSeasonScore);
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 진행 중인 레이드의 남은 시간을 줄여요.</summary>
        public void SkipTimeForTesting(float secondsLeft)
        {
            if (IsInRaid) game.Battle.SetTimeLeft(secondsLeft);
        }
    }
}
