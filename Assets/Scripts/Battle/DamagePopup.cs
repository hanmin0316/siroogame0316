using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>머리 위로 떠오르다 사라지는 숫자.</summary>
    public class DamagePopup : MonoBehaviour
    {
        TextMesh text;
        float life;
        const float Duration = 0.8f;

        public static TextMesh CreateText(string value, int fontSize, Color color)
        {
            var go = new GameObject("Text");
            var tm = go.AddComponent<TextMesh>();
            tm.font = FontProvider.Title();
            tm.text = value;
            tm.fontSize = fontSize;
            tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = tm.font.material;
            mr.sortingOrder = 2000;
            return tm;
        }

        public static void Show(Vector3 position, string value, Color color)
        {
            var tm = CreateText(value, 48, color);
            tm.transform.position = position + new Vector3(Random.Range(-0.2f, 0.2f), 0f, 0f);
            var popup = tm.gameObject.AddComponent<DamagePopup>();
            popup.text = tm;
        }

        void Update()
        {
            life += Time.deltaTime;
            transform.position += Vector3.up * 1.2f * Time.deltaTime;
            var c = text.color;
            c.a = Mathf.Clamp01(1f - life / Duration);
            text.color = c;
            if (life >= Duration) Destroy(gameObject);
        }
    }
}
