using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>
    /// 게임 전체 데이터를 묶는 루트 에셋.
    /// Assets/Resources/GameConfig.asset 이 있으면 그걸 쓰고, 없으면 코드 기본값(DefaultData)을 씁니다.
    /// 메뉴 IdleGacha > 기본 데이터 에셋 만들기 로 에셋을 만들어 인스펙터에서 숫자를 조절하세요.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "IdleGacha/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("첫 번째가 주인공, 나머지는 동료 영웅")]
        public List<HeroData> party = new List<HeroData>();
        public List<MonsterData> monsters = new List<MonsterData>();
        public MonsterData boss;
        public StageTable stageTable;
        public WeaponData weapon;

        [Header("방치(오프라인) 보상")]
        [Min(0f)] public float offlineMaxHours = 8f;
        [Tooltip("오프라인일 때 분당 처치한 것으로 치는 몬스터 수")]
        [Min(0f)] public float offlineKillsPerMinute = 10f;
        [Tooltip("이보다 짧게 나갔다 오면 보상 없음 (초)")]
        [Min(0f)] public float offlineMinSeconds = 60f;

        public const string ResourcePath = "GameConfig";

        public bool IsValid()
        {
            return party != null && party.Count > 0 && monsters != null && monsters.Count > 0
                   && boss != null && stageTable != null && weapon != null;
        }

        public static GameConfig LoadOrDefault()
        {
            var config = Resources.Load<GameConfig>(ResourcePath);
            if (config != null && config.IsValid()) return config;
            return DefaultData.Create();
        }
    }
}
