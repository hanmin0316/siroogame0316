using System;
using System.Collections;
using System.Collections.Generic;
using IdleGacha.Content;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 자동 전투 진행. 파티를 배치하고, 컨텐츠(IBattleContent)가 주는 웨이브를 순서대로 소환합니다.
    /// 웨이브를 모두 깨면 content.OnCleared(), 파티가 전멸하면 content.OnFailed() 를 부릅니다.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        // 화면 배치 (세로 화면 기준, 월드 좌표)
        static readonly Vector2[] HeroSlots =
        {
            // 배경 그림의 넓은 바닥(계단·제단 앞) 위에 서도록 y -2.5 ~ 0.4 사이에 배치해요.
            // 아래 강화 영역(약 y -3.0 아래)을 열어도 가려지지 않아요.
            new Vector2(-1.9f, -1.0f),  // 주인공 (앞줄)
            new Vector2(-3.4f, 0.4f),
            new Vector2(-4.0f, -1.1f),
            new Vector2(-3.4f, -2.5f),
        };
        const float MonsterSpawnX = 4.8f;
        const float FieldTop = 0.4f;
        const float FieldBottom = -2.5f;

        /// <summary>
        /// 사냥터에서 캐릭터·몬스터를 모두 이만큼 키워 그려요 (1 = 원래 크기).
        /// 발 위치는 그대로 두고 위로 커지게 해요. 체력바·이름표·그림자는 그림 크기에 맞춰 따라와요.
        /// 근접 공격 거리도 같은 비율로 늘려서 서로 겹쳐 보이지 않게 해요.
        /// </summary>
        public const float UnitScale = 1.2f;

        /// <summary>근접(2칸 미만) 공격 거리만 UnitScale 만큼 늘려요. 원거리는 그대로.</summary>
        static float ScaledRange(float range)
        {
            return range < 2f ? Mathf.Min(range * UnitScale, 1.95f) : range;
        }

        /// <summary>그림을 UnitScale 로 키웠을 때 발이 내려가지 않도록 위치를 올려 줄 양.</summary>
        static Vector2 FeetLift(Unit unit)
        {
            // Feet 는 지금(키운) 크기 기준이라, 원래 크기였을 때보다 더 내려간 만큼만 올려요
            return Vector2.up * (unit.transform.position.y - unit.Feet.y) * (1f - 1f / UnitScale);
        }

        public bool IsRunning { get; private set; }
        public IBattleContent Content { get; private set; }
        public int WaveIndex { get; private set; }

        /// <summary>이번 판에 몬스터에게 준 피해량 합계 (레이드 점수).</summary>
        public double DamageDealt { get; private set; }
        /// <summary>제한 시간이 있는 컨텐츠(레이드)의 남은 시간(초). 제한 시간이 없으면 -1.</summary>
        public float TimeLeft { get; private set; } = -1f;
        public bool HasTimeLimit => TimeLeft >= 0f;

        /// <summary>(컨텐츠 제목, 현재 웨이브 1부터, 전체 웨이브, 보스 웨이브 여부)</summary>
        public event Action<string, int, int, bool> WaveStarted;
        public event Action<bool> BattleEnded; // true = 승리

        GameManager game;
        readonly List<Unit> heroes = new List<Unit>();
        readonly List<HeroData> heroData = new List<HeroData>();
        readonly List<Unit> monsters = new List<Unit>();
        readonly List<SkillCaster> casters = new List<SkillCaster>();

        public void Init(GameManager owner)
        {
            game = owner;
            var party = game.Config.party;
            for (int i = 0; i < party.Count; i++)
            {
                var data = party[i];
                var go = new GameObject("Hero_" + data.id);
                go.transform.SetParent(transform, false);
                var unit = go.AddComponent<Unit>();
                unit.isHealer = data.role == HeroRole.Healer;
                unit.motion = MotionFor(data);
                unit.critChance = data.critChance;
                unit.critMultiplier = data.critMultiplier;
                unit.attackInterval = data.attackInterval;
                unit.attackRange = ScaledRange(data.attackRange);
                unit.moveSpeed = data.moveSpeed;
                unit.Setup(this, Team.Hero, data.displayName, data.color, data.size * UnitScale, false, game.Equipment.HeroArt(data));
                unit.homePosition = Slot(i) + FeetLift(unit);
                unit.Died += OnHeroDied;
                var caster = go.AddComponent<SkillCaster>();
                caster.Init(unit, this, data.id);
                casters.Add(caster);
                heroes.Add(unit);
                heroData.Add(data);
            }
            RefreshPartyStats();
            RefreshAppearance();
        }

        /// <summary>영웅의 평타 모션. 데이터에 Auto 면 역할·사거리·id 로 골라요.</summary>
        static AttackMotion MotionFor(HeroData data)
        {
            if (data.motion != AttackMotion.Auto) return data.motion;
            if (data.role == HeroRole.Healer) return AttackMotion.Heal;
            if (data.attackRange < 2f) return AttackMotion.Melee;
            string id = data.id.ToLowerInvariant();
            if (id.Contains("archer") || id.Contains("bow") || id.Contains("hunter")) return AttackMotion.Bow;
            return AttackMotion.Magic;
        }

        static Vector2 Slot(int index)
        {
            if (index < HeroSlots.Length) return HeroSlots[index];
            // 영웅이 4명보다 많아지면 뒤쪽에 추가 배치
            return new Vector2(-4.6f, FieldBottom + (index - HeroSlots.Length) * 1.0f);
        }

        /// <summary>무기 강화 + 장비·스킬(장비 창)에 맞춰 영웅마다 능력치를 다시 계산합니다.</summary>
        public void RefreshPartyStats()
        {
            var eq = game.Equipment;
            for (int i = 0; i < heroes.Count; i++)
            {
                heroes[i].SetStats(eq.MaxHp(heroData[i]), eq.Attack(heroData[i]));
                casters[i].SetSkills(eq.BattleSkills(heroData[i])); // 장착·레벨업한 스킬을 바로 전투에
            }
        }

        /// <summary>장비 창에서 고른 의상·색감을 전투 캐릭터에 입혀요.</summary>
        public void RefreshAppearance()
        {
            var eq = game.Equipment;
            for (int i = 0; i < heroes.Count; i++)
            {
                heroes[i].SetAppearance(eq.HeroArt(heroData[i]), eq.HeroTint(heroData[i]));
            }
        }

        public void StartContent(IBattleContent content)
        {
            StopAllCoroutines();
            foreach (var m in monsters)
            {
                if (m != null) Destroy(m.gameObject);
            }
            monsters.Clear();

            foreach (var h in heroes) h.ResetForBattle(h.homePosition);
            foreach (var c in casters) c.ResetTimers();

            Content = content;
            WaveIndex = 0;
            DamageDealt = 0;
            TimeLeft = content is ITimedContent timed ? timed.TimeLimit : -1f;
            IsRunning = true;
            StartCoroutine(SpawnWave(0.6f));
        }

        void Update()
        {
            if (!IsRunning || TimeLeft < 0f) return;
            TimeLeft -= Time.deltaTime;
            if (TimeLeft > 0f) return;
            TimeLeft = 0f;
            IsRunning = false;
            StartCoroutine(EndByTimeUp());
        }

        /// <summary>개발용: 남은 시간을 바꿔요 (레이드를 빨리 끝내 보기).</summary>
        public void SetTimeLeft(float seconds)
        {
            if (IsRunning && TimeLeft >= 0f) TimeLeft = Mathf.Max(0.01f, seconds);
        }

        IEnumerator EndByTimeUp()
        {
            BattleEnded?.Invoke(false);
            yield return new WaitForSeconds(1.0f);
            if (Content is ITimedContent timed) timed.OnTimeUp();
        }

        IEnumerator SpawnWave(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!IsRunning) yield break;

            var spawns = Content.BuildWave(WaveIndex);
            for (int i = 0; i < spawns.Count; i++)
            {
                float t = spawns.Count == 1 ? 0.5f : i / (float)(spawns.Count - 1);
                var pos = new Vector2(MonsterSpawnX + UnityEngine.Random.Range(0f, 0.8f), Mathf.Lerp(FieldTop, FieldBottom, t));
                SpawnMonster(spawns[i], pos);
            }
            WaveStarted?.Invoke(Content.Title, WaveIndex + 1, Content.WaveCount, Content.IsBossWave(WaveIndex));
        }

        void SpawnMonster(MonsterSpawn spawn, Vector2 position)
        {
            var data = spawn.data;
            var go = new GameObject("Monster_" + data.id);
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var unit = go.AddComponent<Unit>();
            unit.attackInterval = data.attackInterval;
            unit.attackRange = data.attackRange * Mathf.Max(1f, spawn.sizeScale * 0.7f);
            unit.moveSpeed = data.moveSpeed;
            unit.isBoss = spawn.isBoss;
            unit.immortal = spawn.immortal;
            unit.immortalBreaks = 0;
            unit.motion = unit.attackRange >= 2f ? AttackMotion.Magic : AttackMotion.Melee;
            unit.attackRange = ScaledRange(unit.attackRange);
            unit.goldReward = spawn.gold;
            string label = spawn.isBoss ? "[보스] " + data.displayName : data.displayName;
            var art = ArtLibrary.Monster(data.id, data.placeholderArtId, out bool tintArt);
            unit.Setup(this, Team.Monster, label, data.color, data.size * spawn.sizeScale * UnitScale, true, art, tintArt);
            unit.maxHp = data.maxHp * spawn.hpScale;
            unit.attack = data.attack * spawn.attackScale;
            position += FeetLift(unit);
            unit.ResetForBattle(position);
            unit.Died += OnMonsterDied;
            unit.Damaged += (_, amount) => { if (IsRunning) DamageDealt += amount; };
            monsters.Add(unit);
        }

        void OnMonsterDied(Unit monster)
        {
            monsters.Remove(monster);
            game.AddGold(monster.goldReward);
            game.AddAccountExp(AccountLevel.MonsterExp(game.Save.bestStage, monster.isBoss));
            game.Quests.Report(QuestEvent.MonsterKill);
            if (monster.isBoss) game.Quests.Report(QuestEvent.BossKill);
            if (!IsRunning || monsters.Count > 0) return;

            WaveIndex++;
            if (WaveIndex >= Content.WaveCount)
            {
                IsRunning = false;
                StartCoroutine(EndBattle(true));
            }
            else
            {
                StartCoroutine(SpawnWave(0.5f));
            }
        }

        void OnHeroDied(Unit hero)
        {
            if (!IsRunning) return;
            foreach (var h in heroes)
            {
                if (h.IsAlive) return;
            }
            IsRunning = false;
            StartCoroutine(EndBattle(false));
        }

        IEnumerator EndBattle(bool victory)
        {
            BattleEnded?.Invoke(victory);
            yield return new WaitForSeconds(victory ? 1.0f : 2.0f);
            var content = Content;
            if (victory) content.OnCleared();
            else content.OnFailed();
        }

        /// <summary>살아 있는 적 (스킬 대상).</summary>
        public List<Unit> LiveEnemies(Unit self) => Alive(self.team == Team.Hero ? monsters : heroes);

        /// <summary>살아 있는 아군 (자기 포함).</summary>
        public List<Unit> LiveAllies(Unit self) => Alive(self.team == Team.Hero ? heroes : monsters);

        /// <summary>쓰러진 영웅 (부활 스킬).</summary>
        public List<Unit> FallenAllies(Unit self)
        {
            var list = new List<Unit>();
            if (self.team != Team.Hero) return list;
            foreach (var u in heroes) if (u != null && !u.IsAlive) list.Add(u);
            return list;
        }

        public bool HasFallenAlly(Unit self) => FallenAllies(self).Count > 0;

        static List<Unit> Alive(List<Unit> source)
        {
            var list = new List<Unit>();
            foreach (var u in source) if (u != null && u.IsAlive) list.Add(u);
            return list;
        }

        public Unit FindNearestEnemy(Unit self)
        {
            var list = self.team == Team.Hero ? monsters : heroes;
            Unit best = null;
            float bestDist = float.MaxValue;
            Vector2 pos = self.transform.position;
            foreach (var u in list)
            {
                if (u == null || !u.IsAlive) continue;
                float d = ((Vector2)u.transform.position - pos).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = u;
                }
            }
            return best;
        }

        /// <summary>체력 비율이 가장 낮은 다친 아군. 다친 아군이 없으면 null.</summary>
        public Unit FindHealTarget(Unit self)
        {
            var list = self.team == Team.Hero ? heroes : monsters;
            Unit best = null;
            float bestRatio = 0.95f;
            foreach (var u in list)
            {
                if (u == null || !u.IsAlive) continue;
                if (u.HpRatio < bestRatio)
                {
                    bestRatio = u.HpRatio;
                    best = u;
                }
            }
            return best;
        }
    }
}
