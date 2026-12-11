using System.Collections.Generic;
using IdleGacha.Content;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 전투 배경. 지금 하는 컨텐츠(사냥, 요일 던전, 주말 던전, 레이드)에 맞춰 배경 그림을 바꿔요.
    ///   사냥:      Resources/Art/Background/field.png
    ///   요일·주말 던전: Resources/Art/Background/{던전 id}.png  (예: exp_cave.png, gold_vault.png)
    ///   레이드:    Resources/Art/Background/{레이드 id}.png    (예: abyss_lord.png)
    /// 그림이 없으면 사냥 배경을 그대로 써요.
    /// 그림은 가로:세로 = 15:10.8 비율 장면을 1024x1024 로 늘려 저장해요 (화면에서 다시 원래 비율로 보여요).
    /// </summary>
    public class BattleBackground : MonoBehaviour
    {
        const string FieldId = "field";

        /// <summary>배경 그림 아래(무기 강화 영역을 닫으면 보이는 곳)에 이어 붙일 바닥 색. 그림 맨 아래 색과 맞췄어요.</summary>
        static readonly Dictionary<string, Color> FloorColors = new Dictionary<string, Color>
        {
            { FieldId, Theme.Hex(0x5DB35A) },
            { "exp_cave", Theme.Hex(0x2D3249) },
            { "steel_mine", Theme.Hex(0x42332C) },
            { "spirit_forest", Theme.Hex(0x34413F) },
            { "forge_ruins", Theme.Hex(0x5C2D21) },
            { "wisdom_tower", Theme.Hex(0x353846) },
            { "diamond_vault", Theme.Hex(0x514A5C) },
            { "gold_vault", Theme.Hex(0x6D4B25) },
            { "abyss_lord", Theme.Hex(0x1F1E2F) },
        };

        GameManager game;
        SpriteRenderer bg;
        SpriteRenderer floor;
        IBattleContent shownContent;
        string shownId;

        /// <summary>배경을 만들어요. 사냥 배경 그림이 없으면 false (예전처럼 단색 바닥을 써요).</summary>
        public bool Init(GameManager owner)
        {
            game = owner;
            var art = ArtLibrary.Background();
            if (art == null) return false;

            // 위쪽 바(약 y 7.4) 아래부터 아래 패널(약 y -3.0) 위까지 채워요. 가로는 넓은 화면도 덮도록 넉넉하게.
            bg = new GameObject("Background").AddComponent<SpriteRenderer>();
            bg.sortingOrder = -1000;
            bg.transform.SetParent(transform, false);
            bg.transform.position = new Vector3(0f, 2.2f, 0f);
            bg.transform.localScale = new Vector3(15f, 10.8f, 1f);

            // 무기 강화 영역을 닫으면 아래가 더 보여서, 배경 아래로 바닥을 이어 붙여요
            floor = new GameObject("FloorBelow").AddComponent<SpriteRenderer>();
            floor.sprite = SpriteFactory.Square;
            floor.sortingOrder = -1001;
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, -6.35f, 0f);
            floor.transform.localScale = new Vector3(15f, 6.5f, 1f);

            Show(FieldId);
            return true;
        }

        void LateUpdate()
        {
            if (bg == null || game == null || game.Battle == null) return;
            var content = game.Battle.Content;
            if (ReferenceEquals(content, shownContent)) return;
            shownContent = content;
            Show(IdFor(content));
        }

        string IdFor(IBattleContent content)
        {
            if (content is DailyDungeonContent daily && daily.Dungeon != null) return daily.Dungeon.id;
            if (content is WeekendDungeonContent weekend && weekend.Dungeon != null) return weekend.Dungeon.id;
            if (content is RaidContent && game.Config.raid != null) return game.Config.raid.id;
            return FieldId;
        }

        void Show(string id)
        {
            if (id == shownId) return;
            var art = ArtLibrary.Background(id);
            if (art == null)
            {
                id = FieldId;
                art = ArtLibrary.Background();
            }
            shownId = id;
            bg.sprite = art;
            floor.color = FloorColors.TryGetValue(id, out var c) ? c : FloorColors[FieldId];
        }
    }
}
