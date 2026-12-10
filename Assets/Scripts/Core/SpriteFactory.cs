using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>그림 에셋 없이 쓸 임시 도형 스프라이트(네모, 동그라미)를 코드로 만듭니다.</summary>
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
