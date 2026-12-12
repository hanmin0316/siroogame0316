using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>코드로 만드는 도형 스프라이트: 네모, 동그라미, 외곽선 있는 둥근 패널·버튼·동그라미.</summary>
    public static class SpriteFactory
    {
        static Sprite square;
        static Sprite circle;

        public static Sprite Square
        {
            get
            {
                if (square == null) square = Build(false);
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = Build(true);
                return circle;
            }
        }

        static Sprite slash;

        /// <summary>초승달 모양 베기 자국 (흰색, 색은 SpriteRenderer.color 로).</summary>
        public static Sprite Slash
        {
            get
            {
                if (slash == null) slash = BuildSlash(128);
                return slash;
            }
        }

        static Sprite BuildSlash(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float c = size / 2f, r = size / 2f - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float outer = r - new Vector2(px - c, py - c).magnitude;
                    float inner = new Vector2(px - c - size * 0.16f, py - c + size * 0.08f).magnitude - r * 0.92f;
                    float a = Mathf.Clamp01(Mathf.Min(outer, inner) * 0.5f);
                    // 가운데가 진하고 끝으로 갈수록 옅게
                    a *= Mathf.Clamp01(1.2f - Mathf.Abs(py - c) / r);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite ring;
        static Sprite glow;
        static Sprite beam;

        /// <summary>속이 빈 고리 (스킬 충격파). 크기 1칸.</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = BuildRadial(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.11f));
                return ring;
            }
        }

        /// <summary>가운데가 밝고 가장자리로 부드럽게 사라지는 빛 (스킬 폭발·오라). 크기 1칸.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null) glow = BuildRadial(128, d => { float k = Mathf.Clamp01(1f - d); return k * k; });
                return glow;
            }
        }

        /// <summary>가로로 긴 빛줄기 (위아래 가장자리가 부드러워요). 크기 1칸.</summary>
        public static Sprite Beam
        {
            get
            {
                if (beam == null)
                {
                    const int w = 8, h = 64;
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    var px = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                    {
                        float d = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                        byte a = (byte)(Mathf.Clamp01(1f - d * d) * 255);
                        for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
                    }
                    tex.SetPixels32(px);
                    tex.Apply();
                    beam = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
                }
                return beam;
            }
        }

        /// <summary>가운데에서 거리(0~1)에 따라 투명도를 정하는 동그란 스프라이트.</summary>
        static Sprite BuildRadial(int size, System.Func<float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - c, y + 0.5f - c).magnitude / c;
                    float a = d >= 1f ? 0f : alpha(d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite comicPanel;
        static Sprite comicButton;
        static Sprite halftone;
        static Sprite star;

        /// <summary>코믹 팝 패널: 굵은 검정 테두리 + 오른쪽 아래 검정 그림자 (9-slice).</summary>
        public static Sprite ComicPanel
        {
            get
            {
                if (comicPanel == null) comicPanel = BuildComic(96, 8f, 7f, 7f);
                return comicPanel;
            }
        }

        /// <summary>코믹 팝 버튼: 패널보다 모서리가 조금 더 둥글어요.</summary>
        public static Sprite ComicButton
        {
            get
            {
                if (comicButton == null) comicButton = BuildComic(96, 12f, 6f, 6f);
                return comicButton;
            }
        }

        /// <summary>망점 무늬 타일 (Image.Type.Tiled 로 깔아요).</summary>
        public static Sprite Halftone
        {
            get
            {
                if (halftone == null) halftone = BuildHalftone(24, 3.6f);
                return halftone;
            }
        }

        /// <summary>검정 테두리 별 (Image.color 로 별 색을 정해요).</summary>
        public static Sprite Star
        {
            get
            {
                if (star == null) star = BuildStar(96);
                return star;
            }
        }

        static Sprite BuildComic(int size, float radius, float outline, float shadow)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color line = Theme.Outline;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    // 패널은 왼쪽 위, 그림자는 오른쪽 아래로 shadow 만큼 비켜서
                    float panel = RoundBox(px, py, 0f, shadow, size - shadow, size, radius);
                    float inner = RoundBox(px, py, outline, shadow + outline, size - shadow - outline, size - outline, radius - outline * 0.5f);
                    float drop = RoundBox(px, py, shadow, 0f, size, size - shadow, radius);
                    float aPanel = Mathf.Clamp01(0.5f - panel);
                    float aDrop = Mathf.Clamp01(0.5f - drop);
                    float fill = Mathf.Clamp01(0.5f - inner);
                    Color c = Color.Lerp(line, Color.white, fill);
                    // 패널 밖이면 그림자
                    c = Color.Lerp(line, c, aPanel);
                    c.a = Mathf.Max(aPanel, aDrop);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            float b = radius + outline + shadow + 2f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite BuildHalftone(int size, float dot)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color32[size * size];
            float h = size / 2f;
            // 엇갈린 격자: 가운데 하나 + 네 모서리에 1/4 씩
            Vector2[] centers = { new Vector2(h, h), new Vector2(0, 0), new Vector2(size, 0), new Vector2(0, size), new Vector2(size, size) };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float a = 0f;
                    foreach (var c in centers) a = Mathf.Max(a, Mathf.Clamp01(dot - Vector2.Distance(p, c) + 0.5f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static bool InStar(float x, float y, float cx, float cy, float outer, float inner)
        {
            // 5각 별 다각형 안에 있는지 (짝수-홀수 규칙)
            bool inside = false;
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                float ai = Mathf.PI / 2f + i * Mathf.PI / 5f, aj = Mathf.PI / 2f + j * Mathf.PI / 5f;
                float ri = i % 2 == 0 ? outer : inner, rj = j % 2 == 0 ? outer : inner;
                float xi = cx + Mathf.Cos(ai) * ri, yi = cy + Mathf.Sin(ai) * ri;
                float xj = cx + Mathf.Cos(aj) * rj, yj = cy + Mathf.Sin(aj) * rj;
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static Sprite BuildStar(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float c = size / 2f, outer = size * 0.48f, inner = outer * 0.45f;
            Color line = Theme.Outline;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 4x4 로 나눠 찍어 가장자리를 부드럽게
                    int edge = 0, fill = 0;
                    for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float px = x + (sx + 0.5f) / 4f, py = y + (sy + 0.5f) / 4f;
                        if (InStar(px, py, c, c, outer, inner)) edge++;
                        if (InStar(px, py, c, c - 1f, outer - 9f, inner - 4f)) fill++;
                    }
                    Color col = Color.Lerp(line, Color.white, fill / 16f);
                    col.a = edge / 16f;
                    pixels[y * size + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite roundedPanel;
        static Sprite roundedButton;
        static Sprite outlinedCircle;

        /// <summary>진한 외곽선이 있는 둥근 패널 (9-slice). Image.color 로 안쪽 색을 정해요.</summary>
        public static Sprite RoundedPanel
        {
            get
            {
                if (roundedPanel == null) roundedPanel = BuildRounded(96, 30f, 6f, 6f);
                return roundedPanel;
            }
        }

        /// <summary>둥근 버튼. 아래 외곽선이 두꺼워서 눌리는 버튼처럼 보여요.</summary>
        public static Sprite RoundedButton
        {
            get
            {
                if (roundedButton == null) roundedButton = BuildRounded(96, 30f, 6f, 14f);
                return roundedButton;
            }
        }

        /// <summary>외곽선 있는 동그라미 (재화 아이콘 등).</summary>
        public static Sprite OutlinedCircle
        {
            get
            {
                if (outlinedCircle == null) outlinedCircle = BuildOutlinedCircle(128, 9f);
                return outlinedCircle;
            }
        }

        static Sprite gear;

        /// <summary>톱니바퀴 (설정 버튼). 진한 외곽선 + 흰 안쪽(Image.color 로 색) + 가운데 구멍.</summary>
        public static Sprite Gear
        {
            get
            {
                if (gear == null) gear = BuildGear(160, 8, 9f);
                return gear;
            }
        }

        /// <summary>톱니바퀴 모양의 대략적인 거리 (안쪽이면 음수). teeth: 톱니 수.</summary>
        static float GearDistance(float dx, float dy, float size, int teeth)
        {
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float body = size * 0.36f;    // 톱니 뿌리 반지름
            float tip = size * 0.48f;     // 톱니 끝 반지름
            float hole = size * 0.15f;    // 가운데 구멍 반지름
            // 각도를 톱니 하나 단위로 접어서 (0 = 톱니 가운데) 톱니 폭 안이면 끝 반지름까지 올라가요
            float a = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) * teeth;
            float t = Mathf.Abs(a - Mathf.Round(a)) * 2f;         // 0 (톱니 가운데) ~ 1 (톱니 사이)
            float tooth = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.22f);
            float edge = Mathf.Lerp(body, tip, Mathf.Clamp01(tooth));
            float outer = r - edge;
            float inner = hole - r;
            return Mathf.Max(outer, inner);
        }

        static Sprite BuildGear(int size, int teeth, float outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color line = Theme.Outline;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
                    float d = GearDistance(dx, dy, size, teeth);
                    float a = Mathf.Clamp01(0.5f - d);
                    float fill = Mathf.Clamp01(0.5f - (d + outline));
                    Color c = Color.Lerp(line, Color.white, fill);
                    c.a = a;
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>둥근 사각형의 부호 있는 거리 (안쪽이면 음수).</summary>
        static float RoundBox(float px, float py, float xMin, float yMin, float xMax, float yMax, float radius)
        {
            float cx = (xMin + xMax) * 0.5f, cy = (yMin + yMax) * 0.5f;
            float qx = Mathf.Abs(px - cx) - ((xMax - xMin) * 0.5f - radius);
            float qy = Mathf.Abs(py - cy) - ((yMax - yMin) * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        static Sprite BuildRounded(int size, float radius, float outline, float bottomOutline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color line = Theme.Outline;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float outer = RoundBox(px, py, 0f, 0f, size, size, radius);
                    float inner = RoundBox(px, py, outline, bottomOutline, size - outline, size - outline, radius - outline);
                    float a = Mathf.Clamp01(0.5f - outer);
                    float fill = Mathf.Clamp01(0.5f - inner);
                    Color c = Color.Lerp(line, Color.white, fill);
                    c.a = a;
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            float b = radius + 4f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, Mathf.Max(b, bottomOutline + 4f), b, b));
        }

        static Sprite BuildOutlinedCircle(int size, float ring)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float r = size / 2f - 1f;
            Color line = Theme.Outline;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    float fill = Mathf.Clamp01(r - ring - d + 0.5f);
                    Color c = Color.Lerp(line, Color.white, fill);
                    c.a = a;
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Build(bool round)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    byte a = 255;
                    if (round)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        a = (byte)(Mathf.Clamp01(r - d) * 255);
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            // pixelsPerUnit = size 이므로 스프라이트 한 장 = 월드 1칸
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
