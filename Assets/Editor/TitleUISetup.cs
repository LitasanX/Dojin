using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin.EditorTools
{
    /// <summary>
    /// タイトル画面のプレハブ（Assets/Prefabs/TitleScreen.prefab）を仮素材で作り、Main シーンに置いて GameFlow につなぐ（turn:2、2026-12-06。最初の一度だけ使う）。
    /// 見た目は TempScreen の仮ボタン・仮パネル・背景を複製してそろえる。以後の配置の直しはプレハブで行う。
    /// </summary>
    public static class TitleUISetup
    {
        const string PrefabPath = "Assets/Prefabs/TitleScreen.prefab";
        static readonly Color Brown = new Color32(0x5A, 0x1E, 0x14, 255);

        [MenuItem("Dojin/Setup/Add Title Screen (once)")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) { Debug.Log("[Setup] すでにある"); return; }
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var canvas = flow.tempScreen.transform.parent;
            var temp = flow.tempScreen.transform;
            var protoButton = temp.Find("ActionMenu/Btn_Rest").gameObject;
            var protoPanel = temp.Find("HUD(仮)/HudPanel").gameObject;
            var protoBg = temp.Find("Background(仮)").gameObject;
            var font = flow.menu.hintText.font;

            var root = Rect(canvas, "TitleScreen");
            Stretch(root);
            root.SetSiblingIndex(flow.overlay.transform.GetSiblingIndex()); // Overlay の下、ほかの画面の上
            var bg = Object.Instantiate(protoBg, root);
            bg.name = "Background(仮)";
            Stretch((RectTransform)bg.transform);
            bg.GetComponent<Image>().raycastTarget = true; // うしろの画面を押せなくする

            var title = root.gameObject.AddComponent<TitleScreen>();
            var logo = Txt(root, "Logo(仮)", font, 96, new Vector2(0, 220), new Vector2(1600, 140), TextAlignmentOptions.Center);
            logo.text = "同人誌を完成させるゲーム";
            logo.fontStyle = FontStyles.Bold;
            Txt(root, "Sub(仮)", font, 36, new Vector2(0, 120), new Vector2(800, 60), TextAlignmentOptions.Center).text = "（仮題）";

            title.startButton = CloneButton(protoButton, root, "Btn_Start", "ゲームスタート", new Vector2(0, -80), new Vector2(480, 90));
            title.collectionButton = CloneButton(protoButton, root, "Btn_Collection", "コレクション", new Vector2(0, -190), new Vector2(480, 90));

            // ---- コレクションの一覧 ----
            var col = Rect(root, "Collection");
            Stretch(col);
            col.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.05f, 0.05f, 0.45f);
            var panelGo = Object.Instantiate(protoPanel, col);
            panelGo.name = "Panel";
            var panel = (RectTransform)panelGo.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(1600, 1000);
            panel.anchoredPosition = Vector2.zero;
            panelGo.GetComponent<Image>().color = new Color(1f, 0.97f, 0.92f, 1f);

            var cp = col.gameObject.AddComponent<CollectionPanel>();
            var head = Txt(panel, "Title", font, 52, new Vector2(0, 440), new Vector2(600, 70), TextAlignmentOptions.Center);
            head.text = "コレクション";
            head.fontStyle = FontStyles.Bold;
            cp.countText = Txt(panel, "Count", font, 36, new Vector2(620, 440), new Vector2(260, 60), TextAlignmentOptions.MidlineRight);
            Txt(panel, "Header_Items", font, 32, new Vector2(-640, 370), new Vector2(300, 50), TextAlignmentOptions.MidlineLeft).text = "アイテム";
            Txt(panel, "Header_Collection", font, 32, new Vector2(-640, 30), new Vector2(300, 50), TextAlignmentOptions.MidlineLeft).text = "コレクション";
            cp.itemCards = Cards(protoButton, panel, "Item", 9, 300);
            cp.collectionCards = Cards(protoButton, panel, "Collection", 9, -40);
            cp.hintText = Txt(panel, "Hint", font, 28, new Vector2(0, -335), new Vector2(1400, 90), TextAlignmentOptions.Center);
            cp.backButton = CloneButton(protoButton, panel, "Back", "もどる", new Vector2(0, -440), new Vector2(320, 74));
            col.gameObject.SetActive(false);
            title.collectionPanel = cp;

            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, PrefabPath, InteractionMode.AutomatedAction);
            flow.title = title;
            EditorUtility.SetDirty(flow);
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
            EditorSceneManager.SaveScene(flow.gameObject.scene);
            Debug.Log("[Setup] タイトル画面を作った");
        }

        /// <summary>3列に並べた枠。topY は1段目の中心。</summary>
        static CollectionCard[] Cards(GameObject proto, RectTransform parent, string prefix, int count, float topY)
        {
            var cards = new CollectionCard[count];
            for (int i = 0; i < count; i++)
            {
                int col = i % 3, row = i / 3;
                var b = CloneButton(proto, parent, $"{prefix}{i}", "？？？", new Vector2(-490 + col * 490, topY - row * 95), new Vector2(460, 80));
                var label = b.GetComponentInChildren<TMP_Text>();
                label.fontSize = 30;
                var card = b.gameObject.AddComponent<CollectionCard>();
                card.nameText = label;
                cards[i] = card;
            }
            return cards;
        }

        static Button CloneButton(GameObject proto, Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            var go = Object.Instantiate(proto, parent);
            go.name = name;
            var ab = go.GetComponent<ActionButton>();
            if (ab) Object.DestroyImmediate(ab);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            go.GetComponentInChildren<TMP_Text>().text = label;
            return go.GetComponent<Button>();
        }

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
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
