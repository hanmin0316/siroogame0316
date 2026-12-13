using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 출석 이벤트 + 일일/주간/월간 퀘스트.
    ///
    /// 초기화는 요일 던전·상점과 같은 게임 시계(GameClock)를 써요.
    ///   · 한국 시간(UTC+9) 0시 기준: 일일은 매일, 주간은 월요일, 월간은 매달 1일.
    ///   · 인터넷 시간 기준이라 폰 시계를 바꿔도 날짜가 넘어가지 않아요.
    ///   · 날짜는 앞으로만 가요 (시계를 미래로 돌렸다 되돌려도 또 초기화되지 않음).
    /// 출석은 하루에 한 칸씩 받아요 (연속 출석이 아니어도 돼요). 마지막 칸까지 받으면 다음 날 1일째부터 다시 시작해요.
    /// 진행은 다른 관리자들이 Report 로 알려 줘요 (몬스터 처치, 소환, 강화 …).
    /// </summary>
    public class QuestManager
    {
        readonly GameManager game;

        /// <summary>진행, 받기, 초기화가 일어나면 호출 (창 갱신용).</summary>
        public event Action Changed;

        public QuestManager(GameManager game)
        {
            this.game = game;
        }

        QuestTable Table => game.Config.quests;
        SaveData Save => game.Save;

        // ---------- 초기화 ----------

        static string MonthKey() => GameClock.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        /// <summary>날짜·주·달이 넘어갔으면 그 기간 퀘스트를 처음으로 돌려요. 바뀐 게 있으면 true.</summary>
        public bool CheckReset()
        {
            if (Save == null || Table == null) return false;
            bool changed = false;

            string month = MonthKey();
            if (GameClock.IsAfter(month, Save.questMonthKey))
            {
                Save.questMonthKey = month;
                ClearPeriod(QuestPeriod.Monthly);
                changed = true;
            }
            string week = GameClock.WeekKey();
            if (GameClock.IsAfter(week, Save.questWeekKey))
            {
                Save.questWeekKey = week;
                ClearPeriod(QuestPeriod.Weekly);
                changed = true;
            }
            string day = GameClock.DateKey();
            if (GameClock.IsAfter(day, Save.questDayKey))
            {
                Save.questDayKey = day;
                ClearPeriod(QuestPeriod.Daily);
                AddProgress(QuestEvent.Login, 1); // 새 날 첫 접속 (주간·월간 "N일 접속" 도 함께 올라가요)
                changed = true;
            }

            if (changed)
            {
                game.SaveNow();
                Changed?.Invoke();
            }
            return changed;
        }

        void ClearPeriod(QuestPeriod period)
        {
            foreach (var q in Table.InPeriod(period))
            {
                Save.questProgress.RemoveAll(e => e.id == q.id);
                Save.questClaimed.Remove(q.id);
            }
        }

        /// <summary>다음 초기화까지 남은 시간.</summary>
        public TimeSpan TimeUntilReset(QuestPeriod period)
        {
            var now = GameClock.Now;
            switch (period)
            {
                case QuestPeriod.Weekly:
                    int sinceMonday = ((int)now.DayOfWeek + 6) % 7;
                    return now.Date.AddDays(7 - sinceMonday) - now;
                case QuestPeriod.Monthly:
                    return new DateTime(now.Year, now.Month, 1).AddMonths(1) - now;
                default:
                    return now.Date.AddDays(1) - now;
            }
        }

        // ---------- 진행 ----------

        /// <summary>행동을 했을 때 다른 관리자가 불러요 (예: 몬스터 1마리 처치 → Report(MonsterKill)).</summary>
        public void Report(QuestEvent type, int amount = 1)
        {
            if (amount <= 0 || Save == null || Table == null) return;
            CheckReset();
            if (AddProgress(type, amount)) Changed?.Invoke();
        }

        bool AddProgress(QuestEvent type, int amount)
        {
            bool any = false;
            foreach (var q in Table.quests)
            {
                if (q == null || q.type != type || IsClaimed(q)) continue;
                double now = SaveData.Get(Save.questProgress, q.id);
                double next = Math.Min(Target(q), now + amount);
                if (next <= now) continue;
                SaveData.Set(Save.questProgress, q.id, next);
                any = true;
            }
            return any;
        }

        public IEnumerable<QuestData> Quests(QuestPeriod period) => Table.InPeriod(period);

        /// <summary>목표 횟수. "모두 완료" 퀘스트는 같은 기간 다른 퀘스트 수.</summary>
        public int Target(QuestData q)
        {
            if (q.type != QuestEvent.ClearAll) return Mathf.Max(1, q.target);
            if (q.target > 0) return q.target;
            int count = 0;
            foreach (var other in Table.InPeriod(q.period)) if (other.type != QuestEvent.ClearAll) count++;
            return Mathf.Max(1, count);
        }

        public int Progress(QuestData q)
        {
            if (q.type == QuestEvent.ClearAll)
            {
                int claimed = 0;
                foreach (var other in Table.InPeriod(q.period))
                    if (other.type != QuestEvent.ClearAll && IsClaimed(other)) claimed++;
                return Mathf.Min(claimed, Target(q));
            }
            return (int)Math.Min(Target(q), SaveData.Get(Save.questProgress, q.id));
        }

        public bool IsClaimed(QuestData q) => Save.questClaimed.Contains(q.id);
        public bool IsComplete(QuestData q) => Progress(q) >= Target(q);
        public bool CanClaim(QuestData q) => !IsClaimed(q) && IsComplete(q);

        public int ClaimableCount(QuestPeriod period)
        {
            int n = 0;
            foreach (var q in Table.InPeriod(period)) if (CanClaim(q)) n++;
            return n;
        }

        /// <summary>받을 수 있는 게 하나라도 있는지 (메인 화면 버튼의 빨간 점).</summary>
        public bool HasAnyClaimable =>
            ClaimableCount(QuestPeriod.Daily) + ClaimableCount(QuestPeriod.Weekly) + ClaimableCount(QuestPeriod.Monthly) > 0;

        // ---------- 받기 ----------

        public bool Claim(QuestData q)
        {
            CheckReset();
            if (q == null || IsClaimed(q))
            {
                game.UI.Toast("이미 받았어요", Color.white);
                return false;
            }
            if (!IsComplete(q))
            {
                game.UI.Toast("아직 완료하지 않았어요 (" + Progress(q) + "/" + Target(q) + ")", new Color(1f, 0.6f, 0.6f));
                return false;
            }
            Save.questClaimed.Add(q.id);
            string text = Grant(q.rewards, QuestSource(q.period));
            game.SaveNow();
            game.UI.Toast(q.displayName + " 완료!\n" + text, Theme.StarYellow);
            Changed?.Invoke();
            return true;
        }

        /// <summary>그 기간에 받을 수 있는 퀘스트를 한 번에 받아요 ("모두 완료" 보너스까지).</summary>
        public int ClaimAll(QuestPeriod period)
        {
            CheckReset();
            var rewards = new List<QuestReward>();
            int count = 0;
            // 일반 퀘스트를 먼저 받고, 그 덕에 채워지는 "모두 완료" 보너스도 이어서 받아요
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var q in Table.InPeriod(period))
                {
                    if ((pass == 0) == (q.type == QuestEvent.ClearAll) || !CanClaim(q)) continue;
                    Save.questClaimed.Add(q.id);
                    rewards.AddRange(q.rewards);
                    count++;
                }
            }
            if (count == 0)
            {
                game.UI.Toast("받을 보상이 없어요", Color.white);
                return 0;
            }
            string text = Grant(rewards, QuestSource(period));
            game.SaveNow();
            game.UI.Toast("퀘스트 " + count + "개 보상!\n" + text, Theme.StarYellow);
            Changed?.Invoke();
            return count;
        }

        // ---------- 출석 ----------

        public int AttendanceDays => Table.attendance.Count;

        /// <summary>지금 사이클에서 받은 칸 수 (0 ~ AttendanceDays).</summary>
        public int AttendanceClaimed => Mathf.Clamp(Save.attendanceDay, 0, AttendanceDays);

        /// <summary>오늘 출석 보상을 받을 수 있는지 (하루 한 번).</summary>
        public bool CanClaimAttendance => GameClock.IsAfter(GameClock.DateKey(), Save.attendanceDate);

        /// <summary>오늘 받을 (또는 오늘 받은) 칸 번호 (1부터).</summary>
        public int AttendanceToday
        {
            get
            {
                if (!CanClaimAttendance) return Mathf.Max(1, AttendanceClaimed);
                return AttendanceClaimed >= AttendanceDays ? 1 : AttendanceClaimed + 1;
            }
        }

        /// <summary>
        /// 이번 사이클에서 그 칸을 받았는지. 마지막 칸까지 받은 뒤 새 날이 오면
        /// 화면에서는 새 출석부(모두 안 받음)로 보여 줘요.
        /// </summary>
        public bool IsAttendanceClaimed(int day)
        {
            if (CanClaimAttendance && AttendanceClaimed >= AttendanceDays) return false;
            return day <= AttendanceClaimed;
        }

        public bool ClaimAttendance()
        {
            CheckReset();
            if (!CanClaimAttendance)
            {
                game.UI.Toast("오늘 출석 보상은 이미 받았어요. 내일 다시 와 주세요!", Color.white);
                return false;
            }
            int day = AttendanceToday;
            Save.attendanceDay = day;
            Save.attendanceDate = GameClock.DateKey();
            string text = Grant(Table.attendance[day - 1].rewards, "attendance");
            game.SaveNow();
            game.UI.Toast("출석 " + day + "일째!\n" + text, Theme.StarYellow);
            Changed?.Invoke();
            return true;
        }

        // ---------- 보상 ----------

        /// <summary>서버 다이아 지갑이 기간 한도를 셀 때 쓰는 이름.</summary>
        static string QuestSource(QuestPeriod period)
        {
            switch (period)
            {
                case QuestPeriod.Weekly: return "quest_weekly";
                case QuestPeriod.Monthly: return "quest_monthly";
                default: return "quest_daily";
            }
        }

        string Grant(List<QuestReward> rewards, string diamondSource)
        {
            // 같은 종류는 합쳐서 한 줄로 보여 줘요
            double gold = 0;
            long diamonds = 0;
            var materials = new List<ItemCount>();
            foreach (var r in rewards)
            {
                if (r == null || r.amount <= 0) continue;
                switch (r.type)
                {
                    case QuestRewardType.Gold: gold += r.amount; break;
                    case QuestRewardType.IdleGold: gold += IdleGoldAmount(r.amount); break;
                    case QuestRewardType.Diamond: diamonds += (long)r.amount; break;
                    case QuestRewardType.Material:
                        SaveData.Set(materials, r.id, SaveData.Get(materials, r.id) + r.amount);
                        break;
                }
            }

            var sb = new StringBuilder();
            if (gold > 0)
            {
                game.AddGold(gold);
                sb.Append("골드 +").Append(NumberFormat.Short(gold));
            }
            if (diamonds > 0)
            {
                game.Backend.Wallet.Earn(diamondSource, diamonds);
                if (sb.Length > 0) sb.Append("  ");
                sb.Append("다이아 +").Append(diamonds);
            }
            foreach (var m in materials)
            {
                game.AddMaterial(m.id, m.amount);
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(EquipmentManager.MaterialName(m.id)).Append(" +").Append(NumberFormat.Short(m.amount));
            }
            return sb.ToString();
        }

        double IdleGoldAmount(double hours) => Math.Max(1, Math.Floor(game.IdleGoldPerSecond() * 3600.0 * hours));

        /// <summary>보상 한 줄 설명 (창에 보여 줄 글자).</summary>
        public string RewardText(QuestReward r)
        {
            if (r == null) return "";
            switch (r.type)
            {
                case QuestRewardType.Gold: return "골드 " + NumberFormat.Short(r.amount);
                case QuestRewardType.IdleGold: return "골드 " + NumberFormat.Short(IdleGoldAmount(r.amount));
                case QuestRewardType.Diamond: return "다이아 " + NumberFormat.Short(r.amount);
                default: return EquipmentManager.MaterialName(r.id) + " " + NumberFormat.Short(r.amount);
            }
        }

        public string RewardText(List<QuestReward> rewards)
        {
            var sb = new StringBuilder();
            foreach (var r in rewards)
            {
                if (r == null || r.amount <= 0) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(RewardText(r));
            }
            return sb.ToString();
        }

        // ---------- 테스트 ----------

        /// <summary>개발용: 모든 퀘스트 진행과 출석을 처음으로 (다음 확인 때 새 날처럼 다시 시작해요).</summary>
        public void ResetForTesting()
        {
            Save.questProgress.Clear();
            Save.questClaimed.Clear();
            Save.questDayKey = "";
            Save.questWeekKey = "";
            Save.questMonthKey = "";
            Save.attendanceDate = "";
            CheckReset();
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 오늘 출석을 다시 받을 수 있게 해요 (다음 칸으로 넘어가요).</summary>
        public void AllowAttendanceAgainForTesting()
        {
            Save.attendanceDate = "";
            game.SaveNow();
            Changed?.Invoke();
        }

        /// <summary>개발용: 지금 기간의 퀘스트를 모두 완료 상태로.</summary>
        public void CompleteAllForTesting()
        {
            CheckReset();
            foreach (var q in Table.quests)
                if (q != null && q.type != QuestEvent.ClearAll) SaveData.Set(Save.questProgress, q.id, Target(q));
            game.SaveNow();
            Changed?.Invoke();
        }
    }
}
