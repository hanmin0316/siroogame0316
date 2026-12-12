using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Data
{
    /// <summary>전투에서 스킬이 터지는 모양 (이펙트와 맞는 대상이 달라요).</summary>
    public enum SkillKind
    {
        Strike,   // 가까운 적 하나를 여러 번 베기
        Missile,  // 마법탄·화살을 여러 발 날려요 (맞은 자리에 작은 폭발)
        Blast,    // 적 자리에서 큰 폭발 (둘레의 적 모두)
        Meteor,   // 하늘에서 큰 덩어리가 떨어져 폭발
        Bolt,     // 하늘에서 번개가 여러 적에게
        Rain,     // 넓은 곳에 화살·얼음이 쏟아져요
        Beam,     // 앞으로 쭉 뻗는 빛줄기 (한 줄의 적 모두)
        Pillar,   // 적 자리에 빛기둥
        Vortex,   // 적 자리에 소용돌이가 돌며 여러 번 피해
        Whirl,    // 내 둘레를 한 바퀴 베기
        Poison,   // 맞은 적에게 독 (몇 초 동안 계속 피해)
        Heal,     // 아군 회복
        Shield,   // 받는 피해 줄이기 (오라)
        Rally     // 공격력 올리기 (오라)
    }

    /// <summary>스킬 하나의 전투 모양: 종류, 색, 횟수, 범위, 누구에게.</summary>
    public class SkillCombat
    {
        public SkillKind kind;
        public Color color;
        public int hits = 1;           // 때리는 횟수·발 수·번개 수
        public float radius = 1.6f;    // 폭발·소용돌이 반경 (월드 칸)
        public bool party;             // Heal/Shield/Rally: 파티 모두 (false 면 자기 또는 가장 다친 한 명)
        public bool allEnemies;        // 모든 적에게 (기둥·폭발·번개)
        public bool revive;            // 쓰러진 아군을 일으켜요 (부활)

        public SkillCombat(SkillKind kind, uint rgb, int hits = 1, float radius = 1.6f)
        {
            this.kind = kind;
            color = new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
            this.hits = hits;
            this.radius = radius;
        }

        public SkillCombat Party() { party = true; return this; }
        public SkillCombat All() { allEnemies = true; return this; }
        public SkillCombat Revive() { revive = true; party = true; return this; }

        public bool IsSupport => kind == SkillKind.Heal || kind == SkillKind.Shield || kind == SkillKind.Rally;
    }

    /// <summary>
    /// 모든 스킬의 전투 모양 표 (스킬 id → SkillCombat).
    /// 소환 스킬 id 는 {직업}_sk_{등급}{순서} (DefaultData 의 시트 순서), 기본 스킬은 {직업}_skill1·2.
    /// 표에 없는 스킬은 직업에 맞는 기본 모양을 써요.
    /// </summary>
    public static class SkillCombatTable
    {
        // 색
        const uint Steel = 0xE8F2FF, Sky = 0x7FD0FF, Gold = 0xFFD54A, Fire = 0xFF6A2A, Ember = 0xFFA030, Earth = 0xC98A4A,
            Arcane = 0xB070FF, Ice = 0x9AE8FF, Volt = 0xFFF06A, Water = 0x4AA8FF, Galaxy = 0x9A6BFF, Nova = 0xFFF4D0,
            Leaf = 0x8CF07A, Poison = 0x8CE04A, Wind = 0xB8FFD8, Holy = 0xFFF0A0, Heal = 0x7CFF9A, Red = 0xFF5050, Star = 0xFFF7B0;

        static Dictionary<string, SkillCombat> table;

        static Dictionary<string, SkillCombat> Table
        {
            get
            {
                if (table != null) return table;
                table = new Dictionary<string, SkillCombat>
                {
                    // ----- 기사 -----
                    ["knight_sk_00"] = new SkillCombat(SkillKind.Strike, Steel, 2),                     // 베기
                    ["knight_sk_01"] = new SkillCombat(SkillKind.Shield, Sky),                          // 방패 막기
                    ["knight_sk_02"] = new SkillCombat(SkillKind.Beam, Ember),                          // 돌진
                    ["knight_sk_10"] = new SkillCombat(SkillKind.Whirl, Steel, 2, 2.2f),                // 회오리 베기
                    ["knight_sk_11"] = new SkillCombat(SkillKind.Strike, Sky, 4),                       // 질풍 찌르기
                    ["knight_sk_12"] = new SkillCombat(SkillKind.Shield, 0xB0C4DE),                     // 철벽
                    ["knight_sk_20"] = new SkillCombat(SkillKind.Strike, Steel, 5),                     // 연속 베기
                    ["knight_sk_21"] = new SkillCombat(SkillKind.Shield, Gold).Party(),                 // 빛의 방패
                    ["knight_sk_22"] = new SkillCombat(SkillKind.Rally, Red).Party(),                   // 전투의 함성
                    ["knight_sk_30"] = new SkillCombat(SkillKind.Blast, Fire, 1, 2.0f),                 // 화염 일격
                    ["knight_sk_31"] = new SkillCombat(SkillKind.Shield, Gold).Party(),                 // 수호의 성채
                    ["knight_sk_32"] = new SkillCombat(SkillKind.Whirl, Earth, 3, 3.0f),                // 대지 폭발
                    ["knight_sk_40"] = new SkillCombat(SkillKind.Rally, Gold).Party(),                  // 수호신 강림
                    ["knight_sk_41"] = new SkillCombat(SkillKind.Pillar, Holy, 1, 2.4f).All(),          // 성광 폭발
                    // ----- 마법사 -----
                    ["mage_sk_00"] = new SkillCombat(SkillKind.Missile, Fire, 1),                       // 불화살
                    ["mage_sk_01"] = new SkillCombat(SkillKind.Blast, Arcane, 1, 1.6f),                 // 비전 폭발
                    ["mage_sk_02"] = new SkillCombat(SkillKind.Shield, Water),                          // 마나 보호막
                    ["mage_sk_10"] = new SkillCombat(SkillKind.Blast, Fire, 1, 2.0f),                   // 파이어볼
                    ["mage_sk_11"] = new SkillCombat(SkillKind.Bolt, Volt, 1),                          // 번개
                    ["mage_sk_12"] = new SkillCombat(SkillKind.Blast, Ice, 1, 1.8f),                    // 서리 결정
                    ["mage_sk_20"] = new SkillCombat(SkillKind.Meteor, Fire, 1, 2.4f),                  // 메테오
                    ["mage_sk_21"] = new SkillCombat(SkillKind.Bolt, Volt, 4),                          // 연쇄 번개
                    ["mage_sk_22"] = new SkillCombat(SkillKind.Vortex, Arcane, 4, 2.0f),                // 비전 폭풍
                    ["mage_sk_30"] = new SkillCombat(SkillKind.Rain, Ice, 14, 3.0f),                    // 눈보라
                    ["mage_sk_31"] = new SkillCombat(SkillKind.Vortex, Fire, 5, 2.2f),                  // 화염 소용돌이
                    ["mage_sk_32"] = new SkillCombat(SkillKind.Vortex, Water, 5, 2.4f),                 // 해일 소용돌이
                    ["mage_sk_40"] = new SkillCombat(SkillKind.Vortex, Galaxy, 7, 3.2f),                // 은하 소용돌이
                    ["mage_sk_41"] = new SkillCombat(SkillKind.Blast, Nova, 1, 4.5f).All(),             // 초신성
                    // ----- 궁수 -----
                    ["archer_sk_00"] = new SkillCombat(SkillKind.Missile, Steel, 1),                    // 조준 사격
                    ["archer_sk_01"] = new SkillCombat(SkillKind.Beam, Leaf),                           // 관통 화살
                    ["archer_sk_02"] = new SkillCombat(SkillKind.Rally, Leaf),                          // 질주
                    ["archer_sk_10"] = new SkillCombat(SkillKind.Missile, Steel, 3),                    // 삼연발
                    ["archer_sk_11"] = new SkillCombat(SkillKind.Poison, Poison, 1),                    // 독화살
                    ["archer_sk_12"] = new SkillCombat(SkillKind.Poison, 0xA0D060, 1, 1.8f).All(),     // 가시 덫
                    ["archer_sk_20"] = new SkillCombat(SkillKind.Rain, Steel, 16, 3.0f),                // 화살비
                    ["archer_sk_21"] = new SkillCombat(SkillKind.Vortex, Wind, 4, 2.0f),                // 회오리 화살
                    ["archer_sk_22"] = new SkillCombat(SkillKind.Rally, Gold),                          // 매의 눈
                    ["archer_sk_30"] = new SkillCombat(SkillKind.Missile, Fire, 2),                     // 화염 화살
                    ["archer_sk_31"] = new SkillCombat(SkillKind.Bolt, Volt, 3),                        // 번개 화살
                    ["archer_sk_32"] = new SkillCombat(SkillKind.Missile, Ember, 6),                    // 불꽃 연사
                    ["archer_sk_40"] = new SkillCombat(SkillKind.Meteor, Star, 3, 2.4f),                // 유성 화살
                    ["archer_sk_41"] = new SkillCombat(SkillKind.Beam, Star, 1, 1.4f),                  // 별빛 화살
                    // ----- 성직자 -----
                    ["priest_sk_00"] = new SkillCombat(SkillKind.Heal, Heal),                           // 치유
                    ["priest_sk_01"] = new SkillCombat(SkillKind.Rally, Gold).Party(),                  // 축복
                    ["priest_sk_02"] = new SkillCombat(SkillKind.Heal, Holy).Party(),                   // 기도
                    ["priest_sk_10"] = new SkillCombat(SkillKind.Heal, Heal).Party(),                   // 집단 치유
                    ["priest_sk_11"] = new SkillCombat(SkillKind.Shield, Holy).Party(),                 // 신성한 방패
                    ["priest_sk_12"] = new SkillCombat(SkillKind.Pillar, Holy, 1, 1.6f),                // 성스러운 빛
                    ["priest_sk_20"] = new SkillCombat(SkillKind.Heal, Gold).Revive(),                  // 부활
                    ["priest_sk_21"] = new SkillCombat(SkillKind.Pillar, Holy, 1, 2.0f),                // 빛의 기둥
                    ["priest_sk_22"] = new SkillCombat(SkillKind.Shield, Sky).Party(),                  // 수호의 가호
                    ["priest_sk_30"] = new SkillCombat(SkillKind.Pillar, Gold, 1, 2.0f).All(),          // 천상의 문
                    ["priest_sk_31"] = new SkillCombat(SkillKind.Vortex, Wind, 3, 2.2f),               // 정화의 바람 (이펙트에 맞춰 적에게 회오리)
                    ["priest_sk_32"] = new SkillCombat(SkillKind.Rally, Holy).Party(),                  // 천사의 날개
                    ["priest_sk_40"] = new SkillCombat(SkillKind.Pillar, Star, 1, 2.6f).All(),          // 천상의 눈
                    ["priest_sk_41"] = new SkillCombat(SkillKind.Shield, Holy).Party(),                 // 성역
                    // ----- 기본 스킬 (장비 창 스킬 탭에서 배우는 것) -----
                    ["knight_skill1"] = new SkillCombat(SkillKind.Strike, Sky, 1),                      // 방패 강타
                    ["knight_skill2"] = new SkillCombat(SkillKind.Shield, Ember),                       // 도발
                    ["mage_skill1"] = new SkillCombat(SkillKind.Blast, Fire, 1, 1.6f),                  // 파이어볼
                    ["mage_skill2"] = new SkillCombat(SkillKind.Shield, Arcane),                        // 순간이동
                    ["priest_skill1"] = new SkillCombat(SkillKind.Heal, Holy).Party(),                  // 성스러운 치유
                    ["priest_skill2"] = new SkillCombat(SkillKind.Shield, Sky).Party(),                 // 보호막
                    ["archer_skill1"] = new SkillCombat(SkillKind.Missile, Ember, 2),                   // 더블 샷
                    ["archer_skill2"] = new SkillCombat(SkillKind.Rally, Leaf),                         // 매의 눈
                };
                return table;
            }
        }

        /// <summary>스킬 id 의 전투 모양. 표에 없으면 직업에 맞는 기본 모양.</summary>
        public static SkillCombat For(string skillId, string heroId)
        {
            if (!string.IsNullOrEmpty(skillId) && Table.TryGetValue(skillId, out var spec)) return spec;
            switch (heroId)
            {
                case "mage": return new SkillCombat(SkillKind.Blast, Arcane, 1, 1.6f);
                case "archer": return new SkillCombat(SkillKind.Missile, Steel, 2);
                case "priest": return new SkillCombat(SkillKind.Heal, Heal).Party();
                default: return new SkillCombat(SkillKind.Strike, Steel, 2);
            }
        }

        /// <summary>표에 있는 스킬 id 모두 (검사용).</summary>
        public static IEnumerable<string> AllIds => Table.Keys;
    }
}
