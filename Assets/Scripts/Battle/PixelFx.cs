using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// pixelfx (https://github.com/patch-gg/pixelfx, MIT) 스프라이트 시트 이펙트를 한 번 재생해요.
    /// 시트는 Art_Source/PixelFx/export_pixelfx.mjs 로 뽑아서 Resources/Fx/PixelFx 에 있어요 (png + json).
    /// 기준점(px, py)은 pixelfx 의 origin = 캐릭터 발밑이에요. 그래서 at 에는 보통 발밑 자리를 넣어요.
    /// 시간은 게임 시간(배속 반영)으로 흘러요.
    /// </summary>
    public class PixelFx : MonoBehaviour
    {
        /// <summary>pixelfx 1픽셀 = 1/24 칸. pixelfx 기본 캐릭터(38px)가 우리 영웅 키와 비슷해져요.</summary>
        public const float PixelsPerUnit = 24f;

        /// <summary>바닥에 깔리는 이펙트(마법진 등): 캐릭터보다 뒤, 그림자보다 앞.</summary>
        public const int FloorOrder = 55;
        /// <summary>보통 이펙트: 캐릭터보다 앞 (다른 스킬 조각 1700 과 비슷한 자리).</summary>
        public const int FrontOrder = 1720;

        const float FadeTime = 0.2f;

        [Serializable]
        class Meta
        {
            public string id;
            public float fps = 20f;
            public bool loop;
            public int frames, w, h, cols;
            public float px, py;
        }

        class Sheet
        {
            public Meta meta;
            public Sprite[] frames;
            public float Duration => meta.frames / Mathf.Max(1f, meta.fps);
        }

        static readonly Dictionary<string, Sheet> cache = new Dictionary<string, Sheet>();

        static Sheet Load(string name)
        {
            if (cache.TryGetValue(name, out var cached)) return cached;
            Sheet sheet = null;
            var json = Resources.Load<TextAsset>("Fx/PixelFx/" + name);
            var tex = Resources.Load<Texture2D>("Fx/PixelFx/" + name);
            if (json != null && tex != null)
            {
                var m = JsonUtility.FromJson<Meta>(json.text);
                if (m != null && m.frames > 0 && m.w > 0 && m.h > 0 && m.cols > 0)
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    int rows = Mathf.CeilToInt(m.frames / (float)m.cols);
                    // 혹시 그림을 불러올 때 크기가 바뀌었어도 칸이 맞도록 비율로 계산해요
                    float sx = tex.width / (float)(m.cols * m.w), sy = tex.height / (float)(rows * m.h);
                    var pivot = new Vector2(m.px / m.w, (m.h - m.py) / m.h);
                    var frames = new Sprite[m.frames];
                    for (int i = 0; i < m.frames; i++)
                    {
                        int col = i % m.cols, row = i / m.cols;
                        var rect = new Rect(col * m.w * sx, tex.height - (row + 1) * m.h * sy, m.w * sx, m.h * sy);
                        frames[i] = Sprite.Create(tex, rect, pivot, PixelsPerUnit * sx, 0, SpriteMeshType.FullRect);
                        frames[i].name = name + "_" + i;
                    }
                    sheet = new Sheet { meta = m, frames = frames };
                }
            }
            if (sheet == null) Debug.LogWarning("[PixelFx] 시트를 못 찾았어요: " + name);
            cache[name] = sheet;
            return sheet;
        }

        /// <summary>이 이펙트 시트가 있는지.</summary>
        public static bool Exists(string name) => Load(name) != null;

        /// <summary>
        /// 이펙트를 at(기준점 = 발밑)에 재생해요.
        /// flip: 왼쪽을 보게 뒤집기. hold: 반복 이펙트를 몇 초 보여 줄지 (0이면 한 바퀴).
        /// follow: 이 대상을 따라다녀요 (보호막·후광).
        /// </summary>
        public static PixelFx Play(string name, Vector3 at, float scale = 1f, bool flip = false, float hold = 0f,
            int order = FrontOrder, Transform follow = null)
        {
            var sheet = Load(name);
            if (sheet == null) return null;
            var go = new GameObject("PixelFx_" + name);
            go.transform.position = at;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var fx = go.AddComponent<PixelFx>();
            fx.sheet = sheet;
            fx.sr = go.AddComponent<SpriteRenderer>();
            fx.sr.sprite = sheet.frames[0];
            fx.sr.flipX = flip;
            fx.sr.sortingOrder = order;
            fx.follow = follow;
            if (follow != null) fx.followOffset = at - follow.position;
            fx.length = sheet.meta.loop ? (hold > 0f ? hold : sheet.Duration) : sheet.Duration;
            return fx;
        }

        Sheet sheet;
        SpriteRenderer sr;
        Transform follow;
        Vector3 followOffset;
        float t, length;

        void Update()
        {
            if (sheet == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            if (t >= length) { Destroy(gameObject); return; }
            if (follow != null) transform.position = follow.position + followOffset;

            var m = sheet.meta;
            int f = Mathf.FloorToInt(t * m.fps);
            f = m.loop ? f % m.frames : Mathf.Min(f, m.frames - 1);
            sr.sprite = sheet.frames[f];

            // 끝에서 살짝 흐려지며 사라져요 (길이를 잘라 낸 이펙트도 뚝 끊기지 않게)
            float a = Mathf.Clamp01((length - t) / FadeTime);
            if (m.loop) a *= Mathf.Clamp01(t / 0.12f);
            var c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}
