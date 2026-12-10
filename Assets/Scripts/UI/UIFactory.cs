using IdleGacha.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>uGUI 요소를 코드로 만드는 도우미. (프리팹 없이 프로토타입을 돌리기 위해)</summary>
    public static class UIFactory
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float padding = 0f)
        {
            return Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(padding, padding), new Vector2(-padding, -padding));
        }

        public static Image Panel(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>
        /// 카드·팝업 창 패널. 코믹 팝 스타일: 굵은 검정 테두리 + 검정 그림자 + 망점 무늬.
        /// (이름은 예전 그대로 RoundPanel. 여기만 바꾸면 모든 창 모양이 함께 바뀌어요)
        /// </summary>
        public static Image RoundPanel(RectTransform rt, Color color)
        {
            var img = Panel(rt, color);
            img.sprite = SpriteFactory.ComicPanel;
            img.type = Image.Type.Sliced;
            Halftone(rt, 0.13f, 10f);
            return img;
        }

        /// <summary>망점 무늬를 위에 살짝 깔아요 (코믹 느낌). inset: 테두리 안쪽 여백.</summary>
        public static Image Halftone(RectTransform rt, float strength, float inset = 0f)
        {
            // 그림자가 오른쪽 아래 7 만큼 있어서 그만큼 더 비켜요
            var dots = Rect("Halftone", rt, Vector2.zero, Vector2.one, new Vector2(inset, inset + 7f), new Vector2(-inset - 7f, -inset));
            var img = dots.gameObject.AddComponent<Image>();
            img.sprite = SpriteFactory.Halftone;
            img.type = Image.Type.Tiled;
            img.color = new Color(0f, 0f, 0f, strength);
            img.raycastTarget = false;
            dots.SetAsFirstSibling();
            return img;
        }

        /// <summary>코믹 장식: 모서리에 노란 별 두 개 + 오른쪽 위 집중선.</summary>
        public static void ComicDecor(RectTransform rt)
        {
            StarAt(rt, new Vector2(0f, 1f), new Vector2(-6f, 6f), 54f, -12f);
            StarAt(rt, new Vector2(1f, 0f), new Vector2(-14f, 14f), 40f, 18f);
            // 집중선 3줄 (오른쪽 위로 뻗어 나가요)
            for (int i = 0; i < 3; i++)
            {
                var line = Rect("Burst" + i, rt, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                line.sizeDelta = new Vector2(9f, 46f - i * 8f);
                line.anchoredPosition = new Vector2(10f + i * 20f, 18f - i * 14f);
                line.localRotation = Quaternion.Euler(0f, 0f, -30f - i * 25f);
                var img = line.gameObject.AddComponent<Image>();
                img.color = Theme.Outline;
                img.raycastTarget = false;
            }
        }

        static void StarAt(RectTransform parent, Vector2 anchor, Vector2 offset, float size, float angle)
        {
            var s = Rect("Star", parent, anchor, anchor, Vector2.zero, Vector2.zero);
            s.sizeDelta = new Vector2(size, size);
            s.anchoredPosition = offset;
            s.localRotation = Quaternion.Euler(0f, 0f, angle);
            var img = s.gameObject.AddComponent<Image>();
            img.sprite = SpriteFactory.Star;
            img.color = Theme.StarYellow;
            img.raycastTarget = false;
        }

        /// <summary>아래 탭 버튼: 탭마다 다른 색, 살짝 기울어진 코믹 네모.</summary>
        public static Button TabButton(RectTransform rt, string label, int index, int fontSize, UnityAction onClick)
        {
            var button = CreateButton(rt, label, fontSize, Theme.TabColor(index), onClick, out _);
            rt.localRotation = Quaternion.Euler(0f, 0f, index % 2 == 0 ? 3f : -3f);
            return button;
        }

        /// <summary>외곽선 있는 동그라미 아이콘 (재화 표시 등).</summary>
        public static Image Icon(RectTransform rt, Color color)
        {
            var img = Panel(rt, color);
            img.sprite = SpriteFactory.OutlinedCircle;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>제목·버튼용 글자 (주아체).</summary>
        public static Text TitleLabel(RectTransform rt, string text, int fontSize, TextAnchor align, Color color)
        {
            var t = Label(rt, text, fontSize, align, color);
            t.font = FontProvider.Title();
            return t;
        }

        /// <summary>본문 글자 (고운돋움). 밝은 글자에는 진한 외곽선을 둘러서 어디서나 잘 보여요.</summary>
        public static Text Label(RectTransform rt, string text, int fontSize, TextAnchor align, Color color)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = FontProvider.Get();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (Theme.IsLight(color))
            {
                var outline = rt.gameObject.AddComponent<Outline>();
                outline.effectColor = Theme.Outline;
                outline.effectDistance = new Vector2(3f, -3f);
            }
            return t;
        }

        public static Button CreateButton(RectTransform rt, string label, int fontSize, Color color, UnityAction onClick, out Text labelText)
        {
            var img = Panel(rt, color);
            img.sprite = SpriteFactory.ComicButton;
            img.type = Image.Type.Sliced;
            Halftone(rt, 0.12f, 8f);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            // 아래 외곽선이 두꺼워서 글자를 살짝 위로 올려요
            labelText = TitleLabel(Rect("Label", rt, Vector2.zero, Vector2.one, new Vector2(8f, 12f), new Vector2(-14f, -6f)),
                label, fontSize, TextAnchor.MiddleCenter, Color.white);
            return button;
        }
    }
}
