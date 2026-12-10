using System;
using IdleGacha.Content;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 요일 던전 규칙: 오늘 열린 던전, 하루 입장 횟수(자정 초기화), 단계 개방, 입장/소탕/보상.
    /// 입장 횟수는 클리어하거나 소탕할 때만 줄어듭니다. 지면 횟수는 그대로예요.
    /// </summary>
    public class DailyDungeonManager
    {
        readonly GameManager game;

        /// <summary>입장 횟수, 재료, 최고 단계가 바뀌면 호출 (팝업 갱신용)</summary>
        public event Action Changed;

        public DailyDungeonManager(GameManager game)
        {
            this.game = game;
        }

        DailyDungeonTable Table => game.Config.dailyDungeons;
        SaveData Save => game.Save;

        public static DateTime Now => DateTime.Now; // 기기 현지 시각 기준
        public DayOfWeek Today => Now.DayOfWeek;
        public static bool IsWeekday(DayOfWeek day) => day != DayOfWeek.Saturday && day != DayOfWeek.Sunday;

        /// <summary>오늘의 요일 던전. 주말이면 null.</summary>
        public DailyDungeonData TodayDungeon => IsWeekday(Today) ? Table.ForDay(Today) : null;

        public bool IsOpen(DailyDungeonData dungeon)
        {
            if (dungeon == null) return false;
            return Table.openAllDaysForTesting || dungeon.day == Today;
        }

        // ---------- 입장 횟수 ----------

        void ResetIfNewDay()
        {
            string today = Now.ToString("yyyy-MM-dd");
            if (Save.dailyDungeonDate == today) return;
            Save.dailyDungeonDate = today;
            Save.dailyDungeonEntriesUsed = 0;
        }

        public int EntriesPerDay => Table.entriesPerDay;

        public int EntriesLeft
        {
            get
            {
                ResetIfNewDay();
                return Mathf.Max(0, Table.entriesPerDay - Save.dailyDungeonEntriesUsed);
            }
        }

        /// <summary>다음 초기화(자정)까지 남은 시간.</summary>
        public TimeSpan TimeUntilReset => Now.Date.AddDays(1) - Now;

        void UseEntry()
        {
            ResetIfNewDay();
            Save.dailyDungeonEntriesUsed++;
        }

        // ---------- 단계 ----------

        public int MaxUnlockedTier => Table.MaxUnlockedTier(Save.bestStage);
        public int MaxTier => Table.maxTier;
        public int UnlockStage(int tier) => Table.UnlockStage(tier);

        public int BestClearedTier(DailyDungeonData dungeon) => (int)SaveData.Get(Save.dailyDungeonBestTier, dungeon.id);

        public bool IsInDungeon => game.Battle.Content is DailyDungeonContent;

        // ---------- 입장 / 소탕 ----------

        /// <summary>입장할 수 없으면 이유를, 가능하면 null 을 돌려줍니다.</summary>
        public string CheckEnter(DailyDungeonData dungeon, int tier)
        {
            if (!IsOpen(dungeon)) return KoreanDay(dungeon.day) + "요일에만 열려요";
            if (tier > MaxUnlockedTier) return "스테이지 " + game.Config.stageTable.StageLabel(UnlockStage(tier)) + " 도달 시 열려요";
            if (EntriesLeft <= 0) return "오늘 입장 횟수를 다 썼어요";
            if (IsInDungeon) return "이미 던전에 있어요";
            if (!game.Battle.IsRunning) return "전투 정리 중이에요. 잠시 후 다시 눌러 주세요";
            return null;
        }

        public string CheckSweep(DailyDungeonData dungeon, int tier)
        {
            string reason = CheckEnter(dungeon, tier);
            if (reason != null) return reason;
            if (tier > BestClearedTier(dungeon)) return "한 번 클리어한 단계만 소탕할 수 있어요";
            return null;
        }

        public bool Enter(DailyDungeonData dungeon, int tier)
        {
            string reason = CheckEnter(dungeon, tier);
            if (reason != null)
            {
                game.UI.Toast(reason, new Color(1f, 0.6f, 0.6f));
                return false;
            }
            game.Battle.StartContent(new DailyDungeonContent(game, dungeon, tier));
            Changed?.Invoke();
            return true;
        }

        public bool Sweep(DailyDungeonData dungeon, int tier)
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

        // ---------- 전투 결과 (DailyDungeonContent 가 호출) ----------

        public void OnCleared(DailyDungeonData dungeon, int tier)
        {
            UseEntry();
            if (tier > BestClearedTier(dungeon)) SaveData.Set(Save.dailyDungeonBestTier, dungeon.id, tier);
            GrantReward(dungeon, tier, dungeon.displayName + " 클리어!");
            game.StartStage();
        }

        public void OnFailed(DailyDungeonData dungeon, int tier)
        {
            game.UI.Toast("던전 실패... 입장 횟수는 그대로예요", new Color(1f, 0.5f, 0.5f));
            game.StartStage();
            Changed?.Invoke();
        }

        void GrantReward(DailyDungeonData dungeon, int tier, string title)
        {
            double amount = dungeon.Reward(tier);
            game.AddMaterial(dungeon.materialId, amount);
            game.SaveNow();
            game.UI.Toast(title + "  " + dungeon.materialName + " +" + NumberFormat.Short(amount), dungeon.themeColor);
            Changed?.Invoke();
        }

        public static string KoreanDay(DayOfWeek day)
        {
            string[] names = { "일", "월", "화", "수", "목", "금", "토" };
            return names[(int)day];
        }
    }
}
