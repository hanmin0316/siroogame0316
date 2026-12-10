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
