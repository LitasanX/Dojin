using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin.EditorTools
{
    /// <summary>
    /// TempScreen プレハブに「買い物」と「持ち物」の仮 UI を足す（turn:2、2026-12-06。最初の一度だけ使う）。
    /// 見た目は今の仮ボタン（Btn_Rest）・仮パネル（HudPanel）を複製してそろえる。以後の配置の直しはプレハブで行う。
    /// </summary>
    public static class ShopUISetup
    {
        const string PrefabPath = "Assets/Prefabs/TempScreen.prefab";
        static readonly Color Brown = new Color32(0x5A, 0x1E, 0x14, 255);

        [MenuItem("Dojin/Setup/Add Shop UI To TempScreen (once)")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var menu = root.GetComponentInChildren<ActionMenu>(true);
                var hud = root.GetComponentInChildren<Hud>(true);
                if (menu.shop != null) { Debug.Log("[Setup] すでにある"); return; }

                var menuRt = (RectTransform)menu.transform;
                var protoButton = menuRt.Find("Btn_Rest").gameObject;
                var protoPanel = hud.transform.Find("HudPanel").gameObject;
                var font = menu.hintText.font;

                // ---- 行動選択：買い物ボタン（バイトの下）、説明は1段下へ ----
                var shopBtnGo = Object.Instantiate(protoButton, menuRt);
                shopBtnGo.name = "Btn_Shop";
                Object.DestroyImmediate(shopBtnGo.GetComponent<ActionButton>());
                var shopBtnRt = (RectTransform)shopBtnGo.transform;
                shopBtnRt.anchoredPosition = P(400, 940, L);
                shopBtnGo.GetComponentInChildren<TMP_Text>().text = "買い物";
                menu.shopButton = shopBtnGo.GetComponent<Button>();
                var hintRt = menu.hintText.rectTransform;
                hintRt.anchoredPosition = P(400, 1030, L);
                hintRt.sizeDelta = new Vector2(700, 90);

                // ---- 持ち物（右上、締切の下） ----
                var invPanel = Object.Instantiate(protoPanel, hud.transform);
                invPanel.name = "InventoryPanel";
                var invRt = (RectTransform)invPanel.transform;
                invRt.anchorMin = invRt.anchorMax = new Vector2(1, 1);
                invRt.sizeDelta = new Vector2(360, 300);
                invRt.anchoredPosition = P(1720, 330, TR);
                var invTitle = Txt(hud.transform, "InventoryLabel", font, 28, TR, P(1720, 210, TR), new Vector2(320, 40), TextAlignmentOptions.Center);
                invTitle.text = "持ち物";
                invTitle.fontStyle = FontStyles.Bold;
                hud.inventoryText = Txt(hud.transform, "InventoryText", font, 24, TR, P(1720, 345, TR), new Vector2(320, 220), TextAlignmentOptions.TopLeft);
                hud.inventoryText.text = "なし";

                // ---- 買い物（行動選択の中で開く） ----
                var shopRt = Rect(menuRt, "Shop");
                shopRt.anchorMin = Vector2.zero; shopRt.anchorMax = Vector2.one;
                shopRt.offsetMin = shopRt.offsetMax = Vector2.zero;
                var blocker = shopRt.gameObject.AddComponent<Image>();
                blocker.color = new Color(0.15f, 0.05f, 0.05f, 0.35f); // うしろのボタンを押せなくする
                var shop = shopRt.gameObject.AddComponent<ShopPanel>();
                shop.hud = hud;

                var panel = Object.Instantiate(protoPanel, shopRt);
                panel.name = "Panel";
                var panelRt = (RectTransform)panel.transform;
                panelRt.anchorMin = panelRt.anchorMax = new Vector2(.5f, .5f);
                panelRt.sizeDelta = new Vector2(1000, 880);
                panelRt.anchoredPosition = P(1200, 560, C);
                var panelImg = panel.GetComponent<Image>();
                panelImg.color = new Color(1f, 0.97f, 0.92f, 1f);

                var title = Txt(panelRt, "Title", font, 52, C, new Vector2(0, 380), new Vector2(600, 70), TextAlignmentOptions.Center);
                title.text = "買い物";
                title.fontStyle = FontStyles.Bold;
                shop.moneyText = Txt(panelRt, "Money", font, 30, C, new Vector2(300, 380), new Vector2(340, 50), TextAlignmentOptions.MidlineRight);

                const int RowCount = 6;
                shop.rows = new ShopRow[RowCount];
                for (int i = 0; i < RowCount; i++)
                {
                    var rowGo = Object.Instantiate(protoButton, panelRt);
                    rowGo.name = "Row" + i;
                    Object.DestroyImmediate(rowGo.GetComponent<ActionButton>());
                    var rowRt = (RectTransform)rowGo.transform;
                    rowRt.anchorMin = rowRt.anchorMax = new Vector2(.5f, .5f);
                    rowRt.sizeDelta = new Vector2(860, 74);
                    rowRt.anchoredPosition = new Vector2(0, 290 - i * 86);
                    var label = rowGo.GetComponentInChildren<TMP_Text>();
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.margin = new Vector4(30, 0, 30, 0);
                    label.fontSize = 34;
                    var price = Object.Instantiate(label.gameObject, rowRt).GetComponent<TMP_Text>();
                    price.name = "Price";
                    price.alignment = TextAlignmentOptions.MidlineRight;
                    var row = rowGo.AddComponent<ShopRow>();
                    row.button = rowGo.GetComponent<Button>();
                    row.nameText = label;
                    row.priceText = price;
                    shop.rows[i] = row;
                }

                shop.hintText = Txt(panelRt, "Hint", font, 28, C, new Vector2(0, -275), new Vector2(860, 110), TextAlignmentOptions.Top);
                shop.hintText.richText = true;

                var backGo = Object.Instantiate(protoButton, panelRt);
                backGo.name = "Back";
                Object.DestroyImmediate(backGo.GetComponent<ActionButton>());
                var backRt = (RectTransform)backGo.transform;
                backRt.anchorMin = backRt.anchorMax = new Vector2(.5f, .5f);
                backRt.sizeDelta = new Vector2(320, 74);
                backRt.anchoredPosition = new Vector2(0, -385);
                backGo.GetComponentInChildren<TMP_Text>().text = "もどる";
                shop.backButton = backGo.GetComponent<Button>();

                shopRt.gameObject.SetActive(false);
                menu.shop = shop;

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[Setup] TempScreen に買い物と持ち物を足した");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static readonly Vector2 C = new Vector2(.5f, .5f), TR = new Vector2(1, 1), L = new Vector2(0, .5f);

        /// <summary>1920x1080（左上が原点、下が +y）の中心座標を、アンカーからの位置に変える（MainSceneBuilder と同じ）。</summary>
        static Vector2 P(float x, float y, Vector2 anchor) => new Vector2(x - anchor.x * 1920f, -(y - (1f - anchor.y) * 1080f));

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static TMP_Text Txt(Transform parent, string name, TMP_FontAsset font, float size, Vector2 anchor, Vector2 pos, Vector2 box, TextAlignmentOptions align)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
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
