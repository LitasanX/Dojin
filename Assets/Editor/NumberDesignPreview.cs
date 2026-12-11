using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin.EditorTools
{
    /// <summary>
    /// 数字のデザインの見本を並べて見せる（2026-12-08、Litasan に見せるため。プレイ中に使う）。
    /// 完成したふきだし（上がった・下がった）の上に、デザイン違いの数字を載せた静止画を、画面いっぱいの板に並べる。
    /// もう一度押すと消える。
    /// </summary>
    public static class NumberDesignPreview
    {
        static GameObject board;

        static readonly Color Brown = new Color32(0x4A, 0x14, 0x10, 255);
        static readonly Color Yellow = new Color32(0xFF, 0xD8, 0x3A, 255);

        [MenuItem("Dojin/Test/Number Design Preview")]
        public static void Toggle()
        {
            if (board != null) { Object.Destroy(board); board = null; return; }
            var b = GameFlow.Instance.balance;
            var font = b.numberFont;

            board = new GameObject("NumberDesignPreview", typeof(RectTransform));
            var canvas = board.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = board.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var bg = new GameObject("Bg", typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(board.transform, false);
            var bgRt = bg.rectTransform; bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            bg.color = new Color32(0xFF, 0xFA, 0xF0, 255);

            string[] names = { "0：今", "1：縁を黄色", "2：黄色＋黒の縁", "3：少し淡く", "4：グラデーション", "5：3＋文字を淡い黄色" };
            for (int i = 0; i < names.Length; i++)
            {
                float x = -800 + i * 320;
                Label(board.transform, names[i], new Vector2(x, 380), font);
                Cell(board.transform, new Vector2(x, 170), true, i, b, font);
                Cell(board.transform, new Vector2(x, -150), false, i, b, font);
            }
        }

        static void Cell(Transform parent, Vector2 pos, bool up, int design, GameBalance b, TMP_FontAsset font)
        {
            float k = b.numberBubbleScale * 1.15f; // 見やすいよう、ゲームより少し大きく
            Img(parent, up ? b.numberBubbleUpFill : b.numberBubbleDownFill, pos, k);
            Img(parent, up ? b.numberBubbleUpLine : b.numberBubbleDownLine, pos, k);

            var go = new GameObject("Number", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(360, 140);
            rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = b.numberSize * 1.15f;
            t.alignment = TextAlignmentOptions.Center;
            t.text = up ? "+20" : "-1";
            Color face = up ? NumberPop.UpColor : NumberPop.DownColor;

            var mat = new Material(font.material);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.4f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, Brown);
            switch (design)
            {
                case 1: // 縁を黄色
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, Yellow);
                    break;
                case 2: // 黄色の縁の外に、さらに黒の縁（外側の黒は Underlay を太らせて作る）
                    mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, Yellow);
                    mat.EnableKeyword("UNDERLAY_ON");
                    mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.08f, 0.05f, 0.05f, 1f));
                    mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 1f);
                    mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
                    mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                    mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                    break;
                case 3: // 文字も縁も少し淡く
                    face = Color.Lerp(face, Color.white, 0.35f);
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.Lerp(Brown, Color.white, 0.35f));
                    break;
                case 5: // 3 の派生：縁は 3 と同じ淡いこげ茶、文字だけ少し淡い黄色
                    face = Color.Lerp(Yellow, Color.white, 0.35f);
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.Lerp(Brown, Color.white, 0.35f));
                    break;
                case 4: // 同じ系統の色で上から下へグラデーション
                    t.enableVertexGradient = true;
                    var top = Color.Lerp(face, Color.white, 0.35f);
                    var bottom = Color.Lerp(face, Color.black, 0.25f);
                    t.colorGradient = new VertexGradient(top, top, bottom, bottom);
                    face = Color.white;
                    break;
            }
            t.fontSharedMaterial = mat;
            t.color = face;
        }

        static void Img(Transform parent, Sprite sp, Vector2 pos, float k)
        {
            var img = new GameObject("Bubble", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sp;
            img.rectTransform.sizeDelta = sp.rect.size * k;
            img.rectTransform.anchoredPosition = pos;
        }

        static void Label(Transform parent, string text, Vector2 pos, TMP_FontAsset font)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(310, 60);
            rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>();
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/MPlusA1_Body SDF.asset");
            t.font = body != null ? body : font;
            t.fontSize = 26;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color32(0x5A, 0x1E, 0x14, 255);
            t.text = text;
        }
    }
}
