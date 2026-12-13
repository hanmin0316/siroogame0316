using System;
using System.Collections.Generic;
using IdleGacha.Data;

namespace IdleGacha.Core
{
    /// <summary>소환 한 번(1회 또는 10회)의 뽑기 결과. 아직 도감·다이아에는 반영하지 않은 상태예요.</summary>
    public class GachaRoll
    {
        public bool ok;
        public string error;                                   // ok 가 false 일 때 플레이어에게 보여 줄 말
        public List<GachaGrade> grades = new List<GachaGrade>();
        public List<string> itemIds = new List<string>();      // grades 와 같은 순서
        public int pityAfter;                                  // 뽑은 뒤 천장 카운트
        public long pullsAfter;                                // 뽑은 뒤 누적 소환 횟수
        public long diamondsAfter = -1;                        // 서버가 다이아를 뺀 뒤 잔액 (-1 이면 게임이 직접 빼요)
    }

    /// <summary>
    /// 확률을 굴리는 곳. GachaManager 는 여기서 받은 결과를 도감·다이아에 반영만 해요.
    ///   · <see cref="LocalGachaService"/>: 폰 안에서 굴려요 (서버 없음, 지금까지와 같아요).
    ///   · <see cref="UgsGachaService"/>: 서버(Cloud Code gacha-summon)에서 굴리고 천장·소환 기록을 서버에 남겨요.
    ///     한국 확률형 아이템 규정 대응: 결과와 천장 카운트를 서버가 정하고 기록해요.
    /// </summary>
    public interface IGachaService
    {
        /// <summary>서버에서 굴리는지 (응답을 기다려야 해요).</summary>
        bool IsServer { get; }

        void Roll(GachaTable table, int count, long pullsBefore, int pityBefore, Action<GachaRoll> done);
    }

    public class LocalGachaService : IGachaService
    {
        readonly Random random = new Random();

        public bool IsServer => false;

        public void Roll(GachaTable t, int count, long pullsBefore, int pityBefore, Action<GachaRoll> done)
        {
            int pity = pityBefore;
            var grades = t.rules.RollMany(count, pullsBefore, ref pity, random.NextDouble);
            var roll = new GachaRoll { ok = true, pityAfter = pity, pullsAfter = pullsBefore + count };
            foreach (var g in grades)
            {
                var pool = t.ItemsOf(g);
                roll.grades.Add(g);
                roll.itemIds.Add(pool.Count > 0 ? pool[random.Next(pool.Count)].id : "");
            }
            done?.Invoke(roll);
        }
    }
}
