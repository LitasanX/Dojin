using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// UI の絵（とその子のパーツ全部）の形を1色で塗ったシルエットの影を、少しずらして後ろに出す。
    /// ②-1 のキャラの黄色い影・机の上のアイテムのオレンジの影（2026-12-03、外部制作者さんの依頼）。
    /// 置き方：影を付けたいもの（source）と同じ親の中で、source より上（奥）に置く。
    /// プレイを始めたときに source のパーツを複製して並べ、毎フレームの最後に位置・回転・大きさ・表示の状態を写す。
    /// パーツごとの影を1つのまとまりにしているので、髪の影が体の上に出ることはない。色は1色・不透明なので重なっても濃くならない。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class SilhouetteShadow : MonoBehaviour
    {
        [Tooltip("影を付けるもの。同じ親の中に置くこと")]
        public RectTransform source;
        [Tooltip("影の色（不透明の1色）")]
        public Color color = new Color32(0xEE, 0xDB, 0x15, 0xFF);
        [Tooltip("ずらす量（画面上の長さ。1920×1080 基準の px。右が +、上が +）")]
        public Vector2 offset = new Vector2(15f, -5f);
        [Tooltip("UI Silhouette のマテリアル（Assets/Shaders/UISilhouette.mat）")]
        public Material material;
        [Tooltip("影を付けないパーツの名前（その子も含めて付けない）")]
        public string[] excludeNames = new string[0];
        [Tooltip("これが押せなくなったら影を消す（なくてもよい）")]
        public Selectable hideWhenNotInteractable;

        struct Part { public RectTransform src, dst; public Image srcImage, dstImage; }

        readonly List<Part> parts = new List<Part>();
        RectTransform self;
        CanvasGroup group;

        void Awake()
        {
            self = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            if (source != null) Build();
        }

        void Build()
        {
            parts.Add(new Part { src = source, dst = self, srcImage = source.GetComponent<Image>(), dstImage = AddImage(self.gameObject, source.GetComponent<Image>()) });
            Mirror(source, self);
        }

        void Mirror(RectTransform src, RectTransform dst)
        {
            for (int i = 0; i < src.childCount; i++)
            {
                if (!(src.GetChild(i) is RectTransform c) || System.Array.IndexOf(excludeNames, c.name) >= 0) continue;
                var go = new GameObject(c.name, typeof(RectTransform));
                go.layer = c.gameObject.layer;
                var r = (RectTransform)go.transform;
                r.SetParent(dst, false);
                var srcImage = c.GetComponent<Image>();
                parts.Add(new Part { src = c, dst = r, srcImage = srcImage, dstImage = AddImage(go, srcImage) });
                Mirror(c, r);
            }
        }

        Image AddImage(GameObject go, Image from)
        {
            if (from == null) return null;
            var img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.material = material;
            img.type = from.type;
            img.preserveAspect = from.preserveAspect;
            img.useSpriteMesh = from.useSpriteMesh;
            return img;
        }

        void LateUpdate()
        {
            if (source == null) return;
            bool show = source.gameObject.activeInHierarchy && (hideWhenNotInteractable == null || hideWhenNotInteractable.interactable);
            group.alpha = show ? 1f : 0f;
            if (!show) return;

            foreach (var p in parts)
            {
                var s = p.src; var d = p.dst;
                if (d != self && d.gameObject.activeSelf != s.gameObject.activeSelf) d.gameObject.SetActive(s.gameObject.activeSelf);
                d.anchorMin = s.anchorMin;
                d.anchorMax = s.anchorMax;
                d.pivot = s.pivot;
                d.sizeDelta = s.sizeDelta;
                d.anchoredPosition = d == self ? s.anchoredPosition + offset : s.anchoredPosition;
                d.localRotation = s.localRotation;
                d.localScale = s.localScale;
                if (p.dstImage != null)
                {
                    p.dstImage.enabled = p.srcImage.enabled;
                    if (p.dstImage.sprite != p.srcImage.sprite) p.dstImage.sprite = p.srcImage.sprite;
                    var c = color;
                    c.a *= p.srcImage.color.a;
                    if (p.dstImage.color != c) p.dstImage.color = c;
                }
            }
        }
    }
}
