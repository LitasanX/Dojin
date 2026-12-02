using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 机の上のアイテム・スマホの選択肢のちょっとした動き。
    /// マウスを乗せると少し大きく揺れる、押すとぽよんと縮んで戻る、待機中はたまに小さく跳ねる（押せることを知らせる）。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ItemButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public float hoverScale = 1.05f;
        [Tooltip("待機中に跳ねる間隔（秒）。0 で跳ねない")]
        public float idleHopInterval = 3f;
        public float idleHopHeight = 8f;

        Button button;
        RectTransform rt;
        Vector2 basePos;
        Vector3 baseScale;
        bool hover;
        float pressT = -1, hopT = -1, nextHop, wobbleT;

        void Awake()
        {
            button = GetComponent<Button>();
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            baseScale = rt.localScale;
            nextHop = Random.Range(1f, idleHopInterval + 1f);
        }

        void OnDisable()
        {
            rt.anchoredPosition = basePos;
            rt.localScale = baseScale;
            rt.localRotation = Quaternion.identity;
            hover = false; pressT = -1; hopT = -1;
        }

        public void OnPointerEnter(PointerEventData e) { if (button.interactable) { hover = true; wobbleT = 0; } }
        public void OnPointerExit(PointerEventData e) => hover = false;
        public void OnPointerDown(PointerEventData e) { if (button.interactable) pressT = 0; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float s = 1f, y = 0f, rot = 0f;

            if (hover && button.interactable)
            {
                s = hoverScale;
                wobbleT += dt;
                rot = Mathf.Sin(wobbleT * 18f) * 4f * Mathf.Exp(-wobbleT * 4f); // 乗せた瞬間に軽く揺れる
            }

            if (pressT >= 0)
            {
                pressT += dt;
                // ぽよん：縮んで、少し行きすぎて戻る
                float p = pressT / 0.3f;
                s *= p < 0.3f ? Mathf.Lerp(1f, 0.88f, p / 0.3f) : 1f + Mathf.Sin((p - 0.3f) / 0.7f * Mathf.PI) * 0.06f * (1f - p);
                if (p >= 1f) pressT = -1;
            }

            if (idleHopInterval > 0 && button.interactable && !hover)
            {
                nextHop -= dt;
                if (nextHop <= 0 && hopT < 0) { hopT = 0; nextHop = idleHopInterval + Random.Range(-0.5f, 0.5f); }
            }
            if (hopT >= 0)
            {
                hopT += dt;
                float p = hopT / 0.35f;
                y = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI) * idleHopHeight;
                if (p >= 1f) hopT = -1;
            }

            rt.localScale = baseScale * s;
            rt.anchoredPosition = basePos + new Vector2(0, y);
            rt.localRotation = Quaternion.Euler(0, 0, rot);
        }
    }
}
