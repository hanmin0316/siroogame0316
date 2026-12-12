// 이 파일은 Art_Source/Stages/stage_chapters.py 로 만들었어요. 고칠 때는 그 파일을 고치고 다시 실행하세요.
using UnityEngine;

namespace IdleGacha.Data
{
    public static partial class DefaultData
    {
        /// <summary>기본 사냥 챕터 10개: 챕터마다 배경·일반 몬스터 4종·보스 4종, 스테이지마다 개발자용 이름.</summary>
        public static System.Collections.Generic.List<StageChapter> CreateStageChapters()
        {
            var list = new System.Collections.Generic.List<StageChapter>();
            StageChapter c;

            // 1챕터: 해바라기 평원
            c = Chapter("해바라기 평원", "field", "field", new Color(1.00f, 1.00f, 1.00f), new Color(0.36f, 0.70f, 0.35f));
            c.monsters.Add(StageMonster("slime", "슬라임", "", new Color(0.45f, 0.95f, 0.75f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("bat", "박쥐", "", new Color(0.85f, 0.30f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("goblin", "고블린", "", new Color(0.95f, 0.55f, 0.25f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("mushroom", "버섯돌이", "", new Color(0.85f, 0.55f, 0.35f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("king_slime", "왕슬라임", "slime", new Color(1.00f, 0.85f, 0.40f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("scarecrow_knight", "허수아비 기사", "goblin", new Color(0.95f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("goblin_chief", "고블린 대장", "goblin", new Color(0.70f, 0.85f, 0.45f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ogre", "오우거", "", new Color(0.90f, 0.20f, 0.20f), 0.9f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "첫걸음 들길", "토끼풀 둔덕", "빨래터 개울", "방앗간 언덕", "양떼 울타리", "볏짚 들녘", "천막 야영지", "알록 버섯밭", "해질녘 갈림길", "거인 바위터");
            list.Add(c);

            // 2챕터: 이끼 골짜기
            c = Chapter("이끼 골짜기", "ch02_moss_valley", "spirit_forest", new Color(0.90f, 1.00f, 0.90f), new Color(0.20f, 0.25f, 0.25f));
            c.monsters.Add(StageMonster("firefly_sprite", "반딧불 요정", "wisp", new Color(0.90f, 1.00f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("acorn_squirrel", "도토리 다람쥐", "mushroom", new Color(0.85f, 0.65f, 0.45f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("gray_wolf", "회색 늑대", "goblin", new Color(0.65f, 0.70f, 0.65f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("thorn_vine", "가시 덩굴", "treant", new Color(0.55f, 0.85f, 0.45f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("giant_spider", "거대 거미", "bat", new Color(0.55f, 0.45f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("alpha_wolf", "우두머리 늑대", "goblin", new Color(0.75f, 0.75f, 0.80f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("swamp_witch", "늪 마녀", "apprentice", new Color(0.60f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("elder_treant", "천년 고목", "forest_guardian", new Color(0.65f, 0.85f, 0.55f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "갈림길 표지목", "반짝 시냇가", "이끼 디딤돌", "덩굴 터널", "거미줄 협곡", "늑대 울음 바위", "거목 외나무다리", "요정 동그라미", "물안개 습지", "고목 뿌리방");
            list.Add(c);

            // 3챕터: 푸른 지하호수
            c = Chapter("푸른 지하호수", "ch03_underground_lake", "exp_cave", new Color(0.80f, 0.90f, 1.00f), new Color(0.18f, 0.20f, 0.29f));
            c.monsters.Add(StageMonster("glow_slime", "빛 슬라임", "cave_slime", new Color(0.70f, 0.95f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("echo_bat", "메아리 박쥐", "cave_bat", new Color(0.70f, 0.70f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("shell_crab", "조개 게", "iron_beetle", new Color(0.60f, 0.90f, 1.00f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("rock_mole", "바위 두더지", "mine_goblin", new Color(0.78f, 0.65f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.bosses.Add(StageMonster("lake_troll", "호수 트롤", "mine_troll", new Color(0.65f, 0.70f, 0.80f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("stone_golem", "바위 골렘", "cave_golem", new Color(0.78f, 0.78f, 0.85f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("droplet_queen", "물방울 여왕", "crystal_imp", new Color(0.70f, 0.85f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("lake_wyrm", "호수 용", "gold_dragon", new Color(0.55f, 0.85f, 1.00f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "젖은 돌계단", "뾰족돌 길", "메아리 홀", "거울 호수", "빛이끼 뜰", "날개 둥지", "무너진 돌다리", "물방울 제단", "깊은 낭떠러지", "호수 밑 왕좌");
            list.Add(c);

            // 4챕터: 증기 공장
            c = Chapter("증기 공장", "ch04_steam_factory", "steel_mine", new Color(1.00f, 1.00f, 1.00f), new Color(0.26f, 0.20f, 0.17f));
            c.monsters.Add(StageMonster("wrench_goblin", "렌치 고블린", "mine_goblin", new Color(0.90f, 0.78f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("rust_beetle", "녹슨 딱정벌레", "iron_beetle", new Color(0.90f, 0.65f, 0.45f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("crate_mimic", "상자 미믹", "coin_mimic", new Color(0.75f, 0.70f, 0.65f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("lantern_ghost", "랜턴 유령", "wisp", new Color(1.00f, 0.90f, 0.55f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("bomb_goblin", "폭탄 고블린", "gold_goblin", new Color(1.00f, 0.60f, 0.50f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("steam_troll", "증기 트롤", "mine_troll", new Color(0.70f, 0.65f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("drill_mole", "드릴 두더지왕", "mine_goblin", new Color(0.85f, 0.70f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("clockwork_giant", "태엽 거인", "living_anvil", new Color(0.70f, 0.75f, 0.80f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "녹슨 정문", "컨베이어 통로", "톱니바퀴 창고", "보일러실", "흔들리는 철교", "기름 웅덩이", "폭죽 창고", "고장 난 승강기", "굴뚝 꼭대기", "거대 엔진실");
            list.Add(c);

            // 5챕터: 모래바람 사막
            c = Chapter("모래바람 사막", "ch05_desert", "gold_vault", new Color(1.00f, 0.90f, 0.70f), new Color(0.78f, 0.60f, 0.36f));
            c.monsters.Add(StageMonster("sand_scorpion", "모래 전갈", "iron_beetle", new Color(0.95f, 0.82f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("cactus_man", "선인장맨", "treant", new Color(0.60f, 0.85f, 0.45f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("dust_devil", "먼지 회오리", "crystal_imp", new Color(0.95f, 0.78f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("mummy", "미라", "apprentice", new Color(0.90f, 0.86f, 0.78f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.bosses.Add(StageMonster("sand_worm", "모래 지렁이", "mine_troll", new Color(0.90f, 0.70f, 0.50f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("desert_bandit", "사막 도적 두목", "goblin", new Color(0.85f, 0.60f, 0.50f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("sphinx", "스핑크스", "gold_goblin", new Color(1.00f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("pharaoh", "파라오", "archmage", new Color(1.00f, 0.82f, 0.30f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "뜨거운 모래언덕", "야자수 샘터", "선인장 미로", "낙타 장터", "바람 협곡", "묻힌 석상 광장", "전갈 둥지", "계단 피라미드", "붕대 회랑", "왕의 무덤");
            list.Add(c);

            // 6챕터: 눈꽃 설원
            c = Chapter("눈꽃 설원", "ch06_snowfield", "exp_cave", new Color(0.80f, 0.90f, 1.00f), new Color(0.62f, 0.72f, 0.80f));
            c.monsters.Add(StageMonster("snow_slime", "눈 슬라임", "slime", new Color(0.90f, 0.95f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("ice_bat", "얼음 박쥐", "bat", new Color(0.60f, 0.80f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("frost_wolf", "서리 늑대", "goblin", new Color(0.70f, 0.85f, 1.00f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("penguin_soldier", "펭귄 병사", "mushroom", new Color(0.55f, 0.65f, 0.80f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("yeti", "설인", "ogre", new Color(0.90f, 0.95f, 1.00f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ice_golem", "얼음 골렘", "cave_golem", new Color(0.70f, 0.90f, 1.00f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("frost_knight", "서리 기사", "forge_master", new Color(0.65f, 0.78f, 0.95f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ice_queen", "겨울 여왕", "archmage", new Color(0.75f, 0.90f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "눈사람 마을", "얼음 낚시터", "고드름 가로수길", "휘몰이 고개", "펭귄 미끄럼판", "큰 발자국길", "얼음 미로", "오로라 언덕", "서리 성문", "겨울 여왕 궁전");
            list.Add(c);

            // 7챕터: 붉은 화산섬
            c = Chapter("붉은 화산섬", "ch07_volcano", "forge_ruins", new Color(1.00f, 1.00f, 1.00f), new Color(0.36f, 0.18f, 0.13f));
            c.monsters.Add(StageMonster("magma_slime", "마그마 슬라임", "slime", new Color(1.00f, 0.55f, 0.35f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("fire_lizard", "불도마뱀", "goblin", new Color(1.00f, 0.45f, 0.35f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("spark_sprite", "불티 요정", "ember", new Color(1.00f, 0.70f, 0.40f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.monsters.Add(StageMonster("obsidian_beetle", "흑요석 딱정벌레", "iron_beetle", new Color(0.55f, 0.45f, 0.50f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("lava_golem", "용암 골렘", "living_anvil", new Color(1.00f, 0.50f, 0.35f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("flame_imp", "불꽃 마귀", "crystal_imp", new Color(1.00f, 0.40f, 0.35f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("fire_giant", "불의 거인", "forge_master", new Color(1.00f, 0.60f, 0.35f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("fire_dragon", "화염 드래곤", "gold_dragon", new Color(1.00f, 0.40f, 0.25f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "검은 모래 해변", "김 나는 온천", "잿빛 들판", "용암 징검돌", "흑요석 절벽", "도마뱀 둥지", "분화구 가장자리", "불꽃 제단", "마그마 터널", "화산 꼭대기");
            list.Add(c);

            // 8챕터: 보랏빛 묘지
            c = Chapter("보랏빛 묘지", "ch08_graveyard", "wisdom_tower", new Color(0.70f, 0.70f, 0.80f), new Color(0.17f, 0.17f, 0.23f));
            c.monsters.Add(StageMonster("little_ghost", "꼬마 유령", "wisp", new Color(0.90f, 0.90f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("skeleton", "해골 병사", "goblin", new Color(0.95f, 0.95f, 0.90f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("zombie", "좀비", "mine_goblin", new Color(0.65f, 0.80f, 0.60f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("curse_crow", "저주 까마귀", "bat", new Color(0.55f, 0.50f, 0.65f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("grave_keeper", "무덤지기", "mine_troll", new Color(0.70f, 0.65f, 0.75f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("banshee", "밴시", "wisp", new Color(0.80f, 0.70f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("death_knight", "죽음의 기사", "forge_master", new Color(0.60f, 0.50f, 0.70f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("lich", "리치", "archmage", new Color(0.70f, 0.60f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "녹슨 묘지 정문", "기울어진 비석길", "까마귀 나무", "촛불 납골당", "무덤지기 집", "뼈다귀 계단", "금 간 예배당", "유령 무도장", "지하 관 방", "리치의 침실");
            list.Add(c);

            // 9챕터: 구름 왕국
            c = Chapter("구름 왕국", "ch09_cloud_kingdom", "diamond_vault", new Color(0.85f, 0.95f, 1.00f), new Color(0.55f, 0.78f, 0.90f));
            c.monsters.Add(StageMonster("cloud_puff", "구름 뭉치", "slime", new Color(0.95f, 0.97f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("harpy", "하피", "bat", new Color(0.90f, 0.80f, 0.70f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("wind_fairy", "바람 요정", "wisp", new Color(0.80f, 1.00f, 0.95f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.monsters.Add(StageMonster("sky_turtle", "하늘 거북", "iron_beetle", new Color(0.70f, 0.90f, 0.80f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("griffin", "그리핀", "gold_goblin", new Color(0.95f, 0.85f, 0.65f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("thunder_golem", "천둥 골렘", "cave_golem", new Color(1.00f, 0.95f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("storm_spirit", "폭풍 정령", "wisp", new Color(0.70f, 0.80f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("sky_dragon", "하늘 용", "gold_dragon", new Color(0.95f, 0.98f, 1.00f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "구름 나루터", "일곱빛 다리", "바람개비 동산", "공중 정원", "번개 구름길", "그리핀 절벽", "하늘 등불대", "회오리 한가운데", "구름 신전 계단", "구름 왕좌");
            list.Add(c);

            // 10챕터: 그림자 마왕성
            c = Chapter("그림자 마왕성", "ch10_demon_castle", "abyss_lord", new Color(1.00f, 1.00f, 1.00f), new Color(0.12f, 0.12f, 0.18f));
            c.monsters.Add(StageMonster("imp", "꼬마 악마", "crystal_imp", new Color(0.85f, 0.55f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("hell_hound", "지옥견", "goblin", new Color(0.90f, 0.40f, 0.35f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("gargoyle", "가고일", "cave_golem", new Color(0.60f, 0.60f, 0.65f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("dark_mage", "흑마법사", "apprentice", new Color(0.65f, 0.50f, 0.85f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("jailer", "감옥 간수", "mine_troll", new Color(0.65f, 0.60f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("vampire_count", "흡혈귀 백작", "archmage", new Color(0.90f, 0.40f, 0.50f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("shadow_knight", "그림자 기사", "forge_master", new Color(0.50f, 0.45f, 0.65f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("demon_king", "마왕", "abyss_lord", new Color(0.80f, 0.40f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "검은 철문", "해자 도개교", "가고일 복도", "쇠창살 감옥", "금지된 실험실", "붉은 연회장", "그림자 서고", "거울 미로", "옥좌 앞 계단", "마왕의 붉은 옥좌");
            list.Add(c);

            return list;
        }

        /// <summary>스테이지 1~10 에 나오는 몬스터(챕터 몬스터 번호)와 보스(챕터 보스 번호). 1~3: 보스 A, 4~6: B, 7~9: C, 10: 챕터 대장.</summary>
        static readonly int[][] StageMonsterPattern =
        {
            new[] { 0, 1 },
            new[] { 0, 2 },
            new[] { 1, 2 },
            new[] { 1, 3 },
            new[] { 2, 3 },
            new[] { 0, 3 },
            new[] { 0, 1, 2 },
            new[] { 1, 2, 3 },
            new[] { 0, 2, 3 },
            new[] { 0, 1, 2, 3 },
        };
        static readonly int[] StageBossPattern = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3 };

        static void AddStages(StageChapter c, params string[] devNames)
        {
            for (int i = 0; i < devNames.Length; i++)
            {
                int p = Mathf.Min(i, StageBossPattern.Length - 1);
                c.stages.Add(new StageEntry(devNames[i], StageBossPattern[p], StageMonsterPattern[p]));
            }
        }

        static StageChapter Chapter(string devName, string backgroundId, string placeholderBackgroundId, Color placeholderTint, Color floorColor)
        {
            return new StageChapter
            {
                devName = devName, backgroundId = backgroundId, placeholderBackgroundId = placeholderBackgroundId,
                placeholderTint = placeholderTint, floorColor = floorColor
            };
        }

        static MonsterData StageMonster(string id, string name, string placeholderArtId, Color color, float size,
            double hp, double atk, float interval, float range, float speed, double gold)
        {
            var m = Monster(id, name, color, size, hp, atk, interval, range, speed, gold);
            m.placeholderArtId = placeholderArtId;
            return m;
        }
    }
}
