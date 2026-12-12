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
    ///   배경:   Resources/Art/Background/{챕터 배경 id}_{01~10}.png  (사냥 스테이지 전용, 예: ch02_moss_valley_03.png)
    ///           Resources/Art/Background/{챕터 배경 id}.png  (사냥 챕터 공용, 예: field.png, ch02_moss_valley.png)
    ///           Resources/Art/Background/{던전·레이드 id}.png  (예: exp_cave.png, abyss_lord.png)
    ///   의상:   Resources/Art/Costumes/{영웅 id}/{의상 id}.png  (영웅 그림과 같은 256x512 캔버스)
    ///   아이콘: Resources/Art/Icons/{장비·스킬 id}.png        (정사각형, 128x128 권장)
    ///   초상화: Resources/Art/Portraits/{영웅 id}.png         (장비 창 가운데 큰 그림. 없으면 의상 그림을 써요)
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
            return Monster(id, null, out tinted);
        }

        /// <summary>
        /// 몬스터 그림. 전용 그림이 없으면 placeholderId 그림(비슷한 몬스터)을, 그것도 없으면 공용 그림을 주고
        /// tinted = true (몬스터 색으로 물들이기).
        /// </summary>
        public static Sprite Monster(string id, string placeholderId, out bool tinted)
        {
            tinted = false;
            var sprite = Load("Art/Monsters/" + id, MonsterCanvasHeight);
            if (sprite != null) return sprite;
            if (!string.IsNullOrEmpty(placeholderId))
            {
                sprite = Load("Art/Monsters/" + placeholderId, MonsterCanvasHeight);
                if (sprite != null)
                {
                    tinted = true;
                    return sprite;
                }
            }
            sprite = Load("Art/Monsters/_generic", MonsterCanvasHeight);
            tinted = sprite != null;
            return sprite;
        }

        /// <summary>배경 그림 (가로·세로 1칸 크기로 만들어요. 쓰는 쪽에서 늘려요).</summary>
        public static Sprite Background()
        {
            return Load("Art/Background/field", 1f);
        }

        /// <summary>던전·레이드 배경 그림 (id = 던전·레이드 id). 없으면 null.</summary>
        public static Sprite Background(string id)
        {
            return Load("Art/Background/" + id, 1f);
        }

        /// <summary>의상 그림. path 는 Art 폴더 아래 경로 (예: Costumes/knight/knight_01).</summary>
        public static Sprite Costume(string path)
        {
            return Load("Art/" + path, HeroCanvasHeight);
        }

        /// <summary>장비·스킬 아이콘. 없으면 null (쓰는 쪽에서 색 동그라미로 대신해요).</summary>
        public static Sprite Icon(string id)
        {
            return Load("Art/Icons/" + id, 1f);
        }

        /// <summary>장비 창에 크게 보여 줄 영웅 초상화 (일러스트). 없으면 null.</summary>
        public static Sprite Portrait(string heroId)
        {
            return Load("Art/Portraits/" + heroId, 1f);
        }

        static readonly Dictionary<Sprite, Sprite> thumbCache = new Dictionary<Sprite, Sprite>();

        /// <summary>
        /// 영웅/의상 그림(세로로 긴 캔버스)에서 캐릭터가 있는 아래쪽만 잘라낸 UI 용 그림.
        /// 캔버스 위쪽 빈 공간 때문에 캐릭터가 작아 보이지 않도록.
        /// </summary>
        public static Sprite Thumbnail(Sprite full)
        {
            if (full == null) return null;
            if (thumbCache.TryGetValue(full, out var cached)) return cached;
            var tex = full.texture;
            var rect = new Rect(0, tex.height * 0.08f, tex.width, tex.height * 0.82f);
            var sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = full.name + "_thumb";
            thumbCache[full] = sprite;
            return sprite;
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
