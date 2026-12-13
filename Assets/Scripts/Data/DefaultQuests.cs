using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 출석 이벤트와 일일/주간/월간 퀘스트 기본값.
    ///
    /// 다이아는 적게 잡았어요 (소환 1회 = 다이아 50, 유료 다이아 가치 보호).
    ///   · 일일: 모두 완료 보너스 20 → 한 주 140
    ///   · 주간: 모두 완료 보너스 100
    ///   · 월간: 모두 완료 보너스 200
    ///   · 출석: 28일 동안 680 (7·14·21일째 100, 28일째 300, 4·11·18·25일째 20)
    ///   → 매일 다 하면 한 달 약 1,880개 = 소환 약 37회. (주말 던전 다이아 한도와 따로 셉니다)
    /// 나머지 보상은 골드(방치 수익 몇 시간분이라 스테이지가 오를수록 같이 커져요)와 성장 재료예요.
    /// </summary>
    public static partial class DefaultData
    {
        public static QuestTable CreateQuests()
        {
            var t = ScriptableObject.CreateInstance<QuestTable>();
            t.name = "QuestTable";

            // ---------- 출석부 28일 ----------
            for (int day = 1; day <= 28; day++)
            {
                var d = new AttendanceDay();
                if (day == 28)
                {
                    d.rewards.Add(Diamond(300));
                    d.rewards.Add(Mat("breakthrough_ore", 20));
                    d.highlight = true;
                }
                else if (day % 7 == 0)
                {
                    d.rewards.Add(Diamond(100));
                    d.highlight = true;
                }
                else
                {
                    switch (day % 7)
                    {
                        case 1: d.rewards.Add(IdleGold(2)); break;
                        case 2: d.rewards.Add(Mat("enhance_stone", 10)); break;
                        case 3: d.rewards.Add(Mat("skill_book", 5)); break;
                        case 4: d.rewards.Add(Diamond(20)); break;
                        case 5: d.rewards.Add(Mat("exp_potion", 10)); break;
                        default: d.rewards.Add(IdleGold(3)); break;
                    }
                }
                t.attendance.Add(d);
            }

            // ---------- 일일 (매일 0시 초기화) ----------
            t.quests.Add(Q("d_login", "접속하기", QuestPeriod.Daily, QuestEvent.Login, 1, IdleGold(0.5)));
            t.quests.Add(Q("d_kill", "몬스터 100마리 처치", QuestPeriod.Daily, QuestEvent.MonsterKill, 100, IdleGold(1)));
            t.quests.Add(Q("d_stage", "스테이지 3번 클리어", QuestPeriod.Daily, QuestEvent.StageClear, 3, Mat("enhance_stone", 3)));
            t.quests.Add(Q("d_summon", "소환 10회", QuestPeriod.Daily, QuestEvent.Summon, 10, Mat("skill_book", 2)));
            t.quests.Add(Q("d_enhance", "강화 3회 (무기·장비·스킬)", QuestPeriod.Daily, QuestEvent.Enhance, 3, Mat("enhance_stone", 3)));
            t.quests.Add(Q("d_dungeon", "요일·주말 던전 1회", QuestPeriod.Daily, QuestEvent.Dungeon, 1, IdleGold(1)));
            t.quests.Add(Q("d_shop", "상점에서 1회 구매", QuestPeriod.Daily, QuestEvent.ShopBuy, 1, IdleGold(0.5)));
            t.quests.Add(Q("d_all", "일일 퀘스트 모두 완료", QuestPeriod.Daily, QuestEvent.ClearAll, 0, Diamond(20)));

            // ---------- 주간 (매주 월요일 0시 초기화) ----------
            t.quests.Add(Q("w_login", "5일 접속하기", QuestPeriod.Weekly, QuestEvent.Login, 5, IdleGold(3)));
            t.quests.Add(Q("w_kill", "몬스터 1,500마리 처치", QuestPeriod.Weekly, QuestEvent.MonsterKill, 1500, IdleGold(4)));
            t.quests.Add(Q("w_boss", "보스 20마리 처치", QuestPeriod.Weekly, QuestEvent.BossKill, 20, Mat("breakthrough_ore", 5)));
            t.quests.Add(Q("w_summon", "소환 50회", QuestPeriod.Weekly, QuestEvent.Summon, 50, Mat("skill_book", 10)));
            t.quests.Add(Q("w_enhance", "강화 20회", QuestPeriod.Weekly, QuestEvent.Enhance, 20, Mat("enhance_stone", 15)));
            t.quests.Add(Q("w_dungeon", "요일·주말 던전 7회", QuestPeriod.Weekly, QuestEvent.Dungeon, 7, Mat("star_shard", 5)));
            t.quests.Add(Q("w_raid", "레이드 2회 도전", QuestPeriod.Weekly, QuestEvent.Raid, 2, Mat("breakthrough_ore", 5)));
            t.quests.Add(Q("w_all", "주간 퀘스트 모두 완료", QuestPeriod.Weekly, QuestEvent.ClearAll, 0, Diamond(100)));

            // ---------- 월간 (매달 1일 0시 초기화) ----------
            t.quests.Add(Q("m_login", "20일 접속하기", QuestPeriod.Monthly, QuestEvent.Login, 20, IdleGold(8)));
            t.quests.Add(Q("m_stage", "스테이지 60번 클리어", QuestPeriod.Monthly, QuestEvent.StageClear, 60, Mat("breakthrough_ore", 10)));
            t.quests.Add(Q("m_summon", "소환 200회", QuestPeriod.Monthly, QuestEvent.Summon, 200, Mat("skill_book", 30)));
            t.quests.Add(Q("m_enhance", "강화 80회", QuestPeriod.Monthly, QuestEvent.Enhance, 80, Mat("enhance_stone", 40)));
            t.quests.Add(Q("m_dungeon", "요일·주말 던전 30회", QuestPeriod.Monthly, QuestEvent.Dungeon, 30, Mat("star_shard", 15)));
            t.quests.Add(Q("m_raid", "레이드 6회 도전", QuestPeriod.Monthly, QuestEvent.Raid, 6, Mat("breakthrough_ore", 10)));
            t.quests.Add(Q("m_all", "월간 퀘스트 모두 완료", QuestPeriod.Monthly, QuestEvent.ClearAll, 0, Diamond(200)));

            return t;
        }

        static QuestData Q(string id, string name, QuestPeriod period, QuestEvent type, int target, params QuestReward[] rewards)
        {
            var q = new QuestData { id = id, displayName = name, period = period, type = type, target = target };
            q.rewards.AddRange(rewards);
            return q;
        }

        static QuestReward Diamond(double amount) => new QuestReward { type = QuestRewardType.Diamond, amount = amount };
        static QuestReward IdleGold(double hours) => new QuestReward { type = QuestRewardType.IdleGold, amount = hours };
        static QuestReward Mat(string id, double amount) => new QuestReward { type = QuestRewardType.Material, id = id, amount = amount };
    }
}
