using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 기본 사냥 챕터 하나 (스테이지 10개 묶음). 챕터마다 배경·일반 몬스터·보스가 달라요.
    /// devName·stages[].devName 은 개발자만 보는 이름이에요 (게임 화면에는 개발용 빌드에서만 작게 보여요).
    /// 그림 파일 이름:
    ///   배경:   Resources/Art/Background/{backgroundId}.png
    ///   몬스터: Resources/Art/Monsters/{몬스터 id}.png
    /// 그림이 아직 없으면 placeholderBackgroundId 배경을 placeholderTint 로 물들여 쓰고,
    /// 몬스터는 MonsterData.placeholderArtId 그림을 몬스터 색으로 물들여 써요.
    /// </summary>
    [Serializable]
    public class StageChapter
    {
        [Tooltip("개발자용 챕터 이름 (예: 해바라기 평원)")]
        public string devName = "챕터";
        [Tooltip("배경 그림 이름: Resources/Art/Background/{이 이름}.png")]
        public string backgroundId = "field";
        [Tooltip("배경 그림이 아직 없을 때 대신 쓸 배경")]
        public string placeholderBackgroundId = "field";
        [Tooltip("대신 쓰는 배경을 물들일 색 (흰색 = 그대로)")]
        public Color placeholderTint = Color.white;
        [Tooltip("배경 아래(무기 강화 영역을 닫으면 보이는 곳) 바닥 색")]
        public Color floorColor = new Color(0.36f, 0.70f, 0.35f);

        [Tooltip("이 챕터에 나오는 일반 몬스터")]
        public List<MonsterData> monsters = new List<MonsterData>();
        [Tooltip("이 챕터의 보스들 (보통 마지막이 챕터 대장)")]
        public List<MonsterData> bosses = new List<MonsterData>();
        [Tooltip("스테이지 1~10 (모자라면 마지막 스테이지 설정을 반복)")]
        public List<StageEntry> stages = new List<StageEntry>();

        public StageEntry Stage(int indexInChapter)
        {
            if (stages == null || stages.Count == 0) return null;
            return stages[Mathf.Clamp(indexInChapter, 0, stages.Count - 1)];
        }

        public bool IsValid()
        {
            if (monsters == null || monsters.Count == 0 || bosses == null || bosses.Count == 0) return false;
            foreach (var m in monsters) if (m == null) return false;
            foreach (var b in bosses) if (b == null) return false;
            return true;
        }
    }

    /// <summary>스테이지 하나: 개발자용 이름 + 나오는 몬스터(챕터 몬스터 번호) + 보스(챕터 보스 번호).</summary>
    [Serializable]
    public class StageEntry
    {
        [Tooltip("개발자용 스테이지 이름 (예: 첫걸음 들길)")]
        public string devName = "";
        [Tooltip("일반 웨이브에 나오는 몬스터: 챕터 monsters 목록의 번호 (0부터)")]
        public List<int> monsters = new List<int>();
        [Tooltip("보스 웨이브 보스: 챕터 bosses 목록의 번호 (0부터)")]
        public int boss;

        public StageEntry() { }

        public StageEntry(string devName, int boss, params int[] monsters)
        {
            this.devName = devName;
            this.boss = boss;
            this.monsters = new List<int>(monsters);
        }
    }
}
