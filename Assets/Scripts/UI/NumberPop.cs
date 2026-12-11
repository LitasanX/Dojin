using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 値の増減を数字で見せる（「+20」「-1」。2026-12-08、Litasan）。
    /// フォントは DelaSukoGothic、太いこげ茶の縁、増えたら赤・減ったら青。プレハブは使わず、Hud が置き場所（anchor）の子にプレイ中に作る。
    /// 見せ方（Style）：
    ///   Plain（パターン1）…数字だけがポンと拡大して出る
    ///   BubbleFade（パターン2A）…ふきだしが早めのフェードで出て、その上に数字がカットイン
    ///   BubbleDraw（パターン2B）…ふきだしの線を描き込むように引いてから塗りが入り、その上に数字がカットイン
    ///   BubbleMix（パターン2C）…増えたらふきだしが拡縮で、減ったら少し下へ動きながら短いフェードで出て、数字がカットイン。
    ///                            数字はふきだしに対して 5° 傾ける（増えたら右上がり、減ったら右下がり）。出きったら、増えたときだけふきだしごと斜めに揺れる（減ったときは揺らさない）
    ///   BubbleDrawMix（パターン2D）…2C の派生。ふきだしは増減どちらも 2B の描き込みで出し、あとは 2C と同じ（数字の傾き、ふきだしごと斜めに揺れる）
    /// 2C・2D は、数字が出きったあとに、ふきだしに同系色のドロップシャドウを付ける（キャラ・机の黄色い影が手本：右下へずらす、ぼかしなし、彩度と明るさは #EEDB15 と同じ。2026-12-08、Litasan。数字に付けたらうるさかったので、ふきだしへ）
    /// 数字の色はデザイン3（文字も縁も少し淡く。2026-12-08、Litasan）。
    /// ふきだしは、増えたらギザギザ（ピンク）、減ったら雲（水色）。絵は GameBalance の「数字の演出」（仮の絵は tools/make_num_bubbles.py）。
    /// 時間が止まっていても（通知を待つ間）進むよう、unscaled の時間で動かす。
    /// </summary>
    public class NumberPop : MonoBehaviour
    {
        public enum Style { Plain, BubbleFade, BubbleDraw, BubbleMix, BubbleDrawMix }

        public static readonly string[] StyleNames = { "1：数字だけ", "2A：ふきだし（フェード）", "2B：ふきだし（描き込み）", "2C：拡縮／フェード（傾き）", "2D：描き込み（傾き）" };

        /// <summary>ふきだしを描き込みで出す見せ方か（2B・2D）。</summary>
        bool Draws => style == Style.BubbleDraw || style == Style.BubbleDrawMix;
        /// <summary>数字を傾け、ふきだしごと斜めに揺らす見せ方か（2C・2D）。</summary>
        bool Tilts => style == Style.BubbleMix || style == Style.BubbleDrawMix;

        public static readonly Color UpColor = new Color32(0xE8, 0x2A, 0x4A, 255);
        public static readonly Color DownColor = new Color32(0x2A, 0x6A, 0xE0, 255);
        static readonly Color BaseOutline = new Color32(0x4A, 0x14, 0x10, 255); // ゲージの枠と同じこげ茶（白だとクリーム色の背景で見えなかった）
        /// <summary>デザイン3：文字も縁も白へ 35% 寄せて、少し淡くする（2026-12-08、Litasan）。</summary>
        const float Pale = 0.35f;
        static readonly Color OutlineColor = Color.Lerp(BaseOutline, Color.white, Pale);
        public static Color FaceColor(int value) => Color.Lerp(value > 0 ? UpColor : DownColor, Color.white, Pale);

        /// <summary>ドロップシャドウの色：数字の色と同じ色合いで、彩度・明るさはキャラの黄色い影（#EEDB15）と同じ。</summary>
        public static Color ShadowColor(int value)
        {
            Color.RGBToHSV(value > 0 ? UpColor : DownColor, out float h, out _, out _);
            Color.RGBToHSV(new Color32(0xEE, 0xDB, 0x15, 255), out _, out float s, out float v);
            return Color.HSVToRGB(h, s, v);
        }

        const float ShadowSlideTime = 0.08f; // 影が右下へずれて出る時間

        /// <summary>ふきだしの影のずらし量（px。DrawScene が GameBalance から入れる）。</summary>
        public static Vector2 ShadowOffset = new Vector2(12f, -4f);

        // パターン1
        const float PopTime = 0.18f;    // 0 → 1.25倍
        const float SettleTime = 0.12f; // 1.25 → 1倍
        // パターン2
        const float FadeInTime = 0.1f;  // 2A：ふきだしのフェード
        const float DrawTime = 0.375f;  // 2B：線を描き込む（0.3秒を 0.8倍速に。2026-12-08、Litasan）
        const float FillTime = 0.15f;   // 2B：塗りが入る（同じく 0.8倍速）
        const float CutInTime = 0.1f;   // 数字のカットイン（2倍 → 1倍）
        const float HitTime = 0.28f;    // 数字が出きった瞬間の拡縮＋横揺れ（2026-12-08、Litasan）
        const float HitScale = 0.18f;   // そのときにふくらむ割合
        const float HitShake = 7f;      // そのときの横揺れの幅（px）
        const float BubbleShift = 40f;  // ふきだしのときに右へずらす量
        // パターン2C
        const float MixPopTime = 0.12f;   // 増えた：ふきだしが 0 → 1.15倍
        const float MixSettleTime = 0.08f;// 増えた：1.15 → 1倍
        const float MixFadeTime = 0.12f;  // 減った：フェード（短く）
        const float MixDrop = 14f;        // 減った：上からこれだけ下へ動きながら出る（px）
        const float MixTilt = 5f;         // 数字の傾き（度）
        const float MixShake = 7f;        // 出きったときの揺れの幅（px）
        const float MixShakeAngle = 25f;  // 揺れの向き（横から何度傾けるか。増えたら右上、減ったら右下）
        // 共通
        const float HoldTime = 0.7f;
        const float FadeTime = 0.3f;

        /// <summary>テスト用：演出の速さ（撮影のときにゆっくりにする）。</summary>
        public static float TestSpeed = 1f;

        /// <summary>ふきだしの絵（Hud が GameBalance から渡す）。</summary>
        public struct Bubbles { public Sprite upFill, upLine, downFill, downLine, upShape, downShape; public float scale; }

        Style style;
        TMP_Text label;
        RectTransform labelRt;
        Image bubbleFill, bubbleLine;
        float t;
        Color color;
        float numberAt;   // 数字が出始める時刻
        float labelBaseX, shakeX, dropY;
        Vector2 shakeDir;
        bool up;
        Image bubbleShadow;
        Color shadowColor;
        RectTransform root;
        Vector2 rootBase;
        float fadeStart;  // 全体が消え始める時刻

        /// <summary>anchor の横（数字の左端を anchor + offset に合わせる）に出す。</summary>
        public static NumberPop Show(RectTransform anchor, int value, TMP_FontAsset font, float size, Vector2 offset, Style style, Bubbles bubbles)
        {
            var go = new GameObject("NumberPop", typeof(RectTransform));
            go.layer = anchor.gameObject.layer;
            var root = (RectTransform)go.transform;
            root.SetParent(anchor, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            root.anchoredPosition = offset;

            var pop = go.AddComponent<NumberPop>();
            pop.style = style;
            pop.up = value > 0;
            pop.root = root;
            pop.color = FaceColor(value);

            // 数字（横幅は文字に合わせ、左端を root に合わせる）
            var labelGo = new GameObject("Number", typeof(RectTransform));
            labelGo.layer = go.layer;
            var lrt = (RectTransform)labelGo.transform;
            lrt.SetParent(root, false);
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            if (font != null) { tmp.font = font; tmp.fontSharedMaterial = OutlineMaterial(font); }
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            tmp.text = (value > 0 ? "+" : "-") + Mathf.Abs(value);
            tmp.color = pop.color;
            var pref = tmp.GetPreferredValues(tmp.text);
            lrt.sizeDelta = new Vector2(pref.x + size * 0.2f, size * 1.4f);
            lrt.anchoredPosition = new Vector2(lrt.sizeDelta.x * 0.5f, 0);
            lrt.localScale = Vector3.zero;
            pop.label = tmp;
            pop.labelRt = lrt;
            pop.labelBaseX = lrt.anchoredPosition.x;

            if (style == Style.Plain)
            {
                pop.numberAt = 0;
                pop.fadeStart = PopTime + SettleTime + HoldTime;
                return pop;
            }

            // ふきだしのときは、ふきだしがゲージ・ハートに重ならないよう少し右へ
            root.anchoredPosition += new Vector2(BubbleShift, 0);
            pop.rootBase = root.anchoredPosition;
            // ふきだしは数字の真ん中に、数字より奥に置く
            Sprite fillSp = value > 0 ? bubbles.upFill : bubbles.downFill;
            Sprite lineSp = value > 0 ? bubbles.upLine : bubbles.downLine;
            float k = bubbles.scale > 0 ? bubbles.scale : 0.5f;
            pop.bubbleFill = MakeImage(root, "BubbleFill", fillSp, lrt.anchoredPosition, k);
            pop.bubbleLine = MakeImage(root, "BubbleLine", lineSp, lrt.anchoredPosition, k);
            pop.bubbleFill.transform.SetSiblingIndex(0);
            pop.bubbleLine.transform.SetSiblingIndex(1);
            if (pop.Draws)
            {
                // 線を、上から時計回りに描き込むように出す
                pop.bubbleLine.type = Image.Type.Filled;
                pop.bubbleLine.fillMethod = Image.FillMethod.Radial360;
                pop.bubbleLine.fillOrigin = (int)Image.Origin360.Top;
                pop.bubbleLine.fillClockwise = true;
                pop.bubbleLine.fillAmount = 0;
                pop.numberAt = DrawTime + FillTime * 0.5f;
            }
            else if (style == Style.BubbleMix) pop.numberAt = (pop.up ? MixPopTime : MixFadeTime) * 0.8f;
            else pop.numberAt = FadeInTime * 0.8f;
            if (pop.Tilts)
            {
                lrt.localRotation = Quaternion.Euler(0, 0, pop.up ? MixTilt : -MixTilt); // 増えたら右上がり、減ったら右下がり
            }
            pop.fadeStart = pop.numberAt + CutInTime + HitTime + HoldTime;
            if (pop.Tilts)
            {
                // ふきだしのドロップシャドウ：形だけの絵（白）に影の色を付けて、いちばん奥に置く
                Sprite shapeSp = value > 0 ? bubbles.upShape : bubbles.downShape;
                if (shapeSp != null)
                {
                    pop.shadowColor = ShadowColor(value);
                    pop.bubbleShadow = MakeImage(root, "BubbleShadow", shapeSp, lrt.anchoredPosition, k);
                    pop.bubbleShadow.transform.SetSiblingIndex(0);
                    pop.bubbleShadow.color = new Color(pop.shadowColor.r, pop.shadowColor.g, pop.shadowColor.b, 0f);
                }
            }
            bool startVisible = pop.Draws || (style == Style.BubbleMix && pop.up);
            SetAlpha(pop.bubbleFill, style == Style.BubbleMix && pop.up ? 1 : 0);
            SetAlpha(pop.bubbleLine, startVisible ? 1 : 0);
            if (style == Style.BubbleMix && pop.up) { pop.bubbleFill.transform.localScale = Vector3.zero; pop.bubbleLine.transform.localScale = Vector3.zero; }
            return pop;
        }

        static Image MakeImage(RectTransform parent, string name, Sprite sp, Vector2 pos, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            if (sp != null) rt.sizeDelta = sp.rect.size * scale;
            rt.anchoredPosition = pos;
            return img;
        }

        static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            var c = g.color; c.a = a; g.color = c;
        }

        const float OutlineWidth = 0.4f;
        static Material outlineMat;
        static TMP_FontAsset outlineFont;

        /// <summary>
        /// 縁つきのマテリアル（フォントのマテリアルの複製を1つだけ作って使い回す）。
        /// フォントのシェーダー（Mobile/Distance Field）は OUTLINE_ON を入れないと縁が出ないので、ここで入れる。フォントのファイルは変えない。
        /// </summary>
        static Material OutlineMaterial(TMP_FontAsset font)
        {
            if (outlineMat != null && outlineFont == font) return outlineMat;
            outlineFont = font;
            outlineMat = new Material(font.material) { name = font.material.name + " (NumberPop Outline)" };
            outlineMat.EnableKeyword("OUTLINE_ON");
            outlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
            outlineMat.SetColor(ShaderUtilities.ID_OutlineColor, OutlineColor);
            return outlineMat;
        }

        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * TestSpeed; // 重いフレームで一気に進まないように

            // ふきだし
            if (style == Style.BubbleFade)
            {
                float a = Mathf.Clamp01(t / FadeInTime);
                SetAlpha(bubbleFill, a);
                SetAlpha(bubbleLine, a);
            }
            else if (Draws)
            {
                bubbleLine.fillAmount = EaseOut(Mathf.Clamp01(t / DrawTime));
                SetAlpha(bubbleFill, Mathf.Clamp01((t - DrawTime * 0.85f) / FillTime));
            }
            else if (style == Style.BubbleMix && t < fadeStart)
            {
                if (up)
                {
                    // ポンと拡大して出る
                    float bs = t < MixPopTime ? 1.15f * EaseOut(t / MixPopTime) : t < MixPopTime + MixSettleTime ? Mathf.Lerp(1.15f, 1f, (t - MixPopTime) / MixSettleTime) : 1f;
                    bubbleFill.transform.localScale = bubbleLine.transform.localScale = Vector3.one * bs;
                }
                else
                {
                    // 少し上から下へ動きながら、短くフェードして出る
                    float u = Mathf.Clamp01(t / MixFadeTime);
                    SetAlpha(bubbleFill, u);
                    SetAlpha(bubbleLine, u);
                    dropY = MixDrop * (1f - EaseOut(u));
                }
            }

            // 数字
            float n = t - numberAt;
            float s;
            if (n < 0) s = 0;
            else if (style == Style.Plain)
                s = n < PopTime ? 1.25f * EaseOut(n / PopTime) : n < PopTime + SettleTime ? Mathf.Lerp(1.25f, 1f, (n - PopTime) / SettleTime) : 1f;
            else if (n < CutInTime)
                s = Mathf.Lerp(2f, 1f, EaseOut(n / CutInTime)); // 大きく出て、すっと縮む
            else
            {
                // 出きった瞬間に、ポンとふくらんで揺れて止まる（2A・2B は数字だけ横に、2C はふきだしごと斜めに）
                float h = Mathf.Clamp01((n - CutInTime) / HitTime);
                s = 1f + HitScale * Mathf.Sin(h * Mathf.PI) * (1f - h);
                float wave = Mathf.Sin(h * Mathf.PI * 2f * 2.5f) * (1f - h);
                if (Tilts)
                {
                    // 減ったときは揺らさない（ふくらむだけ。2026-12-08、Litasan）
                    float a = (up ? MixShakeAngle : -MixShakeAngle) * Mathf.Deg2Rad;
                    shakeDir = up ? new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (MixShake * wave) : Vector2.zero;
                }
                else shakeX = HitShake * wave;
            }
            labelRt.localScale = Vector3.one * s;
            labelRt.anchoredPosition = new Vector2(labelBaseX + shakeX, 0);
            if (Tilts) root.anchoredPosition = rootBase + shakeDir + new Vector2(0, dropY);
            if (bubbleShadow != null)
            {
                // 数字が出きったら、ふきだしの影が右下へすっとずれて出る。大きさはふきだしに合わせる
                float sh = n < CutInTime ? 0f : EaseOut(Mathf.Clamp01((n - CutInTime) / ShadowSlideTime));
                var fillRt = (RectTransform)bubbleFill.transform;
                bubbleShadow.transform.localScale = fillRt.localScale;
                ((RectTransform)bubbleShadow.transform).anchoredPosition = fillRt.anchoredPosition + ShadowOffset * sh;
                float fadeS = Mathf.Clamp01(t < fadeStart ? 1f : 1f - (t - fadeStart) / FadeTime);
                bubbleShadow.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, (n < CutInTime ? 0f : 1f) * fadeS);
            }
            float numberAlpha = style == Style.Plain || n >= CutInTime ? 1f : Mathf.Clamp01(n / CutInTime);

            // 全体を消す
            float fade = Mathf.Clamp01(t < fadeStart ? 1f : 1f - (t - fadeStart) / FadeTime);
            label.color = new Color(color.r, color.g, color.b, numberAlpha * fade);
            if (t >= fadeStart)
            {
                SetAlpha(bubbleFill, fade);
                SetAlpha(bubbleLine, fade);
            }
            if (t >= fadeStart + FadeTime) Destroy(gameObject);
        }

        static float EaseOut(float x) => 1f - (1f - x) * (1f - x);
    }
}
