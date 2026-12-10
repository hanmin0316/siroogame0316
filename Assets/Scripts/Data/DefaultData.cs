using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>에셋이 없을 때 쓰는 기본 데이터. 에디터 메뉴로 이 값을 그대로 에셋으로 뽑을 수 있습니다.</summary>
    public static class DefaultData
    {
        public static GameConfig Create()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.name = "GameConfig";

            config.party.Add(Hero("knight", "기사", HeroRole.Attacker, new Color(0.30f, 0.55f, 1f), 1.0f, 160, 12, 1.0f, 1.2f, 2.6f));
            config.party.Add(Hero("archer", "궁수", HeroRole.Attacker, new Color(0.35f, 0.85f, 0.40f), 0.85f, 90, 10, 0.8f, 4.5f, 2.4f));
            config.party.Add(Hero("mage", "마법사", HeroRole.Attacker, new Color(0.70f, 0.40f, 1f), 0.85f, 80, 20, 1.6f, 3.8f, 2.2f));
            config.party.Add(Hero("priest", "성직자", HeroRole.Healer, new Color(1f, 0.90f, 0.45f), 0.85f, 100, 9, 1.3f, 4.0f, 2.2f));

            config.monsters.Add(Monster("slime", "슬라임", new Color(0.45f, 0.95f, 0.75f), 0.7f, 40, 4, 1.2f, 1.0f, 1.4f, 5));
            config.monsters.Add(Monster("goblin", "고블린", new Color(0.95f, 0.55f, 0.25f), 0.8f, 60, 6, 1.1f, 1.0f, 1.8f, 7));
            config.monsters.Add(Monster("bat", "박쥐", new Color(0.85f, 0.30f, 0.55f), 0.6f, 30, 5, 0.9f, 1.0f, 2.4f, 6));
            config.boss = Monster("ogre", "오우거", new Color(0.90f, 0.20f, 0.20f), 0.9f, 60, 7, 1.5f, 1.2f, 1.2f, 6);

            var table = ScriptableObject.CreateInstance<StageTable>();
            table.name = "StageTable";
            config.stageTable = table;

            var weapon = ScriptableObject.CreateInstance<WeaponData>();
            weapon.name = "Weapon_Sword";
            config.weapon = weapon;

            return config;
        }

        static HeroData Hero(string id, string name, HeroRole role, Color color, float size,
            double hp, double atk, float interval, float range, float speed)
        {
            var h = ScriptableObject.CreateInstance<HeroData>();
            h.name = "Hero_" + id;
            h.id = id; h.displayName = name; h.role = role; h.color = color; h.size = size;
            h.maxHp = hp; h.attack = atk; h.attackInterval = interval; h.attackRange = range; h.moveSpeed = speed;
            return h;
        }

        static MonsterData Monster(string id, string name, Color color, float size,
            double hp, double atk, float interval, float range, float speed, double gold)
        {
            var m = ScriptableObject.CreateInstance<MonsterData>();
            m.name = "Monster_" + id;
            m.id = id; m.displayName = name; m.color = color; m.size = size;
            m.maxHp = hp; m.attack = atk; m.attackInterval = interval; m.attackRange = range; m.moveSpeed = speed;
            m.goldReward = gold;
            return m;
        }
    }
}
