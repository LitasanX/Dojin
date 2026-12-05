using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin.EditorTools
{
    /// <summary>
    /// TempScreen プレハブの行動選択に「デバッグ」ボタンとデバッグの画面を足す（turn:2、2026-12-06。最初の一度だけ使う）。
    /// </summary>
    public static class DebugUISetup
    {
        const string PrefabPath = "Assets/Prefabs/TempScreen.prefab";
        static readonly Color Brown = new Color32(0x5A, 0x1E, 0x14, 255);

        [MenuItem("Dojin/Setup/Add Debug UI To TempScreen (once)")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var menu = root.GetComponentInChildren<ActionMenu>(true);
                var hud = root.GetComponentInChildren<Hud>(true);
                if (menu.debugPanel != null) { Debug.Log("[Setup] すでにある"); return; }
                var menuRt = (RectTransform)menu.transform;
                var protoButton = menuRt.Find("Btn_Rest").gameObject;
                var protoPanel = hud.transform.Find("HudPanel").gameObject;
                var font = menu.hintText.font;

                // 行動選択の右下にデバッグボタン
                menu.debugButton = CloneButton(protoButton, menuRt, "Btn_Debug", "デバッグ", P(1790, 1035), new Vector2(220, 60), 30);

                var dRt = Rect(menuRt, "Debug");
                dRt.anchorMin = Vector2.zero; dRt.anchorMax = Vector2.one;
                dRt.offsetMin = dRt.offsetMax = Vector2.zero;
                dRt.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.05f, 0.05f, 0.35f);
                var dp = dRt.gameObject.AddComponent<DebugPanel>();
                dp.hud = hud;

                var panelGo = Object.Instantiate(protoPanel, dRt);
                panelGo.name = "Panel";
                var panel = (RectTransform)panelGo.transform;
                panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
                panel.sizeDelta = new Vector2(880, 900);
                panel.anchoredPosition = P(1090, 540);
                panelGo.GetComponent<Image>().color = new Color(1f, 0.97f, 0.92f, 1f);

                var title = Txt(panel, "Title", font, 48, new Vector2(0, 400), new Vector2(600, 64), TextAlignmentOptions.Center);
                title.text = "デバッグ";
                title.fontStyle = FontStyles.Bold;

                var big = new Vector2(760, 64);
                dp.noMotivationToggle = CloneButton(protoButton, panel, "Toggle_NoMotivation", "", new Vector2(0, 315), big, 30);
                dp.motivationInput = Input(panel, font, "やる気（0〜100）", 235);
                dp.noStaminaToggle = CloneButton(protoButton, panel, "Toggle_NoStamina", "", new Vector2(0, 150), big, 30);
                dp.staminaInput = Input(panel, font, "体力（0〜10）", 70);
                dp.moneyInput = Input(panel, font, "所持金", -10);
                dp.forceEventToggle = CloneButton(protoButton, panel, "Toggle_ForceEvent", "", new Vector2(0, -95), big, 30);
                dp.eventDropdown = Dropdown(panel, font, -175);
                dp.oshiDropToggle = CloneButton(protoButton, panel, "Toggle_OshiDrop", "", new Vector2(0, -260), big, 30);
                var note = Txt(panel, "Note", font, 22, new Vector2(0, -330), new Vector2(760, 40), TextAlignmentOptions.Center);
                note.text = "数字は入れて Enter（または欄の外を押す）で変わる";
                dp.backButton = CloneButton(protoButton, panel, "Back", "もどる", new Vector2(0, -395), new Vector2(320, 70), 34);

                dRt.gameObject.SetActive(false);
                menu.debugPanel = dp;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[Setup] デバッグを足した");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static TMP_DefaultControls.Resources Res() => new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        /// <summary>左に名前、右に数字の欄。</summary>
        static TMP_InputField Input(RectTransform parent, TMP_FontAsset font, string label, float y)
        {
            Txt(parent, "Label_" + label, font, 30, new Vector2(-190, y), new Vector2(380, 56), TextAlignmentOptions.MidlineLeft).text = label;
            var go = TMP_DefaultControls.CreateInputField(Res());
            go.name = "Input_" + label;
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(320, 56);
            rt.anchoredPosition = new Vector2(220, y);
            var f = go.GetComponent<TMP_InputField>();
            f.contentType = TMP_InputField.ContentType.IntegerNumber;
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true)) { t.font = font; t.fontSize = 30; t.color = Brown; }
            f.placeholder.GetComponent<TMP_Text>().text = "";
            return f;
        }

        static TMP_Dropdown Dropdown(RectTransform parent, TMP_FontAsset font, float y)
        {
            Txt(parent, "Label_Event", font, 30, new Vector2(-260, y), new Vector2(240, 56), TextAlignmentOptions.MidlineLeft).text = "来る通知";
            var go = TMP_DefaultControls.CreateDropdown(Res());
            go.name = "Dropdown_Event";
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(520, 56);
            rt.anchoredPosition = new Vector2(120, y);
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true)) { t.font = font; t.fontSize = 26; t.color = Brown; }
            var template = (RectTransform)go.transform.Find("Template");
            template.sizeDelta = new Vector2(0, 300);
            var item = (RectTransform)template.Find("Viewport/Content/Item");
            item.sizeDelta = new Vector2(item.sizeDelta.x, 44);
            ((RectTransform)template.Find("Viewport/Content")).sizeDelta = new Vector2(0, 48);
            return go.GetComponent<TMP_Dropdown>();
        }

        static Button CloneButton(GameObject proto, Transform parent, string name, string label, Vector2 pos, Vector2 size, float fontSize)
        {
            var go = Object.Instantiate(proto, parent);
            go.name = name;
            var ab = go.GetComponent<ActionButton>();
            if (ab) Object.DestroyImmediate(ab);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var t = go.GetComponentInChildren<TMP_Text>();
            t.text = label;
            t.fontSize = fontSize;
            t.richText = true;
            return go.GetComponent<Button>();
        }

        /// <summary>1920x1080（左上が原点、下が +y）の中心座標を、中央アンカーからの位置に変える。</summary>
        static Vector2 P(float x, float y) => new Vector2(x - 960f, -(y - 540f));

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static TMP_Text Txt(Transform parent, string name, TMP_FontAsset font, float size, Vector2 pos, Vector2 box, TextAlignmentOptions align)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = box;
            rt.anchoredPosition = pos;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = Brown;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }
    }
}
