using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>퀘스트가 언제 초기화되는지. 모두 한국 시간(UTC+9) 0시 기준이에요.</summary>
    public enum QuestPeriod
    {
        Daily,   // 매일 0시
        Weekly,  // 매주 월요일 0시
        Monthly  // 매달 1일 0시
    }

    /// <summary>퀘스트가 세는 행동.</summary>
    public enum QuestEvent
    {
        Login,        // 접속 (하루에 한 번만 1 올라가요)
        MonsterKill,  // 몬스터 처치 (사냥·던전·레이드 모두)
        BossKill,     // 보스 처치
        StageClear,   // 사냥 스테이지 클리어
        Summon,       // 장비·스킬 소환 횟수 (10연차 = 10)
        Enhance,      // 강화 시도 (무기 강화, 장비 강화, 스킬 레벨업, 소환 아이템 레벨업)
        Dungeon,      // 요일·주말 던전 클리어 또는 소탕
        Raid,         // 레이드 도전 또는 소탕
        ShopBuy,      // 상점 구매 (골드·다이아 상품)
        ClearAll      // 같은 기간의 다른 퀘스트를 모두 받기 (보너스 퀘스트)
    }

    /// <summary>보상 종류.</summary>
    public enum QuestRewardType
    {
        Gold,      // 골드 amount 개
        IdleGold,  // 지금 스테이지 방치 수익 amount 시간분 골드 (스테이지가 오를수록 많아져요)
        Diamond,   // 다이아 amount 개
        Material   // 성장 재료 (id 의 재료를 amount 개)
    }

    /// <summary>보상 한 개.</summary>
    [Serializable]
    public class QuestReward
    {
        public QuestRewardType type = QuestRewardType.Gold;
        [Tooltip("type 이 Material 일 때 재료 id (enhance_stone, skill_book, exp_potion, star_shard, breakthrough_ore)")]
        public string id = "";
        [Min(0)] public double amount = 1;
    }

    /// <summary>퀘스트 한 개. 인스펙터에서 이름, 목표, 보상을 바꿀 수 있어요.</summary>
    [Serializable]
    public class QuestData
    {
        [Tooltip("저장 데이터에 쓰는 id. 다른 퀘스트와 겹치지 않게 (바꾸면 그 퀘스트 진행이 처음부터 다시 세져요)")]
        public string id = "quest";
        public string displayName = "퀘스트";
        public QuestPeriod period = QuestPeriod.Daily;
        public QuestEvent type = QuestEvent.MonsterKill;
        [Tooltip("목표 횟수. ClearAll 은 0 으로 두면 같은 기간의 다른 퀘스트 수가 목표가 돼요")]
        [Min(0)] public int target = 1;
        public List<QuestReward> rewards = new List<QuestReward>();
    }

    /// <summary>출석부 하루 칸.</summary>
    [Serializable]
    public class AttendanceDay
    {
        public List<QuestReward> rewards = new List<QuestReward>();
        [Tooltip("켜면 출석부에서 크게 강조돼요 (7일째, 28일째 같은 특별 보상)")]
        public bool highlight;
    }

    /// <summary>
    /// 출석 이벤트 + 일일/주간/월간 퀘스트 표. 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 Data/Quests 폴더에 생겨요.
    /// 다이아 보상은 유료 다이아 가치를 지키려고 적게 잡았어요 (소환 1회 = 다이아 50).
    /// </summary>
    [CreateAssetMenu(fileName = "QuestTable", menuName = "IdleGacha/Quest Table")]
    public class QuestTable : ScriptableObject
    {
        [Tooltip("출석부 칸 (순서대로 1일째, 2일째 …). 마지막 날까지 받으면 다음 날 1일째부터 다시 시작해요")]
        public List<AttendanceDay> attendance = new List<AttendanceDay>();
        public List<QuestData> quests = new List<QuestData>();

        public IEnumerable<QuestData> InPeriod(QuestPeriod period)
        {
            foreach (var q in quests)
            {
                if (q != null && q.period == period) yield return q;
            }
        }

        public QuestData Find(string id)
        {
            foreach (var q in quests) if (q != null && q.id == id) return q;
            return null;
        }

        public bool IsValid() => attendance != null && attendance.Count > 0 && quests != null && quests.Count > 0;
    }
}
