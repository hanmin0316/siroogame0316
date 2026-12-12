using System.Collections.Generic;
using IdleGacha.Content;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 전투 배경. 지금 하는 컨텐츠(사냥, 요일 던전, 주말 던전, 레이드)에 맞춰 배경 그림을 바꿔요.
    ///   사냥:      Resources/Art/Background/{챕터 배경 id}_{01~10}.png  (스테이지 전용, 예: ch02_moss_valley_03.png)
    ///              없으면 Resources/Art/Background/{챕터 배경 id}.png  (챕터 공용, 1챕터 field.png, 2챕터 ch02_moss_valley.png ...)
    ///              챕터 배경 그림이 아직 없으면 챕터에 적어 둔 대신 쓸 배경을 물들여 써요.
    ///   요일·주말 던전: Resources/Art/Background/{던전 id}.png  (예: exp_cave.png, gold_vault.png)
    ///   레이드:    Resources/Art/Background/{레이드 id}.png    (예: abyss_lord.png)
    /// 그림이 없으면 사냥 배경을 그대로 써요.
    /// 그림은 가로:세로 = 21.1:15.2 비율 장면을 1024x1024 로 늘려 저장해요 (화면에서 다시 원래 비율로 보여요).
    /// 위쪽 바 아래부터 아래 탭 위까지(강화 영역을 닫았을 때도) 꽉 채워요. 캐릭터가 서는 바닥은 y -2.5 ~ 0.4 쯤이에요.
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

        /// <summary>배경마다 떠다니는 빛 알갱이(반짝이·불씨·반딧불) 모양.</summary>
        struct MoteStyle
        {
            public Color colorA, colorB;  // 알갱이마다 둘 사이에서 골라요
            public int count;
            public Vector2 velocity;      // 초당 이동 (y 가 + 면 위로 떠올라요)
            public float wander;          // 옆으로 흔들리는 정도
            public float minSize, maxSize;
            public float twinkle;         // 깜빡이는 빠르기 (0 이면 은은하게)
            public float flicker;         // 배경 밝기가 일렁이는 정도 (불빛·횃불 느낌)

            public MoteStyle(Color a, Color b, int count, Vector2 velocity, float wander, float minSize, float maxSize, float twinkle, float flicker)
            {
                colorA = a; colorB = b; this.count = count; this.velocity = velocity; this.wander = wander;
                this.minSize = minSize; this.maxSize = maxSize; this.twinkle = twinkle; this.flicker = flicker;
            }
        }

        static readonly Dictionary<string, MoteStyle> MoteStyles = new Dictionary<string, MoteStyle>
        {
            // 사냥터: 꽃가루가 바람에 살랑
            { FieldId, new MoteStyle(new Color(1f, 1f, 0.9f), new Color(1f, 0.95f, 0.6f), 10, new Vector2(0.25f, 0.05f), 0.35f, 0.08f, 0.14f, 0f, 0f) },
            // 경험치 동굴: 하늘색·보라 수정 반짝이
            { "exp_cave", new MoteStyle(new Color(0.55f, 0.95f, 1f), new Color(0.85f, 0.6f, 1f), 22, new Vector2(0f, 0.18f), 0.25f, 0.1f, 0.22f, 2.5f, 0.03f) },
            // 강철 광산: 등불 빛을 받은 먼지가 천천히 내려앉음
            { "steel_mine", new MoteStyle(new Color(1f, 0.85f, 0.55f), new Color(1f, 0.7f, 0.35f), 18, new Vector2(0.05f, -0.12f), 0.3f, 0.06f, 0.13f, 0.8f, 0.05f) },
            // 영혼의 숲: 초록 반딧불이가 이리저리
            { "spirit_forest", new MoteStyle(new Color(0.6f, 1f, 0.6f), new Color(0.5f, 1f, 0.85f), 18, new Vector2(0f, 0.1f), 0.9f, 0.1f, 0.2f, 1.6f, 0.02f) },
            // 대장간 유적: 불씨가 빠르게 솟아오르고 용암 빛이 일렁
            { "forge_ruins", new MoteStyle(new Color(1f, 0.75f, 0.25f), new Color(1f, 0.4f, 0.12f), 26, new Vector2(0.1f, 0.9f), 0.45f, 0.06f, 0.14f, 3f, 0.08f) },
            // 지혜의 탑: 보라·파랑 마법 가루가 천천히 떠오름
            { "wisdom_tower", new MoteStyle(new Color(0.7f, 0.75f, 1f), new Color(0.9f, 0.6f, 1f), 20, new Vector2(0f, 0.25f), 0.4f, 0.08f, 0.18f, 2f, 0.03f) },
            // 수정 보물고: 여러 빛깔 보석 반짝임
            { "diamond_vault", new MoteStyle(new Color(0.6f, 0.95f, 1f), new Color(1f, 0.65f, 0.95f), 24, new Vector2(0f, 0.12f), 0.2f, 0.08f, 0.22f, 3.5f, 0.03f) },
            // 황금 금고: 금빛 반짝임
            { "gold_vault", new MoteStyle(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.75f, 0.25f), 24, new Vector2(0f, 0.15f), 0.2f, 0.08f, 0.2f, 3f, 0.05f) },
            // ---- 사냥 챕터 (보내 주신 챕터 그림 분위기에 맞춤) ----
            // 2 이끼 골짜기: 노란 반딧불이가 느릿느릿
            { "ch02_moss_valley", new MoteStyle(new Color(0.95f, 1f, 0.55f), new Color(0.7f, 1f, 0.5f), 22, new Vector2(0f, 0.08f), 0.9f, 0.08f, 0.18f, 1.8f, 0.02f) },
            // 3 푸른 지하호수: 물방울·하늘색 빛이 천천히 떠오름
            { "ch03_underground_lake", new MoteStyle(new Color(0.55f, 0.95f, 1f), new Color(0.4f, 0.7f, 1f), 22, new Vector2(0f, 0.2f), 0.3f, 0.08f, 0.2f, 2f, 0.03f) },
            // 4 증기 공장: 랜턴 빛 먼지와 수증기
            { "ch04_steam_factory", new MoteStyle(new Color(1f, 0.85f, 0.5f), new Color(0.9f, 0.9f, 0.9f), 20, new Vector2(0.05f, 0.3f), 0.4f, 0.08f, 0.24f, 0.6f, 0.05f) },
            // 5 모래바람 사막: 모래알이 옆으로 빠르게 날림
            { "ch05_desert", new MoteStyle(new Color(1f, 0.9f, 0.65f), new Color(0.95f, 0.8f, 0.5f), 30, new Vector2(1.6f, 0.05f), 0.5f, 0.04f, 0.1f, 0f, 0.02f) },
            // 6 눈꽃 설원: 눈이 펑펑 내림
            { "ch06_snowfield", new MoteStyle(new Color(1f, 1f, 1f), new Color(0.85f, 0.93f, 1f), 34, new Vector2(0.15f, -0.7f), 0.6f, 0.06f, 0.16f, 0f, 0f) },
            // 7 붉은 화산섬: 불씨가 빠르게 솟고 용암 빛이 일렁
            { "ch07_volcano", new MoteStyle(new Color(1f, 0.7f, 0.25f), new Color(1f, 0.35f, 0.1f), 28, new Vector2(0.1f, 1f), 0.45f, 0.06f, 0.14f, 3f, 0.09f) },
            // 8 보랏빛 묘지: 보라·하늘색 영혼 불빛이 떠다님
            { "ch08_graveyard", new MoteStyle(new Color(0.75f, 0.6f, 1f), new Color(0.6f, 0.9f, 1f), 18, new Vector2(0f, 0.15f), 0.7f, 0.1f, 0.22f, 1.2f, 0.05f) },
            // 9 구름 왕국: 하얀 구름 조각이 바람에 흘러감
            { "ch09_cloud_kingdom", new MoteStyle(new Color(1f, 1f, 1f), new Color(0.9f, 0.97f, 1f), 14, new Vector2(0.5f, 0.02f), 0.3f, 0.2f, 0.4f, 0f, 0f) },
            // 10 그림자 마왕성: 붉은 불티와 보랏빛 기운
            { "ch10_demon_castle", new MoteStyle(new Color(1f, 0.35f, 0.3f), new Color(0.7f, 0.35f, 1f), 24, new Vector2(0f, 0.5f), 0.5f, 0.08f, 0.2f, 1.5f, 0.07f) },
            // 레이드 심연의 군주: 보랏빛 기운이 피어오르고 어둡게 맥동
            { "abyss_lord", new MoteStyle(new Color(0.75f, 0.4f, 1f), new Color(0.45f, 0.25f, 0.9f), 24, new Vector2(0f, 0.45f), 0.5f, 0.1f, 0.26f, 1.2f, 0.07f) },
        };

        // 화면에 보이는 전투 영역 (위쪽 바 아래 ~ 배경 그림 아래 끝)
        const float AreaLeft = -5.8f, AreaRight = 5.8f, AreaBottom = -7.4f, AreaTop = 7.4f;
        const float BgY = 0f;
        static readonly Vector3 BgScale = new Vector3(21.1f, 15.2f, 1f);

        class Mote
        {
            public SpriteRenderer sr;
            public Vector2 pos;
            public float size, phase, speedScale;
            public Color color;
        }

        readonly List<Mote> motes = new List<Mote>();
        MoteStyle style;
        static Sprite glow;

        GameManager game;
        Color tint = Color.white;
        SpriteRenderer bg;
        SpriteRenderer floor;
        SpriteRenderer ground, groundRim; // 사냥 챕터 배경 위에 까는 바닥 (캐릭터가 공중에 떠 보이지 않게)
        IBattleContent shownContent;
        string shownKey;

        /// <summary>배경을 만들어요. 사냥 배경 그림이 없으면 false (예전처럼 단색 바닥을 써요).</summary>
        public bool Init(GameManager owner)
        {
            game = owner;
            var art = ArtLibrary.Background();
            if (art == null) return false;

            // 위쪽 바(약 y 7.4) 아래부터 아래 탭(강화 영역을 닫으면 약 y -7.5) 위까지 채워요. 가로는 넓은 화면도 덮도록 넉넉하게.
            bg = new GameObject("Background").AddComponent<SpriteRenderer>();
            bg.sortingOrder = -1000;
            bg.transform.SetParent(transform, false);
            bg.transform.position = new Vector3(0f, BgY, 0f);
            bg.transform.localScale = BgScale;

            // 혹시 아주 긴 화면에서 배경 아래 끝이 보이면 빈칸 대신 바닥 색이 보이도록
            floor = new GameObject("FloorBelow").AddComponent<SpriteRenderer>();
            floor.sprite = SpriteFactory.Square;
            floor.sortingOrder = -1001;
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, -9.5f, 0f);
            floor.transform.localScale = new Vector3(25f, 4f, 1f);

            BuildGround();
            Show(FieldId, null, Color.white, null);
            return true;
        }

        void LateUpdate()
        {
            if (bg == null || game == null) return;
            if (game.Battle != null)
            {
                var content = game.Battle.Content;
                if (!ReferenceEquals(content, shownContent))
                {
                    shownContent = content;
                    ShowFor(content);
                }
            }
            Animate();
        }

        /// <summary>
        /// 배경을 살짝 움직여요. 2배속이어도 같은 빠르기로 움직이도록 실제 시간(unscaled)을 써요.
        ///  - 좌우로 천천히 흔들리고(카메라가 숨 쉬듯) 아주 조금 커졌다 작아져요. 그림이 넉넉해서 가장자리는 안 보여요.
        ///  - 배경마다 정한 만큼 밝기가 일렁여요 (횃불·용암 느낌).
        ///  - 빛 알갱이가 떠다녀요. 캐릭터보다 뒤에 그려서 가리지 않아요.
        /// </summary>
        void Animate()
        {
            float t = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            float sway = Mathf.Sin(t * 0.21f) * 0.35f + Mathf.Sin(t * 0.083f + 1.3f) * 0.2f;
            float breathe = 1.015f + Mathf.Sin(t * 0.37f) * 0.012f;
            bg.transform.position = new Vector3(sway, BgY + Mathf.Sin(t * 0.29f) * 0.05f, 0f);
            bg.transform.localScale = new Vector3(BgScale.x * breathe, BgScale.y * breathe, 1f);

            float light = 1f - style.flicker * (0.5f + 0.5f * (Mathf.PerlinNoise(t * 2.2f, 0.37f) * 0.7f + Mathf.Sin(t * 0.9f) * 0.3f));
            bg.color = new Color(light * tint.r, light * tint.g, light * tint.b, 1f);

            foreach (var m in motes)
            {
                m.pos += style.velocity * (m.speedScale * dt);
                float wx = (Mathf.PerlinNoise(m.phase, t * 0.35f) - 0.5f) * 2f * style.wander;
                float wy = (Mathf.PerlinNoise(t * 0.35f, m.phase) - 0.5f) * style.wander;
                m.pos += new Vector2(wx, wy) * dt;

                if (m.pos.y > AreaTop) m.pos = new Vector2(Random.Range(AreaLeft, AreaRight), AreaBottom);
                else if (m.pos.y < AreaBottom) m.pos = new Vector2(Random.Range(AreaLeft, AreaRight), AreaTop);
                if (m.pos.x > AreaRight) m.pos.x = AreaLeft;
                else if (m.pos.x < AreaLeft) m.pos.x = AreaRight;

                float alpha = style.twinkle > 0f
                    ? 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * style.twinkle * m.speedScale + m.phase), 2f)
                    : 0.75f;
                // 위쪽 바와 아래 끝 근처에서는 흐려져서 갑자기 나타나거나 사라지지 않게
                float edge = Mathf.Clamp01((m.pos.y - AreaBottom) / 1.2f) * Mathf.Clamp01((AreaTop - m.pos.y) / 1.2f);
                var c = m.color;
                c.a = alpha * edge * 0.85f;
                m.sr.color = c;
                m.sr.transform.position = new Vector3(m.pos.x, m.pos.y, 0f);
                m.sr.transform.localScale = Vector3.one * (m.size * (0.85f + 0.3f * alpha));
            }
        }

        void ResetMotes(string id)
        {
            style = MoteStyles.TryGetValue(id, out var st) ? st : MoteStyles[FieldId];
            if (glow == null) glow = BuildGlow(32);

            while (motes.Count < style.count)
            {
                var sr = new GameObject("Mote").AddComponent<SpriteRenderer>();
                sr.sprite = glow;
                sr.sortingOrder = -997; // 배경·바닥 위, 캐릭터(100 이상) 뒤
                sr.transform.SetParent(transform, false);
                motes.Add(new Mote { sr = sr });
            }
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                bool on = i < style.count;
                m.sr.gameObject.SetActive(on);
                if (!on) continue;
                m.pos = new Vector2(Random.Range(AreaLeft, AreaRight), Random.Range(AreaBottom, AreaTop));
                m.size = Random.Range(style.minSize, style.maxSize);
                m.phase = Random.Range(0f, 100f);
                m.speedScale = Random.Range(0.6f, 1.4f);
                m.color = Color.Lerp(style.colorA, style.colorB, Random.value);
            }
        }

        // 바닥: 캐릭터가 서는 곳(y 0.4 ~ -2.5) 바로 위 GroundEdge 에서 시작해 화면 아래까지 덮어요
        const float GroundEdge = 1.0f, GroundBottom = -9.6f, GroundTop = 1.5f;

        /// <summary>사냥 챕터 배경용 바닥 (세로 그라데이션 한 장 + 윗가장자리 밝은 테두리).</summary>
        void BuildGround()
        {
            const int h = 256;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[2 * h];
            for (int y = 0; y < h; y++)
            {
                float wy = Mathf.Lerp(GroundBottom, GroundTop, (y + 0.5f) / h);
                float t = Mathf.Clamp01((GroundEdge + 0.15f - wy) / 0.35f);
                float a = 0.88f * t * t * (3f - 2f * t);                    // 윗가장자리에서 부드럽게 진해짐
                float shade = Mathf.Clamp(1f - (GroundEdge - wy) / 9f, 0.6f, 1f); // 아래로 갈수록 조금 어둡게
                byte v = (byte)(255 * shade);
                px[y * 2] = px[y * 2 + 1] = new Color32(v, v, v, (byte)(255 * a));
            }
            tex.SetPixels32(px);
            tex.Apply();
            ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
            ground.sprite = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0f), h, 0, SpriteMeshType.FullRect);
            ground.sortingOrder = -999;
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(0f, GroundBottom, 0f);
            ground.transform.localScale = new Vector3(25f * h / 2f, GroundTop - GroundBottom, 1f);

            var rimTex = new Texture2D(2, 32, TextureFormat.RGBA32, false);
            rimTex.wrapMode = TextureWrapMode.Clamp;
            var rp = new Color32[64];
            for (int y = 0; y < 32; y++)
            {
                float d = Mathf.Abs((y + 0.5f) / 32f - 0.5f) * 2f;
                byte a = (byte)(255 * Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
                rp[y * 2] = rp[y * 2 + 1] = new Color32(255, 255, 255, a);
            }
            rimTex.SetPixels32(rp);
            rimTex.Apply();
            groundRim = new GameObject("GroundRim").AddComponent<SpriteRenderer>();
            groundRim.sprite = Sprite.Create(rimTex, new Rect(0, 0, 2, 32), new Vector2(0.5f, 0.5f), 32, 0, SpriteMeshType.FullRect);
            groundRim.sortingOrder = -998;
            groundRim.transform.SetParent(transform, false);
            groundRim.transform.position = new Vector3(0f, GroundEdge - 0.05f, 0f);
            groundRim.transform.localScale = new Vector3(25f * 16f, 0.24f, 1f);

            ground.gameObject.SetActive(false);
            groundRim.gameObject.SetActive(false);
        }

        /// <summary>가운데가 밝고 가장자리로 부드럽게 사라지는 동그란 빛 (크기 1칸).</summary>
        static Sprite BuildGlow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float core = Mathf.Clamp01(1f - d * 2.2f);          // 또렷한 가운데
                float halo = Mathf.Pow(Mathf.Clamp01(1f - d), 2.5f); // 은은한 번짐
                float a = Mathf.Clamp01(core + halo * 0.6f);
                byte w = (byte)(255 * Mathf.Clamp01(0.75f + core));
                px[y * size + x] = new Color32(w, w, w, (byte)(255 * a));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
        }

        void ShowFor(IBattleContent content)
        {
            if (content is DailyDungeonContent daily && daily.Dungeon != null) { Show(daily.Dungeon.id, null, Color.white, null); return; }
            if (content is WeekendDungeonContent weekend && weekend.Dungeon != null) { Show(weekend.Dungeon.id, null, Color.white, null); return; }
            if (content is RaidContent && game.Config.raid != null) { Show(game.Config.raid.id, null, Color.white, null); return; }
            var stage = content as StageContent;
            var chapter = stage?.Chapter;
            if (chapter != null && !string.IsNullOrEmpty(chapter.backgroundId))
            {
                // 스테이지 전용 배경 ({챕터 배경 id}_01 ~ _10.png) 이 있으면 그걸, 없으면 챕터 배경을 써요
                string stageBg = chapter.backgroundId + "_" + (game.Config.stageTable.IndexInChapter(stage.Stage) + 1).ToString("00");
                if (ArtLibrary.Background(stageBg) != null)
                    Show(stageBg, null, Color.white, chapter.floorColor, chapter.backgroundId);
                else
                    Show(chapter.backgroundId, chapter.placeholderBackgroundId, chapter.placeholderTint, chapter.floorColor);
                return;
            }
            Show(FieldId, null, Color.white, null);
        }

        /// <summary>
        /// 배경 id 의 그림을 보여 줘요. 그림이 없으면 placeholderId 그림을 placeholderTint 로 물들여서,
        /// 그것도 없으면 사냥 기본 배경(field)을 써요. 빛 알갱이·바닥 색은 그림 id 에 맞춘 값이 없으면 대신 쓴 배경 것을 써요.
        /// </summary>
        void Show(string id, string placeholderId, Color placeholderTint, Color? floorOverride, string styleId = null)
        {
            string key = id + "|" + placeholderId + "|" + placeholderTint;
            if (key == shownKey) return;
            shownKey = key;

            string artId = id;
            Color useTint = Color.white;
            var art = ArtLibrary.Background(id);
            if (art == null && !string.IsNullOrEmpty(placeholderId))
            {
                art = ArtLibrary.Background(placeholderId);
                if (art != null) { artId = placeholderId; useTint = placeholderTint; }
            }
            if (art == null)
            {
                artId = FieldId;
                art = ArtLibrary.Background();
            }
            bg.sprite = art;
            tint = useTint;

            // 챕터 그림에서 오려 만든 사냥 배경은 바닥이 화면 아래 끝에 있어서, 캐릭터 발밑에 바닥을 깔아 줘요.
            // (사냥 기본 배경 field 와 던전·레이드 배경은 처음부터 바닥 높이에 맞춰 그려서 안 깔아요)
            bool groundOn = floorOverride.HasValue && artId != FieldId;
            ground.gameObject.SetActive(groundOn);
            groundRim.gameObject.SetActive(groundOn);
            if (groundOn)
            {
                var g = floorOverride.Value;
                ground.color = new Color(g.r, g.g, g.b, 1f);
                groundRim.color = new Color(Mathf.Lerp(g.r, 1f, 0.65f), Mathf.Lerp(g.g, 1f, 0.65f), Mathf.Lerp(g.b, 1f, 0.65f), 0.45f);
            }

            if (FloorColors.TryGetValue(id, out var c)) floor.color = c;
            else if (floorOverride.HasValue) floor.color = floorOverride.Value;
            else floor.color = FloorColors.TryGetValue(artId, out c) ? c : FloorColors[FieldId];

            if (MoteStyles.ContainsKey(id)) ResetMotes(id);
            else if (styleId != null && MoteStyles.ContainsKey(styleId)) ResetMotes(styleId);
            else if (styleId != null && placeholderId == null) ResetMotes(FieldId);
            else ResetMotes(artId);
        }
    }
}
