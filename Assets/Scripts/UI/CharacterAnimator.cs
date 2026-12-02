using UnityEngine;

namespace Dojin
{
    /// <summary>仮のキャラ（1枚絵）をコードで動かす。本番のアニメーション素材が来たら差し替える。</summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public enum Mode { Idle, Drawing, Happy, Tired }

        public Mode mode = Mode.Idle;
        Vector3 baseScale;
        Vector2 basePos;
        RectTransform rt;
        float t;

        void Awake()
        {
            rt = (RectTransform)transform;
            baseScale = rt.localScale;
            basePos = rt.anchoredPosition;
        }

        public void SetMode(Mode m) { mode = m; t = 0; }

        void Update()
        {
            t += Time.deltaTime;
            float sx = 1, sy = 1, rot = 0;
            Vector2 off = Vector2.zero;
            switch (mode)
            {
                case Mode.Idle:
                    sy = 1f + Mathf.Sin(t * 2f) * 0.01f;
                    break;
                case Mode.Drawing:
                    // カリカリ描いている小刻みな揺れ
                    off = new Vector2(Mathf.Sin(t * 37f) * 2.5f, Mathf.Abs(Mathf.Sin(t * 23f)) * 3f);
                    rot = Mathf.Sin(t * 11f) * 0.6f;
                    sy = 1f + Mathf.Sin(t * 3f) * 0.008f;
                    break;
                case Mode.Happy:
                    off = new Vector2(0, Mathf.Abs(Mathf.Sin(t * 6f)) * 18f);
                    break;
                case Mode.Tired:
                    sy = 1f - 0.03f + Mathf.Sin(t * 1.2f) * 0.01f;
                    sx = 1f + 0.01f;
                    rot = Mathf.Sin(t * 0.8f) * 1.5f;
                    break;
            }
            rt.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, 1);
            rt.anchoredPosition = basePos + off;
            rt.localRotation = Quaternion.Euler(0, 0, rot);
        }
    }
}
