using IdleGacha.Core;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>머리 위로 떠오르다 사라지는 숫자.</summary>
    public class DamagePopup : MonoBehaviour
    {
        TextMesh text;
        float life;
        float duration = 0.8f;
        bool crit;
        Vector3 baseScale = Vector3.one;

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

        /// <summary>치명타 숫자: 크고 노랗게, 톡 튀어나왔다가 천천히 사라져요.</summary>
        public static void ShowCrit(Vector3 position, string value)
        {
            var tm = CreateText("치명타!\n" + value, 72, new Color(1f, 0.82f, 0.2f));
            tm.transform.position = position + new Vector3(Random.Range(-0.15f, 0.15f), 0.2f, 0f);
            tm.GetComponent<MeshRenderer>().sortingOrder = 2001;
            // 진한 그림자 글자를 뒤에 하나 더 깔아서 테두리처럼
            var shadow = CreateText(tm.text, 72, new Color(0.17f, 0.11f, 0.18f, 1f));
            shadow.transform.SetParent(tm.transform, false);
            shadow.transform.localPosition = new Vector3(0.05f, -0.05f, 0f);
            var popup = tm.gameObject.AddComponent<DamagePopup>();
            popup.text = tm;
            popup.crit = true;
            popup.duration = 1.1f;
            popup.shadowText = shadow;
        }

        TextMesh shadowText;

        void Update()
        {
            life += Time.deltaTime;
            float k = Mathf.Clamp01(life / duration);
            if (crit)
            {
                // 처음 0.12초에 크게 튀어나왔다가 원래 크기로
                float pop = life < 0.12f ? Mathf.Lerp(0.4f, 1.5f, life / 0.12f) : Mathf.Lerp(1.5f, 1f, Mathf.Clamp01((life - 0.12f) / 0.15f));
                transform.localScale = baseScale * pop;
                transform.position += Vector3.up * 0.6f * Time.deltaTime;
            }
            else
            {
                transform.position += Vector3.up * 1.2f * Time.deltaTime;
            }
            float alpha = crit ? Mathf.Clamp01((1f - k) * 2.5f) : 1f - k;
            var c = text.color;
            c.a = alpha;
            text.color = c;
            if (shadowText != null)
            {
                var sc = shadowText.color;
                sc.a = alpha;
                shadowText.color = sc;
            }
            if (life >= duration) Destroy(gameObject);
        }
    }
}
