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

            // 1챕터: 초록 들판
            c = Chapter("초록 들판", "field", "field", new Color(1.00f, 1.00f, 1.00f), new Color(0.36f, 0.70f, 0.35f));
            c.monsters.Add(StageMonster("slime", "슬라임", "", new Color(0.45f, 0.95f, 0.75f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("bat", "박쥐", "", new Color(0.85f, 0.30f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("goblin", "고블린", "", new Color(0.95f, 0.55f, 0.25f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("mushroom", "버섯돌이", "", new Color(0.85f, 0.55f, 0.35f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("king_slime", "왕슬라임", "slime", new Color(1.00f, 0.85f, 0.40f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("scarecrow_knight", "허수아비 기사", "goblin", new Color(0.95f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("goblin_chief", "고블린 대장", "goblin", new Color(0.70f, 0.85f, 0.45f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ogre", "오우거", "", new Color(0.90f, 0.20f, 0.20f), 0.9f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "이슬 언덕", "민들레 오솔길", "개울 징검다리", "풍차 마을 어귀", "양치기 목장", "허수아비 밭", "고블린 천막촌", "버섯 둔덕", "노을 고개", "오우거 바위굴");
            list.Add(c);

            // 2챕터: 반딧불 숲
            c = Chapter("반딧불 숲", "ch02_forest", "spirit_forest", new Color(0.90f, 1.00f, 0.90f), new Color(0.20f, 0.25f, 0.25f));
            c.monsters.Add(StageMonster("firefly_sprite", "반딧불 요정", "wisp", new Color(0.90f, 1.00f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("acorn_squirrel", "도토리 다람쥐", "mushroom", new Color(0.85f, 0.65f, 0.45f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("forest_wolf", "숲 늑대", "goblin", new Color(0.65f, 0.70f, 0.65f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("thorn_vine", "가시 덩굴", "treant", new Color(0.55f, 0.85f, 0.45f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("giant_spider", "거대 거미", "bat", new Color(0.55f, 0.45f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("alpha_wolf", "우두머리 늑대", "goblin", new Color(0.75f, 0.75f, 0.80f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("swamp_witch", "늪 마녀", "apprentice", new Color(0.60f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("elder_treant", "천년 고목", "forest_guardian", new Color(0.65f, 0.85f, 0.55f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "숲 입구 이정표", "반딧불 개울", "이끼 바위길", "뒤엉킨 덩굴숲", "거미줄 골짜기", "늑대 울음 언덕", "쓰러진 고목 다리", "요정 버섯고리", "안개 낀 늪", "천년 고목 심장");
            list.Add(c);

            // 3챕터: 수정 동굴
            c = Chapter("수정 동굴", "ch03_crystal_cave", "exp_cave", new Color(1.00f, 1.00f, 1.00f), new Color(0.18f, 0.20f, 0.29f));
            c.monsters.Add(StageMonster("glow_slime", "빛 슬라임", "cave_slime", new Color(0.70f, 0.95f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("echo_bat", "메아리 박쥐", "cave_bat", new Color(0.70f, 0.70f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("crystal_crab", "수정 게", "iron_beetle", new Color(0.60f, 0.90f, 1.00f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("rock_mole", "바위 두더지", "mine_goblin", new Color(0.78f, 0.65f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.bosses.Add(StageMonster("cave_troll", "동굴 트롤", "mine_troll", new Color(0.65f, 0.70f, 0.80f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("stone_golem", "바위 골렘", "cave_golem", new Color(0.78f, 0.78f, 0.85f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("crystal_queen", "수정 여왕", "crystal_imp", new Color(0.85f, 0.70f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("crystal_wyrm", "수정 용", "gold_dragon", new Color(0.55f, 0.85f, 1.00f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "동굴 입구", "종유석 통로", "메아리 광장", "지하 호수", "반짝이 수정밭", "박쥐 둥지", "무너진 갱도", "수정 거울방", "깊은 틈새", "수정 왕좌");
            list.Add(c);

            // 4챕터: 버려진 광산
            c = Chapter("버려진 광산", "ch04_mine", "steel_mine", new Color(1.00f, 1.00f, 1.00f), new Color(0.26f, 0.20f, 0.17f));
            c.monsters.Add(StageMonster("pick_goblin", "곡괭이 고블린", "mine_goblin", new Color(0.90f, 0.78f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("rust_beetle", "녹슨 딱정벌레", "iron_beetle", new Color(0.90f, 0.65f, 0.45f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("cart_mimic", "광차 미믹", "coin_mimic", new Color(0.75f, 0.70f, 0.65f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("lantern_ghost", "랜턴 유령", "wisp", new Color(1.00f, 0.90f, 0.55f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("bomb_goblin", "폭탄 고블린", "gold_goblin", new Color(1.00f, 0.60f, 0.50f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("rail_troll", "레일 트롤", "mine_troll", new Color(0.70f, 0.65f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("drill_mole", "드릴 두더지왕", "mine_goblin", new Color(0.85f, 0.70f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("iron_giant", "강철 거인", "living_anvil", new Color(0.70f, 0.75f, 0.80f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "광산 입구", "낡은 레일길", "곡괭이 창고", "석탄 더미", "흔들다리 수직갱", "광부 숙소 폐허", "화약 창고", "녹슨 승강기", "깊은 광맥", "강철 심장 갱도");
            list.Add(c);

            // 5챕터: 황금 사막
            c = Chapter("황금 사막", "ch05_desert", "gold_vault", new Color(1.00f, 0.90f, 0.70f), new Color(0.78f, 0.60f, 0.36f));
            c.monsters.Add(StageMonster("sand_scorpion", "모래 전갈", "iron_beetle", new Color(0.95f, 0.82f, 0.55f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("cactus_man", "선인장맨", "treant", new Color(0.60f, 0.85f, 0.45f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("dust_imp", "모래 도깨비", "crystal_imp", new Color(0.95f, 0.78f, 0.55f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("mummy", "미라", "apprentice", new Color(0.90f, 0.86f, 0.78f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.bosses.Add(StageMonster("sand_worm", "모래 지렁이", "mine_troll", new Color(0.90f, 0.70f, 0.50f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("desert_bandit", "사막 도적 두목", "goblin", new Color(0.85f, 0.60f, 0.50f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("sphinx", "스핑크스", "gold_goblin", new Color(1.00f, 0.85f, 0.55f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("pharaoh", "파라오", "archmage", new Color(1.00f, 0.82f, 0.30f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "모래 언덕", "오아시스", "선인장 숲", "낙타 상인 쉼터", "모래폭풍 협곡", "반쯤 묻힌 신전", "전갈 굴", "피라미드 계단", "미라 회랑", "파라오 무덤");
            list.Add(c);

            // 6챕터: 얼음 설원
            c = Chapter("얼음 설원", "ch06_snowfield", "exp_cave", new Color(0.80f, 0.90f, 1.00f), new Color(0.62f, 0.72f, 0.80f));
            c.monsters.Add(StageMonster("snow_slime", "눈 슬라임", "slime", new Color(0.90f, 0.95f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("ice_bat", "얼음 박쥐", "bat", new Color(0.60f, 0.80f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("frost_wolf", "서리 늑대", "goblin", new Color(0.70f, 0.85f, 1.00f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("penguin_soldier", "펭귄 병사", "mushroom", new Color(0.55f, 0.65f, 0.80f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("yeti", "설인", "ogre", new Color(0.90f, 0.95f, 1.00f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ice_golem", "얼음 골렘", "cave_golem", new Color(0.70f, 0.90f, 1.00f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("frost_knight", "서리 기사", "forge_master", new Color(0.65f, 0.78f, 0.95f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("ice_queen", "겨울 여왕", "archmage", new Color(0.75f, 0.90f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "눈 덮인 마을", "얼어붙은 호수", "고드름 숲", "눈보라 고개", "펭귄 빙판", "설인 발자국", "얼음 동굴", "오로라 언덕", "얼음 성벽", "겨울 여왕의 성");
            list.Add(c);

            // 7챕터: 불꽃 화산
            c = Chapter("불꽃 화산", "ch07_volcano", "forge_ruins", new Color(1.00f, 1.00f, 1.00f), new Color(0.36f, 0.18f, 0.13f));
            c.monsters.Add(StageMonster("magma_slime", "마그마 슬라임", "slime", new Color(1.00f, 0.55f, 0.35f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("fire_lizard", "불도마뱀", "goblin", new Color(1.00f, 0.45f, 0.35f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("ember_sprite", "불씨 요정", "ember", new Color(1.00f, 0.70f, 0.40f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.monsters.Add(StageMonster("obsidian_beetle", "흑요석 딱정벌레", "iron_beetle", new Color(0.55f, 0.45f, 0.50f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("lava_golem", "용암 골렘", "living_anvil", new Color(1.00f, 0.50f, 0.35f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("flame_imp", "불꽃 마귀", "crystal_imp", new Color(1.00f, 0.40f, 0.35f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("fire_giant", "불의 거인", "forge_master", new Color(1.00f, 0.60f, 0.35f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("fire_dragon", "화염 드래곤", "gold_dragon", new Color(1.00f, 0.40f, 0.25f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "화산 기슭", "뜨거운 온천", "화산재 평원", "용암 강 다리", "흑요석 절벽", "불도마뱀 둥지", "분화구 가장자리", "불의 제단", "마그마 동굴", "화산 심장부");
            list.Add(c);

            // 8챕터: 유령 묘지
            c = Chapter("유령 묘지", "ch08_graveyard", "wisdom_tower", new Color(0.70f, 0.70f, 0.80f), new Color(0.17f, 0.17f, 0.23f));
            c.monsters.Add(StageMonster("little_ghost", "꼬마 유령", "wisp", new Color(0.90f, 0.90f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("skeleton", "해골 병사", "goblin", new Color(0.95f, 0.95f, 0.90f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("zombie", "좀비", "mine_goblin", new Color(0.65f, 0.80f, 0.60f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("curse_crow", "저주 까마귀", "bat", new Color(0.55f, 0.50f, 0.65f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("grave_keeper", "무덤지기", "mine_troll", new Color(0.70f, 0.65f, 0.75f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("banshee", "밴시", "wisp", new Color(0.80f, 0.70f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("death_knight", "죽음의 기사", "forge_master", new Color(0.60f, 0.50f, 0.70f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("lich", "리치", "archmage", new Color(0.70f, 0.60f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "녹슨 철문", "비석 언덕", "까마귀 고목", "안개 납골당", "무덤지기 오두막", "해골 계단", "저주받은 예배당", "유령 무도회장", "지하 묘실", "리치의 서재");
            list.Add(c);

            // 9챕터: 하늘 섬
            c = Chapter("하늘 섬", "ch09_sky_island", "diamond_vault", new Color(0.85f, 0.95f, 1.00f), new Color(0.55f, 0.78f, 0.90f));
            c.monsters.Add(StageMonster("cloud_puff", "구름 뭉치", "slime", new Color(0.95f, 0.97f, 1.00f), 0.7f, 40, 4, 1.2f, 1f, 1.4f, 5));
            c.monsters.Add(StageMonster("harpy", "하피", "bat", new Color(0.90f, 0.80f, 0.70f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("wind_fairy", "바람 요정", "wisp", new Color(0.80f, 1.00f, 0.95f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.monsters.Add(StageMonster("sky_turtle", "하늘 거북", "iron_beetle", new Color(0.70f, 0.90f, 0.80f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.bosses.Add(StageMonster("griffin", "그리핀", "gold_goblin", new Color(0.95f, 0.85f, 0.65f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("thunder_golem", "천둥 골렘", "cave_golem", new Color(1.00f, 0.95f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("storm_spirit", "폭풍 정령", "wisp", new Color(0.70f, 0.80f, 1.00f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("sky_dragon", "하늘 용", "gold_dragon", new Color(0.95f, 0.98f, 1.00f), 0.95f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            AddStages(c, "구름 선착장", "무지개 다리", "바람개비 언덕", "떠다니는 정원", "천둥 구름길", "그리핀 둥지", "하늘 등대", "폭풍의 눈", "천공 신전 계단", "하늘 왕좌");
            list.Add(c);

            // 10챕터: 마왕성
            c = Chapter("마왕성", "ch10_demon_castle", "abyss_lord", new Color(1.00f, 1.00f, 1.00f), new Color(0.12f, 0.12f, 0.18f));
            c.monsters.Add(StageMonster("imp", "꼬마 악마", "crystal_imp", new Color(0.85f, 0.55f, 1.00f), 0.6f, 30, 5, 0.9f, 1f, 2.4f, 6));
            c.monsters.Add(StageMonster("hell_hound", "지옥견", "goblin", new Color(0.90f, 0.40f, 0.35f), 0.8f, 60, 6, 1.1f, 1f, 1.8f, 7));
            c.monsters.Add(StageMonster("gargoyle", "가고일", "cave_golem", new Color(0.60f, 0.60f, 0.65f), 0.8f, 75, 5, 1.4f, 1f, 1.1f, 7));
            c.monsters.Add(StageMonster("dark_mage", "흑마법사", "apprentice", new Color(0.65f, 0.50f, 0.85f), 0.7f, 35, 6, 1.3f, 3f, 1.3f, 6));
            c.bosses.Add(StageMonster("jailer", "감옥 간수", "mine_troll", new Color(0.65f, 0.60f, 0.60f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("vampire_count", "흡혈귀 백작", "archmage", new Color(0.90f, 0.40f, 0.50f), 0.8f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            c.bosses.Add(StageMonster("shadow_knight", "그림자 기사", "forge_master", new Color(0.50f, 0.45f, 0.65f), 0.8f, 60, 7, 1.5f, 1.2f, 1.2f, 6));
            c.bosses.Add(StageMonster("demon_king", "마왕", "abyss_lord", new Color(0.80f, 0.40f, 1.00f), 0.95f, 60, 7, 1.5f, 2.6f, 1.2f, 6));
            AddStages(c, "검은 성문", "해자 다리", "가고일 회랑", "지하 감옥", "마법 실험실", "피의 연회장", "그림자 도서관", "거울의 방", "마왕의 계단", "마왕의 옥좌");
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
