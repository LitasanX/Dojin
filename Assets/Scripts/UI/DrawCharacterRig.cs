using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// ②-1 のキャラ（外部素材 chara_baked_x035.psb のパーツ）を動かす。机（モニター込み）・椅子・足・影・左腕は動かさない。
    /// 動き方は 外部素材/261202/01_インゲーム/キャラ/キャラ_仕様共有.md に合わせる。
    /// </summary>
    public class DrawCharacterRig : MonoBehaviour
    {
        public enum Mode { Idle, Drawing, Tired, Hot }

        [Header("動かすパーツ")]
        public RectTransform head;       // face・目・口・眉・前髪・fx_gloom のまとまり（首で回る）
        public RectTransform body;       // 呼吸
        public RectTransform rightHand;  // arm_R：描く
        public RectTransform ahoge;      // hair_ahoge（頭の子）
        public RectTransform braidL, braidR;
        public RectTransform sideL, sideR;   // hair_front_L / R（頭の子）
        public RectTransform hairCenter;     // hair_front_C（頭の子）
        [Tooltip("hair_highlight。前髪の房より手前に出すため頭の直下に置き、hair_front_C と同じ角度で回す（Pivot は hair_front_C の回転の中心）")]
        public RectTransform hairHighlight;
        public RectTransform brow;           // brow_panic（頭の子）
        public RectTransform fxSweat;        // fx_extra：焦っているときに出して、ぴくぴく
        [Header("表情（どれか1つだけ表示）")]
        public GameObject eyeOpen, eyeHalf, eyeClosed;
        public GameObject mouthClosed, mouthHalf, mouthAseri;
        public GameObject fxGloom;           // やる気が低いとき

        public Mode mode = Mode.Idle;
        [Tooltip("表情を決めるやる気（DrawScene が毎フレーム入れる）")]
        public int motivation = 70;
        [Tooltip("締切が近い（DrawScene が入れる）。汗を出す")]
        public bool deadlineNear;

        struct Base { public Vector2 pos; public Quaternion rot; public Vector3 scale; }
        Base bHead, bBody, bHand, bAhoge, bBraidL, bBraidR, bSideL, bSideR, bHairC, bHairHl, bBrow, bSweat;
        float t, nextBlink, blinkT = -1;

        void Awake()
        {
            bHead = Of(head); bBody = Of(body); bHand = Of(rightHand); bAhoge = Of(ahoge);
            bBraidL = Of(braidL); bBraidR = Of(braidR); bSideL = Of(sideL); bSideR = Of(sideR);
            bHairC = Of(hairCenter); bHairHl = Of(hairHighlight); bBrow = Of(brow); bSweat = Of(fxSweat);
            nextBlink = Random.Range(1.5f, 3.5f);
        }

        static Base Of(RectTransform r) => r == null ? default : new Base { pos = r.anchoredPosition, rot = r.localRotation, scale = r.localScale };

        public void SetMode(Mode m) { mode = m; }

        void Update()
        {
            t += Time.deltaTime;
            bool drawing = mode == Mode.Drawing || mode == Mode.Hot;
            float speed = mode == Mode.Hot ? 2f : 1f; // エナドリ後は2倍速

            // 体：呼吸
            float breath = Mathf.Sin(t * 2.2f);
            Set(body, bBody, Vector2.zero, 0, 1f, 1f + breath * 0.008f);

            // 頭：描いているときは小さくうなずく。疲れているとうつむく
            float headRot = drawing ? Mathf.Sin(t * 3.1f * speed) * 1.2f : Mathf.Sin(t * 1.3f) * 0.8f;
            float headY = breath * 1.5f + (drawing ? Mathf.Abs(Mathf.Sin(t * 6.2f * speed)) * -2f : 0f);
            if (mode == Mode.Tired) { headRot = -4f + Mathf.Sin(t * 0.9f) * 1f; headY -= 6f; }
            Set(head, bHead, new Vector2(0, headY), headRot);

            // 揺れもの：頭の動きに少し遅れてついてくる
            Vector2 follow = new Vector2(0, headY);
            float braidSpeed = 2.4f * (drawing ? 1.3f : 1f) * speed;
            Set(braidL, bBraidL, follow, Mathf.Sin(t * braidSpeed + 0.5f) * 7f);
            Set(braidR, bBraidR, follow, Mathf.Sin(t * braidSpeed) * 7f);
            float side = drawing ? 2.2f : 1.5f;
            Set(sideL, bSideL, Vector2.zero, Mathf.Sin(t * side * 1.3f + 1.1f) * 2.5f);
            Set(sideR, bSideR, Vector2.zero, Mathf.Sin(t * side * 1.3f) * 2.5f);
            float hairC = Mathf.Sin(t * 1.7f + 0.4f) * 0.6f;
            Set(hairCenter, bHairC, Vector2.zero, hairC);
            Set(hairHighlight, bHairHl, Vector2.zero, hairC);
            Set(ahoge, bAhoge, Vector2.zero, Mathf.Sin(t * (drawing ? 7f : 3f)) * (mode == Mode.Hot ? 12f : 6f));

            // 眉：焦っているときは少し上下
            bool panic = mode == Mode.Hot || mode == Mode.Tired || deadlineNear;
            Set(brow, bBrow, new Vector2(0, panic ? Mathf.Abs(Mathf.Sin(t * 5f)) * 2f : 0f), 0);

            // 右腕：カリカリ
            if (drawing)
            {
                float s = t * 22f * speed;
                var off = new Vector2(Mathf.Sin(s) * 4f + Mathf.Sin(s * 0.37f) * 5f, Mathf.Sin(s * 1.9f) * 2.5f);
                Set(rightHand, bHand, off, Mathf.Sin(s * 0.8f) * 3f);
            }
            else Set(rightHand, bHand, new Vector2(0, breath * 1f), 0);

            // 汗：焦っているときに出して、ぴくぴく
            if (fxSweat != null)
            {
                bool sweat = mode == Mode.Hot || deadlineNear;
                fxSweat.gameObject.SetActive(sweat);
                if (sweat)
                {
                    float twitch = Mathf.Repeat(t, 0.6f) < 0.1f ? 3f : 0f;
                    Set(fxSweat, bSweat, follow + new Vector2(twitch, twitch), 0);
                }
            }

            UpdateFace();
        }

        void UpdateFace()
        {
            // まばたき（半目 → 閉じ → 半目）を数秒おきにランダムで
            int eye; // 0 開き 1 半目 2 閉じ
            int baseEye = mode == Mode.Tired || motivation < 25 ? 1 : 0;
            if (blinkT < 0 && t >= nextBlink) blinkT = 0;
            if (blinkT >= 0)
            {
                blinkT += Time.deltaTime;
                eye = blinkT < 0.05f ? 1 : blinkT < 0.12f ? 2 : blinkT < 0.17f ? 1 : baseEye;
                if (blinkT >= 0.17f) { blinkT = -1; nextBlink = t + Random.Range(2f, 4.5f); }
            }
            else eye = baseEye;
            eyeOpen.SetActive(eye == 0);
            eyeHalf.SetActive(eye == 1);
            eyeClosed.SetActive(eye == 2);

            // 口：やる気が高いと集中（閉じ）、ふつうは半開き、低い・疲れ・ブースト中は焦り
            int mouth = mode == Mode.Tired || mode == Mode.Hot || motivation < 25 ? 2 : motivation >= 60 ? 0 : 1;
            mouthClosed.SetActive(mouth == 0);
            mouthHalf.SetActive(mouth == 1);
            mouthAseri.SetActive(mouth == 2);

            // 落ち込み：やる気が低いとき
            if (fxGloom != null) fxGloom.SetActive(motivation < 25 || mode == Mode.Tired);
        }

        static void Set(RectTransform r, Base b, Vector2 off, float rotDeg, float sx = 1f, float sy = 1f)
        {
            if (r == null) return;
            r.anchoredPosition = b.pos + off;
            r.localRotation = b.rot * Quaternion.Euler(0, 0, rotDeg);
            r.localScale = new Vector3(b.scale.x * sx, b.scale.y * sy, b.scale.z);
        }
    }
}
