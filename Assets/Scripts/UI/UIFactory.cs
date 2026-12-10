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
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static Button CreateButton(RectTransform rt, string label, int fontSize, Color color, UnityAction onClick, out Text labelText)
        {
            var img = Panel(rt, color);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            labelText = Label(Stretch("Label", rt, 8f), label, fontSize, TextAnchor.MiddleCenter, Color.white);
            return button;
        }
    }
}
