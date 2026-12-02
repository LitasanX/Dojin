using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// 背景 bg.png（1920x1200）を置く。16:9 では左上を (0,-30) に置き、上に30px・下に90pxはみ出す（UI_仕様共有.md）。
    /// 21:9 など横に広い画面では、左右に隙間が出ないよう全体を拡大する。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class BackgroundFit : MonoBehaviour
    {
        public Vector2 imageSize = new Vector2(1920, 1200);
        public float offsetY = -30f;

        void OnEnable() => Fit();
        void OnRectTransformDimensionsChange() => Fit();
        void Update() => Fit();

        void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            float scale = Mathf.Max(1f, parent.rect.width / imageSize.x, parent.rect.height / (imageSize.y + 2f * offsetY));
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = imageSize * scale;
            rt.anchoredPosition = new Vector2(0, offsetY * scale);
        }
    }
}
