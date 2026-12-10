using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 캐릭터·몬스터·배경 그림을 Resources/Art 폴더에서 불러옵니다.
    /// 그림을 바꾸려면 같은 이름의 PNG 를 덮어쓰기만 하면 돼요. (코드 수정 필요 없음)
    ///   영웅:   Resources/Art/Heroes/{영웅 id}.png      (예: knight.png)  가로:세로 = 1:2 권장
    ///   몬스터: Resources/Art/Monsters/{몬스터 id}.png   (예: goblin.png)  정사각형 권장
    ///           그림이 없는 몬스터는 _generic.png 를 몬스터 색으로 물들여 써요.
    ///   배경:   Resources/Art/Background/field.png
    /// PNG 가로·세로는 256, 512, 1024 처럼 2의 거듭제곱으로 맞춰 주세요 (Unity 가 크기를 바꾸지 않도록).
    /// </summary>
    public static class ArtLibrary
    {
        /// <summary>영웅 그림 한 장(캔버스 전체)의 세로 길이, 크기 1 기준. 캐릭터는 그 안에서 약 1.7칸.</summary>
        public const float HeroCanvasHeight = 2.2f;
        /// <summary>몬스터 그림 한 장의 세로 길이, 크기 1 기준.</summary>
        public const float MonsterCanvasHeight = 1.5f;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Hero(string id)
        {
            return Load("Art/Heroes/" + id, HeroCanvasHeight);
        }

        /// <summary>몬스터 그림. 전용 그림이 없으면 공용 그림을 주고 tinted = true (몬스터 색으로 물들이기).</summary>
        public static Sprite Monster(string id, out bool tinted)
        {
            tinted = false;
            var sprite = Load("Art/Monsters/" + id, MonsterCanvasHeight);
            if (sprite != null) return sprite;
            sprite = Load("Art/Monsters/_generic", MonsterCanvasHeight);
            tinted = sprite != null;
            return sprite;
        }

        /// <summary>배경 그림 (가로·세로 1칸 크기로 만들어요. 쓰는 쪽에서 늘려요).</summary>
        public static Sprite Background()
        {
            return Load("Art/Background/field", 1f);
        }

        static Sprite Load(string path, float worldHeight)
        {
            if (cache.TryGetValue(path, out var cached)) return cached;
            Sprite sprite = null;
            var tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                    tex.height / worldHeight, 0, SpriteMeshType.FullRect);
                sprite.name = tex.name;
            }
            cache[path] = sprite;
            return sprite;
        }
    }
}
