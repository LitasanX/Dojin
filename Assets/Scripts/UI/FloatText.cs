using TMPro;
using UnityEngine;

namespace Dojin
{
    /// <summary>「+10」などを少し上に動かして消す。</summary>
    public class FloatText : MonoBehaviour
    {
        public TMP_Text label;
        public float duration = 1.6f;
        public float rise = 36f;

        float t;
        Vector2 start;
        Color color;
        RectTransform rt;

        public void Play(string text, Color c)
        {
            rt = (RectTransform)transform;
            label.text = text;
            color = c;
            label.color = c;
            start = rt.anchoredPosition;
            t = 0;
        }

        void Update()
        {
            t += Time.deltaTime;
            float p = t / duration;
            rt.anchoredPosition = start + new Vector2(0, rise * (1f - (1f - p) * (1f - p)));
            label.color = new Color(color.r, color.g, color.b, p < 0.7f ? 1f : 1f - (p - 0.7f) / 0.3f);
            if (p >= 1f) Destroy(gameObject);
        }
    }
}
