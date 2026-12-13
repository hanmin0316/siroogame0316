using System;
using IdleGacha.Content;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 주말 던전 규칙: 토(다이아)/일(골드) 던전, 하루 입장 횟수(자정 초기화), 단계 개방, 입장/소탕/보상,
    /// 그리고 다이아 주간 한도. 요일 던전(DailyDungeonManager)과 같은 구조예요.
    /// 입장 횟수는 클리어하거나 소탕할 때만 줄어듭니다. 지면 횟수는 그대로예요.
    /// </summary>
    public class WeekendDungeonManager
    {
        readonly GameManager game;

        /// <summary>입장 횟수, 다이아 한도, 최고 단계가 바뀌면 호출 (팝업 갱신용)</summary>
        public event Action Changed;

        public WeekendDungeonManager(GameManager game)
        {
            this.game = game;
        }

        WeekendDungeonTable Table => game.Config.weekendDungeons;
        SaveData Save => game.Save;

        public DayOfWeek Today => GameClock.Today;
        public static bool IsWeekend(DayOfWeek day) => day == DayOfWeek.Saturday || day == DayOfWeek.Sunday;

        /// <summary>오늘의 주말 던전. 평일이면 null.</summary>
        public WeekendDungeonData TodayDungeon => IsWeekend(Today) ? Table.ForDay(Today) : null;

        public bool IsOpen(WeekendDungeonData dungeon) => dungeon != null && dungeon.day == Today;

        // ---------- 입장 횟수 ----------

        void ResetIfNewDay()
        {
            string today = GameClock.DateKey();
            if (!GameClock.IsAfter(today, Save.weekendDungeonDate)) return; // 날짜가 앞으로 갈 때만 (시계 되돌리기 방지)
            Save.weekendDungeonDate = today;
            Save.weekendDungeonEntriesUsed = 0;
        }

        public int EntriesPerDay => Table.entriesPerDay;

        public int EntriesLeft
        {
            get
            {
                ResetIfNewDay();
                return Mathf.Max(0, Table.entriesPerDay - Save.weekendDungeonEntriesUsed);
            }
        }

        /// <summary>다음 초기화(자정)까지 남은 시간.</summary>
        public TimeSpan TimeUntilReset => GameClock.Now.Date.AddDays(1) - GameClock.Now;

        void UseEntry()
        {
            ResetIfNewDay();
            Save.weekendDungeonEntriesUsed++;
            game.Quests.Report(QuestEvent.Dungeon); // 클리어·소탕할 때만 (지면 안 세요)
        }

        // ---------- 다이아 주간 한도 ----------

        void ResetIfNewWeek()
        {
            string week = GameClock.WeekKey();
            if (!GameClock.IsAfter(week, Save.weekendDiamondWeek)) return; // 주가 앞으로 갈 때만
            Save.weekendDiamondWeek = week;
            Save.weekendDiamondsThisWeek = 0;
        }

        /// <summary>
        /// 한 주 다이아 한도 = 소환 1회 가격 x 한도 횟수. 소환 가격(장비 소환 1회)을 바로 따라가서
        /// 가격을 바꿔도 "주당 소환 약 5회분" 이 유지돼요. (예전에는 300 으로 잘못 잡혀 약 30회분이 나왔어요)
        /// </summary>
        public long WeeklyDiamondCap
        {
            get
            {
                var gacha = game.Config.gachaEquipment;
                long perSummon = gacha != null && gacha.singleCost > 0 ? gacha.singleCost : Table.diamondsPerSummon;
                return perSummon * Table.weeklyDiamondCapSummons;
            }
        }

        public long DiamondsEarnedThisWeek
        {
            get
            {
                ResetIfNewWeek();
                return Save.weekendDiamondsThisWeek;
            }
        }

        public long DiamondsLeftThisWeek => Math.Max(0, WeeklyDiamondCap - DiamondsEarnedThisWeek);

        // ---------- 단계 ----------

        public int MaxUnlockedTier => Table.MaxUnlockedTier(Save.bestStage);
        public int MaxTier => Table.maxTier;
        public int UnlockStage(int tier) => Table.UnlockStage(tier);

        public int BestClearedTier(WeekendDungeonData dungeon) => (int)SaveData.Get(Save.weekendDungeonBestTier, dungeon.id);

        public bool IsInDungeon => game.Battle.Content is WeekendDungeonContent;

        /// <summary>이 단계를 깨면 받는 양 (다이아는 이번 주 남은 한도까지만).</summary>
        public double RewardFor(WeekendDungeonData dungeon, int tier)
        {
            double amount = BaseReward(dungeon, tier);
            if (dungeon.rewardType == WeekendRewardType.Diamond) amount = Math.Min(amount, DiamondsLeftThisWeek);
            return amount;
        }

        /// <summary>한도를 적용하기 전 단계 보상.</summary>
        public double BaseReward(WeekendDungeonData dungeon, int tier)
            => dungeon.Reward(tier, game.Config.stageTable, UnlockStage(tier));

        // ---------- 입장 / 소탕 ----------

        /// <summary>입장할 수 없으면 이유를, 가능하면 null 을 돌려줍니다.</summary>
        public string CheckEnter(WeekendDungeonData dungeon, int tier)
        {
            if (!IsOpen(dungeon)) return GameClock.KoreanDay(dungeon.day) + "요일에만 열려요";
            if (tier > MaxUnlockedTier) return "스테이지 " + game.Config.stageTable.StageLabel(UnlockStage(tier)) + " 도달 시 열려요";
            if (EntriesLeft <= 0) return "오늘 입장 횟수를 다 썼어요";
            if (dungeon.rewardType == WeekendRewardType.Diamond && DiamondsLeftThisWeek <= 0)
                return "이번 주 다이아 한도를 다 받았어요 (월요일 초기화)";
            if (game.IsInDungeon) return "이미 던전에 있어요";
            if (!game.Battle.IsRunning) return "전투 정리 중이에요. 잠시 후 다시 눌러 주세요";
            return null;
        }

        public string CheckSweep(WeekendDungeonData dungeon, int tier)
        {
            string reason = CheckEnter(dungeon, tier);
            if (reason != null) return reason;
            if (tier > BestClearedTier(dungeon)) return "한 번 클리어한 단계만 소탕할 수 있어요";
            return null;
        }

        public bool Enter(WeekendDungeonData dungeon, int tier)
        {
            string reason = CheckEnter(dungeon, tier);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            game.Battle.StartContent(new WeekendDungeonContent(game, dungeon, tier));
            Changed?.Invoke();
            return true;
        }

        public bool Sweep(WeekendDungeonData dungeon, int tier)
        {
            string reason = CheckSweep(dungeon, tier);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            UseEntry();
            GrantReward(dungeon, tier, "소탕 완료!");
            return true;
        }

        /// <summary>던전을 포기하고 사냥으로 돌아갑니다. 입장 횟수는 쓰지 않아요.</summary>
        public bool Leave()
        {
            if (!IsInDungeon || !game.Battle.IsRunning) return false; // 클리어 직후 보상 처리 중이면 그대로 둠
            game.StartStage();
            Changed?.Invoke();
            return true;
        }

        // ---------- 전투 결과 (WeekendDungeonContent 가 호출) ----------

        public void OnCleared(WeekendDungeonData dungeon, int tier)
        {
            UseEntry();
            if (tier > BestClearedTier(dungeon)) SaveData.Set(Save.weekendDungeonBestTier, dungeon.id, tier);
            GrantReward(dungeon, tier, dungeon.displayName + " 클리어!");
            game.StartStage();
        }

        public void OnFailed(WeekendDungeonData dungeon, int tier)
        {
            game.UI.Toast("던전 실패... 입장 횟수는 그대로예요", new Color(1f, 0.5f, 0.5f));
            game.StartStage();
            Changed?.Invoke();
        }

        void GrantReward(WeekendDungeonData dungeon, int tier, string title)
        {
            double amount = RewardFor(dungeon, tier);
            if (dungeon.rewardType == WeekendRewardType.Diamond)
            {
                long diamonds = (long)amount;
                ResetIfNewWeek();
                Save.weekendDiamondsThisWeek += diamonds;
                game.Backend.Wallet.Earn("weekend", diamonds);
            }
            else
            {
                game.AddGold(amount);
            }
            game.SaveNow();
            game.UI.Toast(title + "  " + dungeon.RewardName + " +" + NumberFormat.Short(amount), dungeon.themeColor);
            Changed?.Invoke();
        }

        /// <summary>개발용: 오늘 입장 횟수와 이번 주 다이아 한도를 되돌립니다.</summary>
        public void ResetForTesting()
        {
            Save.weekendDungeonEntriesUsed = 0;
            Save.weekendDiamondsThisWeek = 0;
            Changed?.Invoke();
        }
    }
}
