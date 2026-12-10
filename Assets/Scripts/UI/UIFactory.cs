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

        /// <summary>외곽선이 있는 둥근 패널 (카드, 팝업 창).</summary>
        public static Image RoundPanel(RectTransform rt, Color color)
        {
            var img = Panel(rt, color);
            img.sprite = SpriteFactory.RoundedPanel;
            img.type = Image.Type.Sliced;
            return img;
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
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return t;
        }

        public static Button CreateButton(RectTransform rt, string label, int fontSize, Color color, UnityAction onClick, out Text labelText)
        {
            var img = Panel(rt, color);
            img.sprite = SpriteFactory.RoundedButton;
            img.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            // 아래 외곽선이 두꺼워서 글자를 살짝 위로 올려요
            labelText = TitleLabel(Rect("Label", rt, Vector2.zero, Vector2.one, new Vector2(8f, 14f), new Vector2(-8f, -6f)),
                label, fontSize, TextAnchor.MiddleCenter, Color.white);
            return button;
        }
    }
}
