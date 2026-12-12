using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>스테이지 난이도와 보상 곡선. 숫자만 바꾸면 밸런스가 바뀝니다.</summary>
    [CreateAssetMenu(fileName = "StageTable", menuName = "IdleGacha/Stage Table")]
    public class StageTable : ScriptableObject
    {
        [Min(1)] public int stagesPerChapter = 10;  // 1-1 ~ 1-10, 다음은 2-1
        [Min(1)] public int normalWavesPerStage = 3; // 일반 웨이브 수 (마지막에 보스 웨이브 1개 추가)
        [Min(1)] public int monstersPerWave = 3;

        [Header("스테이지마다 곱해지는 성장률")]
        [Tooltip("몬스터 체력. 예전 1.15 는 100스테이지에서 약 100만 배라 중간에 막혔어요 (docs/GROWTH_BALANCE.md)")]
        public float hpGrowth = 1.09f;
        [Tooltip("몬스터 공격력")]
        public float attackGrowth = 1.06f;
        public float goldGrowth = 1.12f;

        [Header("보스")]
        public float bossHpMultiplier = 8f;
        public float bossAttackMultiplier = 2f;
        public float bossGoldMultiplier = 10f;
        public float bossSizeMultiplier = 1.8f;

        [Header("챕터 (챕터마다 배경·몬스터·보스가 달라요. 다 돌면 1챕터부터 다시, 능력치는 계속 올라가요)")]
        public List<StageChapter> chapters = new List<StageChapter>();
        [Tooltip("개발용 빌드(에디터 포함)에서 위쪽 바에 개발자용 챕터·스테이지 이름을 작게 보여 줘요. 정식 빌드에서는 안 보여요")]
        public bool showDevNames = true;

        public bool HasChapters()
        {
            if (chapters == null || chapters.Count == 0) return false;
            foreach (var c in chapters) if (c == null || !c.IsValid()) return false;
            return true;
        }

        /// <summary>몇 번째 챕터인지 (1부터). 1-1 ~ 1-10 이 1챕터.</summary>
        public int ChapterNumber(int stage) => (stage - 1) / stagesPerChapter + 1;

        /// <summary>챕터 안에서 몇 번째 스테이지인지 (0부터).</summary>
        public int IndexInChapter(int stage) => (stage - 1) % stagesPerChapter;

        /// <summary>이 스테이지의 챕터 설정. 챕터를 다 돌면 처음부터 반복. 챕터가 없으면 null.</summary>
        public StageChapter ChapterFor(int stage)
        {
            if (!HasChapters()) return null;
            return chapters[(ChapterNumber(stage) - 1) % chapters.Count];
        }

        /// <summary>개발자용 이름 (예: "해바라기 평원 · 첫걸음 들길"). 챕터가 없으면 빈 문자열.</summary>
        public string DevName(int stage)
        {
            var chapter = ChapterFor(stage);
            if (chapter == null) return "";
            var entry = chapter.Stage(IndexInChapter(stage));
            string name = chapter.devName;
            if (entry != null && !string.IsNullOrEmpty(entry.devName)) name += " · " + entry.devName;
            int loop = (ChapterNumber(stage) - 1) / chapters.Count;
            if (loop > 0) name += " (" + (loop + 1) + "회차)";
            return name;
        }

        /// <summary>화면 위쪽 '현재 필드' 칸에 보여 줄 스테이지 이름 (예: "첫걸음 들길"). 없으면 챕터 이름, 그것도 없으면 빈 문자열.</summary>
        public string StageName(int stage)
        {
            var chapter = ChapterFor(stage);
            if (chapter == null) return "";
            var entry = chapter.Stage(IndexInChapter(stage));
            return entry != null && !string.IsNullOrEmpty(entry.devName) ? entry.devName : chapter.devName;
        }

        /// <summary>이 스테이지 일반 웨이브에 나오는 몬스터들. 챕터가 없으면 null.</summary>
        public List<MonsterData> MonstersFor(int stage)
        {
            var chapter = ChapterFor(stage);
            if (chapter == null) return null;
            var list = new List<MonsterData>();
            var entry = chapter.Stage(IndexInChapter(stage));
            if (entry != null && entry.monsters != null)
            {
                foreach (int i in entry.monsters)
                    if (i >= 0 && i < chapter.monsters.Count) list.Add(chapter.monsters[i]);
            }
            if (list.Count == 0) list.AddRange(chapter.monsters);
            return list;
        }

        /// <summary>이 스테이지 보스. 챕터가 없으면 null.</summary>
        public MonsterData BossFor(int stage)
        {
            var chapter = ChapterFor(stage);
            if (chapter == null) return null;
            var entry = chapter.Stage(IndexInChapter(stage));
            int i = entry != null ? entry.boss : chapter.bosses.Count - 1;
            return chapter.bosses[Mathf.Clamp(i, 0, chapter.bosses.Count - 1)];
        }

        public double HpScale(int stage) => System.Math.Pow(hpGrowth, stage - 1);
        public double AttackScale(int stage) => System.Math.Pow(attackGrowth, stage - 1);
        public double GoldScale(int stage) => System.Math.Pow(goldGrowth, stage - 1);

        public string StageLabel(int stage)
        {
            int chapter = (stage - 1) / stagesPerChapter + 1;
            int index = (stage - 1) % stagesPerChapter + 1;
            return chapter + "-" + index;
        }
    }
}
