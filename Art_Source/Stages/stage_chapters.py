# -*- coding: utf-8 -*-
"""
기본 사냥 챕터 10개 (배경·몬스터·보스·개발자용 이름) 의 원본 표.

이 파일 하나에서 세 가지를 만들어요:
  1) Assets/Scripts/Data/DefaultStageChapters.cs   (게임 기본 데이터)
  2) docs/STAGE_CHAPTERS.md                          (그림 그릴 목록)
  3) Art_Source/Stages/placeholder_preview.png       (지금 임시 그림 미리보기)

실행:  python3 Art_Source/Stages/stage_chapters.py
(Unity 인스펙터에서 StageTable 의 chapters 를 직접 고쳐도 돼요. 이 파일은 처음 기본값용이에요.)
"""
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

# 일반 몬스터 능력치 틀 (1스테이지 기준): 크기, 체력, 공격, 공격 간격, 사거리, 이동 속도, 골드
ARCHETYPES = {
    "soft":   (0.70, 40, 4, 1.2, 1.0, 1.4, 5),   # 무난 (슬라임형)
    "fast":   (0.60, 30, 5, 0.9, 1.0, 2.4, 6),   # 빠르고 약함 (박쥐형)
    "brute":  (0.80, 60, 6, 1.1, 1.0, 1.8, 7),   # 힘셈 (고블린형)
    "tank":   (0.80, 75, 5, 1.4, 1.0, 1.1, 7),   # 단단함, 느림
    "caster": (0.70, 35, 6, 1.3, 3.0, 1.3, 6),   # 멀리서 마법 공격
}
ARCHETYPE_KO = {"soft": "무난", "fast": "빠름", "brute": "힘셈", "tank": "단단함", "caster": "원거리"}

# 보스 능력치 (StageTable 보스 배율이 곱해져요): 체력, 공격, 공격 간격, 사거리, 이동 속도, 골드
BOSS_STATS = (60, 7, 1.5, 1.2, 1.2, 6)
BOSS_CASTER_RANGE = 2.6
MID_BOSS_SIZE = 0.8
CHAPTER_BOSS_SIZE = 0.95

# 스테이지 1~10 에 나오는 몬스터(챕터 몬스터 번호)와 보스(챕터 보스 번호). 모든 챕터가 같은 틀을 써요.
#   1~3: 보스 A, 4~6: 보스 B, 7~9: 보스 C, 10: 챕터 대장 보스 D
STAGE_PATTERN = [
    (0, [0, 1]), (0, [0, 2]), (0, [1, 2]),
    (1, [1, 3]), (1, [2, 3]), (1, [0, 3]),
    (2, [0, 1, 2]), (2, [1, 2, 3]), (2, [0, 2, 3]),
    (3, [0, 1, 2, 3]),
]
BOSS_SLOT_KO = ["중간 보스 A (스테이지 1~3)", "중간 보스 B (스테이지 4~6)", "중간 보스 C (스테이지 7~9)", "챕터 대장 (스테이지 10)"]

# (id, 이름, 능력치 틀, 임시 그림 id, 색, 그림 설명)
# 보스: (id, 이름, 원거리?, 임시 그림 id, 색, 그림 설명)
CHAPTERS = [
    dict(bg="field", name="초록 들판", ph_bg="field", tint="FFFFFF", floor="5DB35A",
         theme="햇살 좋은 풀밭과 언덕, 풍차 마을 근처. 게임의 첫 사냥터.",
         stages=["이슬 언덕", "민들레 오솔길", "개울 징검다리", "풍차 마을 어귀", "양치기 목장",
                 "허수아비 밭", "고블린 천막촌", "버섯 둔덕", "노을 고개", "오우거 바위굴"],
         monsters=[("slime", "슬라임", "soft", "", "73F2BF", "말랑한 초록 슬라임 (그림 있음)"),
                   ("bat", "박쥐", "fast", "", "D94D8C", "작은 박쥐 (그림 있음)"),
                   ("goblin", "고블린", "brute", "", "F28C40", "몽둥이 든 고블린 (그림 있음)"),
                   ("mushroom", "버섯돌이", "tank", "", "D98C59", "걸어 다니는 버섯 (그림 있음)")],
         bosses=[("king_slime", "왕슬라임", False, "slime", "FFD966", "왕관 쓴 커다란 슬라임"),
                 ("scarecrow_knight", "허수아비 기사", False, "goblin", "F2D98C", "밀짚 몸에 냄비 투구, 쇠스랑 든 허수아비"),
                 ("goblin_chief", "고블린 대장", False, "goblin", "B3D973", "깃털 장식에 큰 도끼를 든 고블린 두목"),
                 ("ogre", "오우거", False, "", "E63333", "바위굴의 주인 오우거 (그림 있음)")]),

    dict(bg="ch02_forest", name="반딧불 숲", ph_bg="spirit_forest", tint="E6FFE6", floor="34413F",
         theme="키 큰 나무와 덩굴, 반딧불이가 떠다니는 어둑한 숲. 안쪽엔 천년 고목.",
         stages=["숲 입구 이정표", "반딧불 개울", "이끼 바위길", "뒤엉킨 덩굴숲", "거미줄 골짜기",
                 "늑대 울음 언덕", "쓰러진 고목 다리", "요정 버섯고리", "안개 낀 늪", "천년 고목 심장"],
         monsters=[("firefly_sprite", "반딧불 요정", "fast", "wisp", "E6FF8C", "엉덩이가 빛나는 작은 요정"),
                   ("acorn_squirrel", "도토리 다람쥐", "soft", "mushroom", "D9A673", "도토리 투구를 쓴 다람쥐"),
                   ("forest_wolf", "숲 늑대", "brute", "goblin", "A6B3A6", "이끼 낀 회색 늑대"),
                   ("thorn_vine", "가시 덩굴", "caster", "treant", "8CD973", "가시를 쏘는 덩굴 식물")],
         bosses=[("giant_spider", "거대 거미", False, "bat", "8C7399", "거미줄 골짜기의 털북숭이 거미"),
                 ("alpha_wolf", "우두머리 늑대", False, "goblin", "BFBFCC", "흉터 난 은빛 대장 늑대"),
                 ("swamp_witch", "늪 마녀", True, "apprentice", "99D98C", "솥을 끼고 다니는 늪의 마녀"),
                 ("elder_treant", "천년 고목", False, "forest_guardian", "A6D98C", "얼굴이 새겨진 거대한 고목")]),

    dict(bg="ch03_crystal_cave", name="수정 동굴", ph_bg="exp_cave", tint="FFFFFF", floor="2D3249",
         theme="푸른 수정이 빛나는 지하 동굴. 종유석과 지하 호수.",
         stages=["동굴 입구", "종유석 통로", "메아리 광장", "지하 호수", "반짝이 수정밭",
                 "박쥐 둥지", "무너진 갱도", "수정 거울방", "깊은 틈새", "수정 왕좌"],
         monsters=[("glow_slime", "빛 슬라임", "soft", "cave_slime", "B3F2FF", "몸속이 빛나는 하늘색 슬라임"),
                   ("echo_bat", "메아리 박쥐", "fast", "cave_bat", "B3B3FF", "귀가 큰 동굴 박쥐"),
                   ("crystal_crab", "수정 게", "tank", "iron_beetle", "99E6FF", "등껍질이 수정인 게"),
                   ("rock_mole", "바위 두더지", "brute", "mine_goblin", "C7A68C", "헬멧 쓴 두더지")],
         bosses=[("cave_troll", "동굴 트롤", False, "mine_troll", "A6B3CC", "종유석 몽둥이를 든 트롤"),
                 ("stone_golem", "바위 골렘", False, "cave_golem", "C7C7D9", "바위 덩어리 골렘"),
                 ("crystal_queen", "수정 여왕", True, "crystal_imp", "D9B3FF", "수정 날개를 단 요정 여왕"),
                 ("crystal_wyrm", "수정 용", False, "gold_dragon", "8CD9FF", "몸이 수정으로 덮인 용")]),

    dict(bg="ch04_mine", name="버려진 광산", ph_bg="steel_mine", tint="FFFFFF", floor="42332C",
         theme="레일과 광차, 랜턴이 걸린 낡은 광산. 깊이 들어갈수록 강철 기계.",
         stages=["광산 입구", "낡은 레일길", "곡괭이 창고", "석탄 더미", "흔들다리 수직갱",
                 "광부 숙소 폐허", "화약 창고", "녹슨 승강기", "깊은 광맥", "강철 심장 갱도"],
         monsters=[("pick_goblin", "곡괭이 고블린", "brute", "mine_goblin", "E6C78C", "곡괭이를 든 광부 고블린"),
                   ("rust_beetle", "녹슨 딱정벌레", "tank", "iron_beetle", "E6A673", "녹슨 철 껍질 딱정벌레"),
                   ("cart_mimic", "광차 미믹", "soft", "coin_mimic", "BFB3A6", "이빨 달린 광차"),
                   ("lantern_ghost", "랜턴 유령", "caster", "wisp", "FFE68C", "랜턴 속에 사는 불빛 유령")],
         bosses=[("bomb_goblin", "폭탄 고블린", True, "gold_goblin", "FF9980", "폭탄을 던지는 고블린"),
                 ("rail_troll", "레일 트롤", False, "mine_troll", "B3A699", "레일을 휘두르는 트롤"),
                 ("drill_mole", "드릴 두더지왕", False, "mine_goblin", "D9B399", "코에 드릴을 단 두더지 왕"),
                 ("iron_giant", "강철 거인", False, "living_anvil", "B3BFCC", "광산 기계로 만든 강철 거인")]),

    dict(bg="ch05_desert", name="황금 사막", ph_bg="gold_vault", tint="FFE6B3", floor="C79A5B",
         theme="모래 언덕과 오아시스, 반쯤 묻힌 피라미드와 신전.",
         stages=["모래 언덕", "오아시스", "선인장 숲", "낙타 상인 쉼터", "모래폭풍 협곡",
                 "반쯤 묻힌 신전", "전갈 굴", "피라미드 계단", "미라 회랑", "파라오 무덤"],
         monsters=[("sand_scorpion", "모래 전갈", "brute", "iron_beetle", "F2D18C", "꼬리 독침 전갈"),
                   ("cactus_man", "선인장맨", "tank", "treant", "99D973", "꽃 핀 선인장 전사"),
                   ("dust_imp", "모래 도깨비", "fast", "crystal_imp", "F2C78C", "모래바람 타고 다니는 도깨비"),
                   ("mummy", "미라", "soft", "apprentice", "E6DCC7", "붕대 감은 꼬마 미라")],
         bosses=[("sand_worm", "모래 지렁이", False, "mine_troll", "E6B380", "모래 속에서 튀어나오는 거대 지렁이"),
                 ("desert_bandit", "사막 도적 두목", False, "goblin", "D99980", "터번에 곡도를 든 도적"),
                 ("sphinx", "스핑크스", True, "gold_goblin", "FFD98C", "수수께끼 내는 사자 몸 석상"),
                 ("pharaoh", "파라오", True, "archmage", "FFD24D", "황금 가면을 쓴 왕의 미라")]),

    dict(bg="ch06_snowfield", name="얼음 설원", ph_bg="exp_cave", tint="CCE6FF", floor="9FB8CC",
         theme="눈 덮인 마을과 얼어붙은 호수, 오로라. 끝에는 겨울 여왕의 얼음성.",
         stages=["눈 덮인 마을", "얼어붙은 호수", "고드름 숲", "눈보라 고개", "펭귄 빙판",
                 "설인 발자국", "얼음 동굴", "오로라 언덕", "얼음 성벽", "겨울 여왕의 성"],
         monsters=[("snow_slime", "눈 슬라임", "soft", "slime", "E6F2FF", "눈사람처럼 하얀 슬라임"),
                   ("ice_bat", "얼음 박쥐", "fast", "bat", "99CCFF", "얼음 날개 박쥐"),
                   ("frost_wolf", "서리 늑대", "brute", "goblin", "B3D9FF", "털에 서리 낀 흰 늑대"),
                   ("penguin_soldier", "펭귄 병사", "tank", "mushroom", "8CA6CC", "창 든 펭귄")],
         bosses=[("yeti", "설인", False, "ogre", "E6F2FF", "털북숭이 하얀 설인"),
                 ("ice_golem", "얼음 골렘", False, "cave_golem", "B3E6FF", "얼음 덩어리 골렘"),
                 ("frost_knight", "서리 기사", False, "forge_master", "A6C7F2", "얼음 갑옷 기사"),
                 ("ice_queen", "겨울 여왕", True, "archmage", "BFE6FF", "눈꽃 왕관의 얼음 마녀")]),

    dict(bg="ch07_volcano", name="불꽃 화산", ph_bg="forge_ruins", tint="FFFFFF", floor="5C2D21",
         theme="용암 강과 흑요석 절벽, 화산재가 날리는 화산.",
         stages=["화산 기슭", "뜨거운 온천", "화산재 평원", "용암 강 다리", "흑요석 절벽",
                 "불도마뱀 둥지", "분화구 가장자리", "불의 제단", "마그마 동굴", "화산 심장부"],
         monsters=[("magma_slime", "마그마 슬라임", "soft", "slime", "FF8C59", "부글부글 끓는 용암 슬라임"),
                   ("fire_lizard", "불도마뱀", "brute", "goblin", "FF7359", "꼬리에 불 붙은 도마뱀"),
                   ("ember_sprite", "불씨 요정", "caster", "ember", "FFB366", "불씨를 던지는 요정"),
                   ("obsidian_beetle", "흑요석 딱정벌레", "tank", "iron_beetle", "8C7380", "검은 유리 껍질 딱정벌레")],
         bosses=[("lava_golem", "용암 골렘", False, "living_anvil", "FF8059", "용암이 흐르는 바위 골렘"),
                 ("flame_imp", "불꽃 마귀", True, "crystal_imp", "FF6659", "불꽃 삼지창 마귀"),
                 ("fire_giant", "불의 거인", False, "forge_master", "FF9959", "불 수염 거인 대장장이"),
                 ("fire_dragon", "화염 드래곤", False, "gold_dragon", "FF6640", "화산의 붉은 드래곤")]),

    dict(bg="ch08_graveyard", name="유령 묘지", ph_bg="wisdom_tower", tint="B3B3CC", floor="2B2B3A",
         theme="안개 낀 묘지와 납골당, 저주받은 예배당. 보랏빛 달.",
         stages=["녹슨 철문", "비석 언덕", "까마귀 고목", "안개 납골당", "무덤지기 오두막",
                 "해골 계단", "저주받은 예배당", "유령 무도회장", "지하 묘실", "리치의 서재"],
         monsters=[("little_ghost", "꼬마 유령", "fast", "wisp", "E6E6FF", "이불 쓴 듯한 꼬마 유령"),
                   ("skeleton", "해골 병사", "brute", "goblin", "F2F2E6", "녹슨 칼을 든 해골"),
                   ("zombie", "좀비", "tank", "mine_goblin", "A6CC99", "느릿느릿 초록 좀비"),
                   ("curse_crow", "저주 까마귀", "caster", "bat", "8C80A6", "보라 눈의 까마귀")],
         bosses=[("grave_keeper", "무덤지기", False, "mine_troll", "B3A6BF", "삽을 든 거구의 무덤지기"),
                 ("banshee", "밴시", True, "wisp", "CCB3FF", "울부짖는 여인 유령"),
                 ("death_knight", "죽음의 기사", False, "forge_master", "9980B3", "해골 말을 탄 검은 기사"),
                 ("lich", "리치", True, "archmage", "B399FF", "해골 마법사 왕")]),

    dict(bg="ch09_sky_island", name="하늘 섬", ph_bg="diamond_vault", tint="D9F2FF", floor="8CC7E6",
         theme="구름 위에 떠 있는 섬과 무지개 다리, 천공 신전.",
         stages=["구름 선착장", "무지개 다리", "바람개비 언덕", "떠다니는 정원", "천둥 구름길",
                 "그리핀 둥지", "하늘 등대", "폭풍의 눈", "천공 신전 계단", "하늘 왕좌"],
         monsters=[("cloud_puff", "구름 뭉치", "soft", "slime", "F2F7FF", "몽실몽실 구름 생물"),
                   ("harpy", "하피", "fast", "bat", "E6CCB3", "깃털 날개 새 소녀"),
                   ("wind_fairy", "바람 요정", "caster", "wisp", "CCFFF2", "바람개비를 든 요정"),
                   ("sky_turtle", "하늘 거북", "tank", "iron_beetle", "B3E6CC", "등에 구름 낀 거북")],
         bosses=[("griffin", "그리핀", False, "gold_goblin", "F2D9A6", "독수리 머리 사자"),
                 ("thunder_golem", "천둥 골렘", False, "cave_golem", "FFF299", "번개를 두른 돌 골렘"),
                 ("storm_spirit", "폭풍 정령", True, "wisp", "B3CCFF", "소용돌이 몸 정령"),
                 ("sky_dragon", "하늘 용", False, "gold_dragon", "F2FAFF", "흰 구름 갈기의 용")]),

    dict(bg="ch10_demon_castle", name="마왕성", ph_bg="abyss_lord", tint="FFFFFF", floor="1F1E2F",
         theme="검은 성과 붉은 달, 지하 감옥과 실험실. 마지막엔 마왕의 옥좌.",
         stages=["검은 성문", "해자 다리", "가고일 회랑", "지하 감옥", "마법 실험실",
                 "피의 연회장", "그림자 도서관", "거울의 방", "마왕의 계단", "마왕의 옥좌"],
         monsters=[("imp", "꼬마 악마", "fast", "crystal_imp", "D98CFF", "꼬리 달린 장난꾸러기 악마"),
                   ("hell_hound", "지옥견", "brute", "goblin", "E66659", "불꽃 갈기 검은 개"),
                   ("gargoyle", "가고일", "tank", "cave_golem", "9999A6", "날개 달린 돌 석상"),
                   ("dark_mage", "흑마법사", "caster", "apprentice", "A680D9", "후드 쓴 마왕군 마법사")],
         bosses=[("jailer", "감옥 간수", False, "mine_troll", "A69999", "열쇠 꾸러미를 찬 거구 간수"),
                 ("vampire_count", "흡혈귀 백작", True, "archmage", "E6667F", "망토 두른 흡혈귀"),
                 ("shadow_knight", "그림자 기사", False, "forge_master", "8073A6", "그림자로 된 기사"),
                 ("demon_king", "마왕", True, "abyss_lord", "CC66FF", "뿔 왕관의 마왕")]),
]


def cs_color(hexstr):
    r, g, b = (int(hexstr[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    return "new Color(%.2ff, %.2ff, %.2ff)" % (r, g, b)


def cs_float(v):
    return ("%g" % v) + "f"


def check():
    ids = set()
    art_dir = os.path.join(ROOT, "Assets/Resources/Art/Monsters")
    bg_dir = os.path.join(ROOT, "Assets/Resources/Art/Background")
    for ch in CHAPTERS:
        assert len(ch["stages"]) == 10 and len(ch["monsters"]) == 4 and len(ch["bosses"]) == 4, ch["name"]
        assert os.path.exists(os.path.join(bg_dir, ch["ph_bg"] + ".png")), ch["ph_bg"]
        for m in ch["monsters"] + ch["bosses"]:
            assert m[0] not in ids, "id 중복: " + m[0]
            ids.add(m[0])
            ph = m[3] or m[0]
            assert os.path.exists(os.path.join(art_dir, ph + ".png")), "임시 그림 없음: " + ph


def write_cs():
    out = []
    w = out.append
    w("// 이 파일은 Art_Source/Stages/stage_chapters.py 로 만들었어요. 고칠 때는 그 파일을 고치고 다시 실행하세요.")
    w("using UnityEngine;")
    w("")
    w("namespace IdleGacha.Data")
    w("{")
    w("    public static partial class DefaultData")
    w("    {")
    w("        /// <summary>기본 사냥 챕터 10개: 챕터마다 배경·일반 몬스터 4종·보스 4종, 스테이지마다 개발자용 이름.</summary>")
    w("        public static System.Collections.Generic.List<StageChapter> CreateStageChapters()")
    w("        {")
    w("            var list = new System.Collections.Generic.List<StageChapter>();")
    w("            StageChapter c;")
    for n, ch in enumerate(CHAPTERS, 1):
        w("")
        w("            // %d챕터: %s" % (n, ch["name"]))
        w("            c = Chapter(\"%s\", \"%s\", \"%s\", %s, %s);" % (
            ch["name"], ch["bg"], ch["ph_bg"], cs_color(ch["tint"]), cs_color(ch["floor"])))
        for (mid, name, arch, ph, col, _desc) in ch["monsters"]:
            size, hp, atk, iv, rng, spd, gold = ARCHETYPES[arch]
            w("            c.monsters.Add(StageMonster(\"%s\", \"%s\", \"%s\", %s, %s, %d, %d, %s, %s, %s, %d));" % (
                mid, name, ph, cs_color(col), cs_float(size), hp, atk, cs_float(iv), cs_float(rng), cs_float(spd), gold))
        for i, (bid, name, caster, ph, col, _desc) in enumerate(ch["bosses"]):
            hp, atk, iv, rng, spd, gold = BOSS_STATS
            if caster:
                rng = BOSS_CASTER_RANGE
            size = CHAPTER_BOSS_SIZE if i == len(ch["bosses"]) - 1 else MID_BOSS_SIZE
            if bid == "ogre":
                size = 0.9  # 예전 기본 보스 크기 그대로
            w("            c.bosses.Add(StageMonster(\"%s\", \"%s\", \"%s\", %s, %s, %d, %d, %s, %s, %s, %d));" % (
                bid, name, ph, cs_color(col), cs_float(size), hp, atk, cs_float(iv), cs_float(rng), cs_float(spd), gold))
        names = ", ".join("\"%s\"" % s for s in ch["stages"])
        w("            AddStages(c, %s);" % names)
        w("            list.Add(c);")
    w("")
    w("            return list;")
    w("        }")
    w("")
    w("        /// <summary>스테이지 1~10 에 나오는 몬스터(챕터 몬스터 번호)와 보스(챕터 보스 번호). 1~3: 보스 A, 4~6: B, 7~9: C, 10: 챕터 대장.</summary>")
    w("        static readonly int[][] StageMonsterPattern =")
    w("        {")
    for boss, ms in STAGE_PATTERN:
        w("            new[] { %s }," % ", ".join(str(x) for x in ms))
    w("        };")
    w("        static readonly int[] StageBossPattern = { %s };" % ", ".join(str(b) for b, _ in STAGE_PATTERN))
    w("")
    w("        static void AddStages(StageChapter c, params string[] devNames)")
    w("        {")
    w("            for (int i = 0; i < devNames.Length; i++)")
    w("            {")
    w("                int p = Mathf.Min(i, StageBossPattern.Length - 1);")
    w("                c.stages.Add(new StageEntry(devNames[i], StageBossPattern[p], StageMonsterPattern[p]));")
    w("            }")
    w("        }")
    w("")
    w("        static StageChapter Chapter(string devName, string backgroundId, string placeholderBackgroundId, Color placeholderTint, Color floorColor)")
    w("        {")
    w("            return new StageChapter")
    w("            {")
    w("                devName = devName, backgroundId = backgroundId, placeholderBackgroundId = placeholderBackgroundId,")
    w("                placeholderTint = placeholderTint, floorColor = floorColor")
    w("            };")
    w("        }")
    w("")
    w("        static MonsterData StageMonster(string id, string name, string placeholderArtId, Color color, float size,")
    w("            double hp, double atk, float interval, float range, float speed, double gold)")
    w("        {")
    w("            var m = Monster(id, name, color, size, hp, atk, interval, range, speed, gold);")
    w("            m.placeholderArtId = placeholderArtId;")
    w("            return m;")
    w("        }")
    w("    }")
    w("}")
    path = os.path.join(ROOT, "Assets/Scripts/Data/DefaultStageChapters.cs")
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print("wrote", path)


def write_md():
    out = []
    w = out.append
    w("# 기본 사냥 챕터 · 몬스터 · 보스 (개발자용 이름)")
    w("")
    w("> 이 파일은 `Art_Source/Stages/stage_chapters.py` 로 만들었어요. 이름·몬스터를 바꾸려면 그 파일을 고치고 다시 실행하거나,")
    w("> Unity 에서 `StageTable` 에셋의 **Chapters** 를 직접 고치면 돼요.")
    w("")
    w("- 챕터 = 스테이지 10개 (1-1 ~ 1-10). 10챕터까지 다 돌면 1챕터 배경·몬스터로 다시 시작하고 능력치는 계속 올라가요 (2회차, 3회차 …).")
    w("- **개발자용 이름**은 플레이어에게 안 보여요. 에디터·개발용 빌드에서만 웨이브 글자 아래에 `[개발] 초록 들판 · 이슬 언덕` 처럼 작게 보여요.")
    w("  (StageTable 의 **Show Dev Names** 를 끄면 개발용 빌드에서도 숨겨요.)")
    w("- 스테이지마다 나오는 일반 몬스터 조합이 달라요. 보스는 1~3 / 4~6 / 7~9 / 10 스테이지마다 바뀌어요 (챕터당 보스 4마리).")
    w("- 그림이 아직 없는 몬스터·배경은 비슷한 기존 그림을 몬스터 색으로 물들여 임시로 보여 줘요.")
    w("")
    w("## 그림 넣는 방법")
    w("")
    w("| 종류 | 파일 위치 | 크기 |")
    w("| --- | --- | --- |")
    w("| 몬스터·보스 | `Assets/Resources/Art/Monsters/{영문 id}.png` | 256x256 정사각형, 투명 배경, **왼쪽을 보게** |")
    w("| 챕터 배경 | `Assets/Resources/Art/Background/{배경 id}.png` | 1024x1024 (가로:세로 21.1:15.2 장면을 늘려 저장) |")
    w("")
    w("파일 이름만 맞춰서 넣으면 코드 수정 없이 바로 바뀌어요. 그림 보내 주시면 제가 크기 맞춰서 넣어 드릴게요.")
    w("")
    w("## 한눈에 보기")
    w("")
    w("| 챕터 | 개발자용 이름 | 배경 id | 일반 몬스터 | 보스 (1~3 / 4~6 / 7~9 / 10) |")
    w("| --- | --- | --- | --- | --- |")
    for n, ch in enumerate(CHAPTERS, 1):
        ms = ", ".join(m[1] for m in ch["monsters"])
        bs = " / ".join(b[1] for b in ch["bosses"])
        w("| %d | %s | `%s` | %s | %s |" % (n, ch["name"], ch["bg"], ms, bs))
    w("")
    for n, ch in enumerate(CHAPTERS, 1):
        w("## %d챕터: %s" % (n, ch["name"]))
        w("")
        have_bg = os.path.exists(os.path.join(ROOT, "Assets/Resources/Art/Background", ch["bg"] + ".png"))
        w("- 배경: `%s.png` %s" % (ch["bg"], "(그림 있음)" if have_bg else "(그려 주세요, 지금은 `%s` 배경으로 대신)" % ch["ph_bg"]))
        w("- 분위기: %s" % ch["theme"])
        w("")
        w("| 스테이지 | 개발자용 이름 | 나오는 몬스터 | 보스 |")
        w("| --- | --- | --- | --- |")
        for i, sname in enumerate(ch["stages"]):
            boss, ms = STAGE_PATTERN[i]
            w("| %d-%d | %s | %s | %s |" % (n, i + 1, sname, ", ".join(ch["monsters"][x][1] for x in ms), ch["bosses"][boss][1]))
        w("")
        w("| 구분 | 이름 | 파일 이름 | 특징 | 그림 설명 |")
        w("| --- | --- | --- | --- | --- |")
        art_dir = os.path.join(ROOT, "Assets/Resources/Art/Monsters")
        for (mid, name, arch, ph, _c, desc) in ch["monsters"]:
            have = os.path.exists(os.path.join(art_dir, mid + ".png"))
            w("| 일반 | %s | `%s.png`%s | %s | %s |" % (name, mid, " ✅" if have else "", ARCHETYPE_KO[arch], desc))
        for i, (bid, name, caster, ph, _c, desc) in enumerate(ch["bosses"]):
            have = os.path.exists(os.path.join(art_dir, bid + ".png"))
            w("| %s | %s | `%s.png`%s | %s | %s |" % (BOSS_SLOT_KO[i], name, bid, " ✅" if have else "",
                                                    "원거리" if caster else "근접", desc))
        w("")
    w("✅ = 이미 그림이 있어요. 나머지는 지금 임시 그림이에요.")
    path = os.path.join(ROOT, "docs/STAGE_CHAPTERS.md")
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print("wrote", path)


def write_preview():
    from PIL import Image, ImageDraw, ImageFont
    art_dir = os.path.join(ROOT, "Assets/Resources/Art/Monsters")
    font_path = os.path.join(ROOT, "Assets/Resources/Fonts/Jua-Regular.ttf")
    cell, label_h, head_w = 150, 34, 190
    cols = 8
    W = head_w + cols * cell
    H = len(CHAPTERS) * (cell + label_h) + 60
    sheet = Image.new("RGBA", (W, H), (38, 40, 56, 255))
    d = ImageDraw.Draw(sheet)
    f_big = ImageFont.truetype(font_path, 26)
    f_small = ImageFont.truetype(font_path, 18)
    d.text((14, 14), "챕터별 몬스터와 보스 (임시 그림: 비슷한 그림을 색칠한 것)   |   왼쪽 4칸 일반 몬스터, 오른쪽 4칸 보스 A, B, C, 챕터 대장", font=f_small, fill=(255, 235, 160))
    for r, ch in enumerate(CHAPTERS):
        y = 50 + r * (cell + label_h)
        d.text((14, y + cell // 2 - 26), "%d. %s" % (r + 1, ch["name"]), font=f_big, fill=(255, 255, 255))
        d.text((14, y + cell // 2 + 8), ch["bg"], font=f_small, fill=(170, 175, 200))
        for c, m in enumerate(ch["monsters"] + ch["bosses"]):
            mid, name, ph, col = m[0], m[1], m[3], m[4]
            x = head_w + c * cell
            bgcol = (52, 55, 75, 255) if c < 4 else (75, 52, 62, 255)
            d.rounded_rectangle([x + 4, y + 2, x + cell - 4, y + cell + label_h - 4], 12, fill=bgcol)
            own = os.path.join(art_dir, mid + ".png")
            if os.path.exists(own):
                im = Image.open(own).convert("RGBA")
            else:
                im = Image.open(os.path.join(art_dir, ph + ".png")).convert("RGBA")
                tr, tg, tb = (int(col[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
                # 게임과 같은 계산: 색을 흰색 쪽으로 20% 밝힌 뒤 곱하기
                tr, tg, tb = (v + (1 - v) * 0.2 for v in (tr, tg, tb))
                px = im.load()
                for yy in range(im.height):
                    for xx in range(im.width):
                        pr, pg, pb, pa = px[xx, yy]
                        if pa:
                            px[xx, yy] = (int(pr * tr), int(pg * tg), int(pb * tb), pa)
            im = im.resize((cell - 16, cell - 16), Image.LANCZOS)
            sheet.alpha_composite(im, (x + 8, y + 4))
            tw = d.textlength(name, font=f_small)
            d.text((x + (cell - tw) / 2, y + cell - 4), name, font=f_small, fill=(255, 255, 255) if c < 7 else (255, 200, 120))
    path = os.path.join(ROOT, "Art_Source/Stages/placeholder_preview.png")
    sheet.convert("RGB").save(path)
    print("wrote", path)


if __name__ == "__main__":
    check()
    write_cs()
    write_md()
    if "--no-preview" not in sys.argv:
        write_preview()
