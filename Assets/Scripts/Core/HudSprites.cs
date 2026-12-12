using System;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 위쪽 HUD(프로필 · 골드 · 다이아 · 현재 필드)용 그림을 코드로 그려요. 이미지 파일이 필요 없어요.
    ///   Pill  : 금테 두른 크림색 알약 칸 (9-slice, 가로로 늘려 써요)
    ///   Coin  : 금화
    ///   Gem   : 깎은 다이아몬드
    ///   Ring  : 프로필 그림을 두르는 금테 (가운데 투명)
    ///   Fade  : 위는 진하고 아래로 갈수록 투명해지는 띠 (HUD 뒤 어둡게)
    /// 나중에 진짜 그림이 생기면 이 값을 돌려주는 곳만 Resources 그림으로 바꾸면 돼요.
    /// </summary>
    public static class HudSprites
    {
        public static readonly Color GoldLight = Theme.Hex(0xFFE08A);
        public static readonly Color GoldMid = Theme.Hex(0xF2B634);
        public static readonly Color GoldDark = Theme.Hex(0xB9771C);
        public static readonly Color Brown = Theme.Hex(0x6B4524);
        public static readonly Color CreamTop = Theme.Hex(0xFFFDF6);
        public static readonly Color CreamBottom = Theme.Hex(0xF6E7C8);

        static Sprite pill, coin, gem, ring, fade;

        public static Sprite Pill
        {
            get
            {
                if (pill == null) pill = BuildPill(136, 96);
                return pill;
            }
        }

        public static Sprite Coin
        {
            get
            {
                if (coin == null) coin = BuildCoin(160);
                return coin;
            }
        }

        public static Sprite Gem
        {
            get
            {
                if (gem == null) gem = BuildGem(160);
                return gem;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = BuildRing(200);
                return ring;
            }
        }

        public static Sprite Fade
        {
            get
            {
                if (fade == null) fade = BuildFade(8, 128);
                return fade;
            }
        }

        // ---------- 그리기 ----------

        /// <summary>안쪽으로 들어간 깊이(depth)에 따라 경계를 부드럽게 넘어가는 색 고르기.</summary>
        static Color Layer(Color under, Color over, float depth, float edge)
        {
            return Color.Lerp(under, over, Mathf.Clamp01(depth - edge + 0.5f));
        }

        static Sprite Make(int w, int h, Func<float, float, Color> shade, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = shade(x + 0.5f, y + 0.5f);
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>둥근 사각형의 부호 있는 거리 (안쪽이면 음수).</summary>
        static float RoundBox(float px, float py, float w, float h, float radius)
        {
            float qx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - radius);
            float qy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        /// <summary>금테 알약: 진한 외곽선 → 금색 띠(위가 밝게) → 갈색 가는 선 → 크림색 안쪽.</summary>
        static Sprite BuildPill(int w, int h)
        {
            float radius = h * 0.5f;
            return Make(w, h, (px, py) =>
            {
                float d = RoundBox(px, py, w, h, radius);
                float depth = -d;
                float v = py / h; // 0 아래 ~ 1 위
                Color band = Color.Lerp(GoldDark, GoldLight, v);
                Color inner = Color.Lerp(CreamBottom, CreamTop, v);
                Color c = Theme.Outline;
                c = Layer(c, band, depth, 3.5f);
                c = Layer(c, Brown, depth, 10f);
                c = Layer(c, inner, depth, 12f);
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            }, new Vector4(radius + 2, radius - 1, radius + 2, radius - 1));
        }

        /// <summary>금화: 진한 외곽선 → 진한 금 테두리 → 밝은 금 얼굴(왼쪽 위가 반짝) + 안쪽 홈 테.</summary>
        static Sprite BuildCoin(int size)
        {
            float c0 = size * 0.5f, r = size * 0.5f - 2f;
            return Make(size, size, (px, py) =>
            {
                float dx = px - c0, dy = py - c0;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float depth = r - dist;
                // 왼쪽 위에서 빛이 와요
                float light = Mathf.Clamp01(0.55f + (-dx + dy) / (size * 1.1f));
                Color face = Color.Lerp(GoldMid, GoldLight, light);
                Color rim = Color.Lerp(GoldDark, GoldMid, light);
                Color c = Theme.Outline;
                c = Layer(c, rim, depth, 5f);
                c = Layer(c, GoldDark, depth, 15f);
                c = Layer(c, face, depth, 17f);
                // 안쪽 홈 테 (얼굴 안의 가는 원)
                float groove = Mathf.Abs(depth - 28f);
                c = Color.Lerp(c, Color.Lerp(GoldDark, GoldMid, 0.4f), Mathf.Clamp01(2.2f - groove) * 0.85f);
                c.a = Mathf.Clamp01(depth + 0.5f);
                return c;
            }, Vector4.zero);
        }

        /// <summary>깎은 다이아몬드: 위 왕관 3면 + 아래 뾰족한 2면, 진한 외곽선.</summary>
        static Sprite BuildGem(int size)
        {
            // 볼록 다각형 꼭짓점 (가운데 0,0, -0.5~0.5), 시계 반대 방향
            var pts = new[]
            {
                new Vector2(-0.46f, 0.12f), new Vector2(0f, -0.47f), new Vector2(0.46f, 0.12f),
                new Vector2(0.25f, 0.38f), new Vector2(-0.25f, 0.38f),
            };
            Color light = Theme.Hex(0xE8FBFF), mid = Theme.Hex(0x8FE3FF), deep = Theme.Hex(0x3FA9E8), dark = Theme.Hex(0x2477C4);
            return Make(size, size, (px, py) =>
            {
                var p = new Vector2(px / size - 0.5f, py / size - 0.5f);
                float d = PolygonDistance(p, pts) * size;
                float depth = -d;
                Color face;
                float seam; // 면 사이 선까지 거리 (픽셀)
                if (p.y > 0.12f)
                {
                    // 왕관: 가운데가 제일 밝아요
                    face = p.x < -0.11f ? mid : p.x > 0.11f ? deep : light;
                    seam = Mathf.Min(Mathf.Abs(Mathf.Abs(p.x) - 0.11f), p.y - 0.12f) * size;
                }
                else
                {
                    // 아래: 맨 아래 꼭짓점에서 퍼지는 3면 (왼쪽 밝고 오른쪽 어둡게)
                    float k = (p.y + 0.47f) / 0.59f;           // 0 꼭짓점 ~ 1 허리
                    float xg = p.x / Mathf.Max(k, 0.001f);     // 허리 높이로 옮긴 x
                    face = xg < -0.16f ? mid : xg < 0.16f ? deep : dark;
                    seam = Mathf.Min(Mathf.Abs(Mathf.Abs(xg) - 0.16f) * k, 0.12f - p.y) * size;
                }
                Color c = Theme.Outline;
                c = Layer(c, face, depth, 5f);
                if (depth > 5f) c = Color.Lerp(c, Color.Lerp(face, Theme.Outline, 0.45f), Mathf.Clamp01(1.5f - seam) * 0.8f);
                // 반짝이 (왼쪽 위)
                float spark = (p - new Vector2(-0.12f, 0.27f)).magnitude * size;
                c = Color.Lerp(c, Color.white, Mathf.Clamp01(6f - spark) * 0.9f);
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            }, Vector4.zero);
        }

        /// <summary>볼록 다각형까지의 대략적인 거리 (안쪽이면 음수).</summary>
        static float PolygonDistance(Vector2 p, Vector2[] pts)
        {
            float best = float.MinValue;
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Length];
                var edge = (b - a).normalized;
                var normal = new Vector2(edge.y, -edge.x); // 시계 반대 방향 다각형의 바깥쪽
                best = Mathf.Max(best, Vector2.Dot(p - a, normal));
            }
            return best;
        }

        /// <summary>프로필 금테: 바깥 외곽선 → 금 띠 → 안쪽 외곽선, 가운데는 투명.</summary>
        static Sprite BuildRing(int size)
        {
            float c0 = size * 0.5f, outer = size * 0.5f - 2f, width = size * 0.085f;
            return Make(size, size, (px, py) =>
            {
                float dx = px - c0, dy = py - c0;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float depth = outer - dist;
                float light = Mathf.Clamp01(0.5f + dy / size);
                Color band = Color.Lerp(GoldDark, GoldLight, light);
                Color c = Theme.Outline;
                c = Layer(c, band, depth, 4f);
                c = Layer(c, Theme.Outline, depth, width + 4f);
                float alphaOut = Mathf.Clamp01(depth + 0.5f);
                float alphaIn = Mathf.Clamp01(width + 9f - depth + 0.5f);
                c.a = alphaOut * alphaIn;
                return c;
            }, Vector4.zero);
        }

        /// <summary>위쪽이 진하고 아래로 갈수록 투명 (Image.color 로 색을 정해요).</summary>
        static Sprite BuildFade(int w, int h)
        {
            return Make(w, h, (px, py) =>
            {
                float v = py / h; // 0 아래 ~ 1 위
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.35f)); // 위쪽 65% 는 진하게, 아래 35% 에서 사라져요
                return new Color(1f, 1f, 1f, a);
            }, Vector4.zero);
        }
    }
}
