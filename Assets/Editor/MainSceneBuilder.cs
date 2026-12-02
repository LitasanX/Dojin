using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Dojin.EditorTools
{
    /// <summary>
    /// 最初の一度だけ使う：メインシーンを組み立てて、画面ごとのプレハブ（Assets/Prefabs）に分ける。
    /// 座標は 1920x1080 基準。②-1 は外部素材 261202 の layout.json の位置で置く。
    /// 以後はプレハブを Unity で直接直す。Assets/Prefabs があると実行しない（手の直しを消さないため）。
    /// </summary>
    public static class MainSceneBuilder
    {
        const string UIDir = "Assets/Art/UI/";       // 外部素材 261202 の UI（②-1 だけで使う）
        const string CharaDir = "Assets/Art/Chara/"; // 外部素材 261202 のキャラ psb
        const string TempDir = "Assets/Art/Temp/";
        const string FontDir = "Assets/Art/Fonts/";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BalancePath = "Assets/Data/GameBalance.asset";

        static readonly Color Brown = new Color32(0x5A, 0x1E, 0x14, 255);
        static readonly Color Cream = new Color32(0xFF, 0xF6, 0xE6, 255);
        static readonly Color GaugeRed = new Color32(0xE8, 0x4E, 0x55, 255);
        static readonly Color ProgressBlue = new Color32(0x5B, 0x9B, 0xE0, 255);

        static TMP_FontAsset fBody, fCalNum, fCalText;

        const string PrefabDir = "Assets/Prefabs";

        [MenuItem("Dojin/Setup/Build Scene And Prefabs (first time only)")]
        public static string Build()
        {
            if (AssetDatabase.IsValidFolder(PrefabDir))
            {
                Debug.LogError("[BUILD] Assets/Prefabs があるので実行しません。プレハブを Unity で直接直してください。");
                return "refused";
            }
            SetupSprites(UIDir);
            SetupSprites(TempDir);
            fBody = MakeFont(FontDir + "M+A1_medium-24-1.2.otf", FontDir + "MPlusA1_Body SDF.asset");
            fCalNum = MakeFont(FontDir + "DelaSukoGothicOne-R.otf", FontDir + "DelaSuko SDF.asset");
            fCalText = MakeFont(FontDir + "nagino.otf", FontDir + "Nagino SDF.asset");
            var balance = MakeBalance();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xF4, 0xE4, 0xE0, 255);
            camGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 高さ基準：21:9 では左右に広がる
            var root = (RectTransform)canvasGo.transform;

            // ======== ②-1 原稿を描く（外部素材はこの画面だけで使う） ========
            // 並びは UI_仕様共有.md の描画順：背景 → キャラ → やる気ゲージ → ハート → テキストウィンドウ → カレンダー → アイテム → スマホ一式
            layout = LoadLayout();
            var drawRt = Rect(root, "DrawScreen");
            Stretch(drawRt);
            var draw = drawRt.gameObject.AddComponent<DrawScene>();
            var bg = Img(drawRt, "Background", "bg", C, Vector2.zero);
            bg.raycastTarget = false;
            bg.gameObject.AddComponent<BackgroundFit>();
            var rig = BuildPsbCharacter(drawRt);
            var drawHud = BuildDrawHud(drawRt);

            // テキストウィンドウ（プレイヤー用）：通常とトゲトゲは差し替え
            var pb = Lay(drawRt, "textwind0", C);
            pb.raycastTarget = false;
            var pbText = Txt(pb.rectTransform, "Text", fBody, 36, Brown, C, new Vector2(-10, 18), new Vector2(470, 110), TextAlignmentOptions.Center);
            pb.gameObject.SetActive(false);
            var pbh = Lay(drawRt, "textwind02", C);
            pbh.raycastTarget = false;
            var pbhText = Txt(pbh.rectTransform, "Text", fBody, 38, Brown, C, new Vector2(0, 5), new Vector2(480, 150), TextAlignmentOptions.Center);
            pbhText.fontStyle = FontStyles.Bold;
            pbhText.textWrappingMode = TextWrappingModes.NoWrap; // 1行で出す
            pbh.gameObject.SetActive(false);

            BuildCalendar(drawRt, drawHud);

            // アイテム（机の上）：押せる。栄養ドリンク＝ブースト、カップラーメン＝効果は未定
            var drink = Lay(drawRt, "item_drink", C);
            var drinkBtn = drink.gameObject.AddComponent<Button>();
            drinkBtn.transition = Selectable.Transition.None;
            drink.gameObject.AddComponent<ItemButton>();
            var cap = Lay(drawRt, "item_cap", C);
            var capBtn = cap.gameObject.AddComponent<Button>();
            capBtn.transition = Selectable.Transition.None;
            cap.gameObject.AddComponent<ItemButton>();

            // スマホ一式（いちばん手前）
            var phone = Lay(drawRt, "Phon", BR);
            var phoneBtn = phone.gameObject.AddComponent<Button>();
            phoneBtn.transition = Selectable.Transition.None;
            draw.viewButton = ChoiceButton(drawRt, "choice_OK");
            draw.skipButton = ChoiceButton(drawRt, "choice_NG");
            draw.viewButton.gameObject.SetActive(false);
            draw.skipButton.gameObject.SetActive(false);
            var phb = Lay(drawRt, "tekixtwin03", BR);
            phb.raycastTarget = false;
            var phbText = Txt(phb.rectTransform, "Text", fBody, 26, Brown, C, new Vector2(0, 55), new Vector2(360, 130), TextAlignmentOptions.Center);
            phb.gameObject.SetActive(false);

            // 浮かぶ数字の出どころ（いちばん手前に出るよう最後に置く）
            drawHud.motivationAnchor = Anchor(drawRt, "MotivationAnchor", TL, P(780, 155, TL));
            drawHud.staminaAnchor = Anchor(drawRt, "StaminaAnchor", TL, P(520, 220, TL));
            drawHud.progressAnchor = Anchor(drawRt, "ProgressAnchor", BR, P(1630, 470, BR)); // 通知の効果用（スマホの上）
            drawHud.moneyAnchor = Anchor(drawRt, "MoneyAnchor", BR, P(1630, 420, BR));
            drawHud.floatTemplate = FloatTemplate(drawRt);

            draw.hud = drawHud; draw.character = rig;
            draw.boostButton = drinkBtn; draw.boostImage = drink;
            draw.ramenButton = capBtn; draw.ramenImage = cap;
            draw.phoneButton = phoneBtn; draw.phoneRect = phone.rectTransform;
            draw.phoneBubble = phb.gameObject; draw.phoneBubbleText = phbText;
            draw.playerBubble = pb.gameObject; draw.playerBubbleText = pbText;
            draw.playerBubbleHot = pbh.gameObject; draw.playerBubbleHotText = pbhText;
            draw.dayResult = BuildDayResult(drawRt);

            // ======== ほかの画面（仮素材：Assets/Art/Temp） ========
            var tempRt = Rect(root, "TempScreen");
            Stretch(tempRt);
            var tbg = Img(tempRt, "Background(仮)", "temp_white", C, Vector2.zero);
            Stretch(tbg.rectTransform);
            tbg.color = new Color32(0xF3, 0xEC, 0xE4, 255);
            tbg.raycastTarget = false;
            var floor = Img(tempRt, "Floor(仮)", "temp_white", B, Vector2.zero);
            floor.rectTransform.anchorMin = new Vector2(0, 0);
            floor.rectTransform.anchorMax = new Vector2(1, 0);
            floor.rectTransform.pivot = new Vector2(.5f, 0);
            floor.rectTransform.sizeDelta = new Vector2(0, 300);
            floor.rectTransform.anchoredPosition = Vector2.zero;
            floor.color = new Color32(0xE2, 0xD4, 0xC6, 255);
            floor.raycastTarget = false;
            var tchara = Img(tempRt, "Character(仮)", "temp_chara", C, P(1240, 640, C));
            tchara.raycastTarget = false;
            var tcharaAnim = tchara.gameObject.AddComponent<CharacterAnimator>();
            var hud = BuildTempHud(tempRt);

            // ほかの行動の結果（仮）
            var simpleRt = Rect(tempRt, "SimpleResult");
            Stretch(simpleRt);
            var simple = simpleRt.gameObject.AddComponent<SimpleResult>();
            simple.caption = Txt(simpleRt, "Caption", fBody, 72, Brown, T, P(1240, 120, T), new Vector2(700, 110), TextAlignmentOptions.Center);
            simple.caption.fontStyle = FontStyles.Bold;
            var tb = Panel(tempRt, "Bubble(仮)", C, P(1240, 300, C), new Vector2(560, 130));
            var tbText = Txt(tb, "Text", fBody, 38, Brown, C, Vector2.zero, new Vector2(520, 110), TextAlignmentOptions.Center);
            tb.gameObject.SetActive(false);
            simple.hud = hud; simple.character = tcharaAnim;
            simple.playerBubble = tb.gameObject; simple.playerBubbleText = tbText;

            // 行動選択（仮UI）
            var menuRt = Rect(tempRt, "ActionMenu");
            Stretch(menuRt);
            var menu = menuRt.gameObject.AddComponent<ActionMenu>();
            menu.headerText = Txt(menuRt, "Header", fBody, 40, Brown, L, P(400, 420, L), new Vector2(620, 60), TextAlignmentOptions.Center);
            menu.headerText.fontStyle = FontStyles.Bold;
            var types = new[] { ActionType.Draw, ActionType.Rest, ActionType.Oshi, ActionType.OshiStrong, ActionType.Job, ActionType.SickRest };
            menu.buttons = new ActionButton[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                int row = types[i] == ActionType.SickRest ? 0 : i;
                var b = MakeButton(menuRt, "Btn_" + types[i], ActionLogic.Label(types[i]), L, P(400, 500 + row * 86, L), new Vector2(420, 74));
                var ab = b.gameObject.AddComponent<ActionButton>();
                ab.action = types[i];
                ab.button = b;
                menu.buttons[i] = ab;
            }
            menu.hintText = Txt(menuRt, "Hint", fBody, 28, Brown, L, P(400, 960, L), new Vector2(640, 110), TextAlignmentOptions.Top);

            // ---- 全画面パネル ----
            var ovRt = Rect(root, "Overlay");
            Stretch(ovRt);
            var dim = ovRt.gameObject.AddComponent<Image>();
            dim.color = new Color(0.15f, 0.05f, 0.05f, 0.55f);
            var ov = ovRt.gameObject.AddComponent<Overlay>();
            var panel = Rect(ovRt, "Panel");
            panel.sizeDelta = new Vector2(980, 620);
            var panelImg = panel.gameObject.AddComponent<Image>();
            panelImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            panelImg.type = Image.Type.Sliced;
            panelImg.color = Cream;
            panel.gameObject.AddComponent<Outline>().effectColor = Brown;
            ov.title = Txt(panel, "Title", fBody, 68, Brown, C, new Vector2(0, 220), new Vector2(900, 100), TextAlignmentOptions.Center);
            ov.title.fontStyle = FontStyles.Bold;
            ov.body = Txt(panel, "Body", fBody, 36, Brown, C, new Vector2(0, 20), new Vector2(880, 300), TextAlignmentOptions.Center);
            ov.button = MakeButton(panel, "Button", "OK", C, new Vector2(0, -230), new Vector2(380, 90));
            ov.buttonLabel = ov.button.GetComponentInChildren<TMP_Text>();

            // ---- 流れ ----
            var flowGo = new GameObject("GameFlow");
            var flow = flowGo.AddComponent<GameFlow>();
            flow.balance = balance;
            flow.hud = hud; flow.character = tcharaAnim; flow.menu = menu; flow.tempScreen = tempRt.gameObject;
            flow.drawScene = draw; flow.simpleResult = simple; flow.overlay = ov;

            // ---- 画面ごとのプレハブに分ける（中に入るものから先に） ----
            AssetDatabase.CreateFolder("Assets", "Prefabs");
            SavePrefab(rig.gameObject, "Character");          // ②-1 のキャラ（DrawScreen の中）
            SavePrefab(draw.dayResult.gameObject, "DayResult"); // 今日の成果（DrawScreen の中）
            SavePrefab(drawRt.gameObject, "DrawScreen");
            SavePrefab(tempRt.gameObject, "TempScreen");
            SavePrefab(ovRt.gameObject, "Overlay");

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            return "built " + ScenePath;
        }

        static void SavePrefab(GameObject go, string name) =>
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, $"{PrefabDir}/{name}.prefab", InteractionMode.AutomatedAction);

        // ---------- ②-1 の UI（外部素材 261202、layout.json の位置で置く） ----------
        [System.Serializable] class LayoutPart { public string name, file, path; public bool visible; public float x, y, w, h; }
        [System.Serializable] class LayoutDoc { public LayoutPart[] parts; }
        static LayoutDoc layout;

        static LayoutDoc LoadLayout() => JsonUtility.FromJson<LayoutDoc>(File.ReadAllText(UIDir + "layout.json"));

        /// <summary>layout.json の名前と、届いた PNG のファイル名が違うもの（綴り直し済み）。</summary>
        static string FileOf(string layoutName) =>
            layoutName == "Phon" ? "phone" :
            layoutName == "textwind0" ? "textwind01" :
            layoutName == "tekixtwin03" ? "textwind03" :
            layoutName;

        /// <summary>layout.json のパーツを、そのままの大きさで、指定したアンカーで置く。</summary>
        static Image Lay(RectTransform parent, string layoutName, Vector2 anchor, float dx = 0)
        {
            var p = layout.parts.First(q => q.name == layoutName);
            var file = FileOf(layoutName);
            return Img(parent, file, file, anchor, P(p.x + p.w / 2f + dx, p.y + p.h / 2f, anchor));
        }

        static Button ChoiceButton(RectTransform parent, string layoutName)
        {
            var img = Lay(parent, layoutName, BR);
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors;
            cb.highlightedColor = new Color(1f, 0.95f, 0.9f);
            cb.pressedColor = new Color(0.85f, 0.8f, 0.78f);
            btn.colors = cb;
            var ib = img.gameObject.AddComponent<ItemButton>();
            ib.hoverScale = 1.03f;
            ib.idleHopInterval = 0;
            return btn;
        }

        /// <summary>やる気ゲージ（下地→中身→ドット→枠→ツヤ）と体力ハート5個（土台→中身→枠）。</summary>
        static Hud BuildDrawHud(RectTransform parent)
        {
            var hudRt = Rect(parent, "HUD");
            Stretch(hudRt);
            var hud = hudRt.gameObject.AddComponent<Hud>();
            Lay(hudRt, "100gauge_sita", TL).raycastTarget = false;
            var color = Lay(hudRt, "100gauge_color", TL);
            Fill(color);
            hud.motivationFill = color;
            hud.useMotivationGradient = true; // やる気が減ると 赤 → 青
            hud.motivationGradient = new Gradient();
            hud.motivationGradient.SetKeys(
                new[] { new GradientColorKey(new Color32(0x4A, 0x7B, 0xD8, 255), 0f), new GradientColorKey(new Color32(0xA8, 0x5C, 0xB0, 255), 0.45f), new GradientColorKey(new Color32(0xE8, 0x45, 0x4F, 255), 0.8f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            Lay(hudRt, "100gauge_dot", TL).raycastTarget = false;
            Lay(hudRt, "100gauge_waku", TL).raycastTarget = false;
            Lay(hudRt, "100gauge_highlight", TL).raycastTarget = false;

            hud.heartFills = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var heart = Rect(hudRt, $"Heart{i}");
                Stretch(heart);
                Lay(heart, "100HPgauge_bese", TL, 64 * i).raycastTarget = false;
                var hc = Lay(heart, "100HPgauge_color", TL, 64 * i);
                Fill(hc);
                hud.heartFills[i] = hc;
                Lay(heart, "100HPgauge_waku", TL, 64 * i).raycastTarget = false;
            }
            return hud;
        }

        /// <summary>カレンダー（本体→めくれた紙→文字）。文字の位置は UI_仕様共有.md の目安。</summary>
        static void BuildCalendar(RectTransform parent, Hud hud)
        {
            var cal = Rect(parent, "Calendar");
            Stretch(cal);
            Lay(cal, "calendar_body", TR).raycastTarget = false;
            Lay(cal, "calendar_page", TR).raycastTarget = false;
            Txt(cal, "CalLabel", fCalText, 30, Brown, TR, P(1688, 211, TR), new Vector2(200, 44), TextAlignmentOptions.Center).text = "締切まで";
            // 数字は右そろえにして「日」の位置を固定する（2けた・1けたで崩れないように）
            hud.daysNumber = Txt(cal, "CalDays", fCalNum, 72, Brown, TR, P(1662, 286, TR), new Vector2(130, 84), TextAlignmentOptions.MidlineRight);
            hud.daysNumber.text = "10";
            Txt(cal, "CalDayUnit", fCalText, 28, Brown, TR, P(1742, 300, TR), new Vector2(50, 40), TextAlignmentOptions.Center).text = "日";
        }

        // ---------- ②-1 のキャラ（psb） ----------
        const string PsbPath = CharaDir + "chara_baked_x035.psb";
        const float PsbScale = 1f; // x035 の psb は 1920x1080 で等倍
        // 置き方：顔の中心を画面の左右中央（x=960）に。机の天板の上端（psb の絵の上から 433px）を、アイテムが乗る高さ（y=808）に合わせる
        const float PsbDeskTopDocY = 433f;
        const float PsbDeskTopScreenY = 808f;
        const float PsbFaceScreenX = 960f;

        // 頭（首で回る）にまとめるパーツ
        static readonly string[] HeadParts = { "face", "mouth_", "brow_", "eye_", "hair_front_", "hair_ahoge", "hair_highlight", "fx_gloom" };

        /// <summary>パーツの回る中心（0〜1、左下が 0,0）。書いていないものは真ん中。</summary>
        static Vector2 PartPivot(string n) =>
            n == "arm_R" ? new Vector2(0.5f, 0.05f) :
            n == "hair_ahoge" ? new Vector2(0.4f, 0.05f) :
            n.StartsWith("braid_") ? new Vector2(0.5f, 0.95f) :
            n == "hair_front_L" || n == "hair_front_R" ? new Vector2(0.5f, 0.95f) :
            n == "hair_front_C" ? new Vector2(0.5f, 0.9f) :
            n == "body" ? new Vector2(0.5f, 0f) :
            new Vector2(0.5f, 0.5f);

        static DrawCharacterRig BuildPsbCharacter(RectTransform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PsbPath);
            var parts = prefab.GetComponentsInChildren<SpriteRenderer>(true).OrderBy(r => r.sortingOrder).ToList();
            float minX = parts.Min(r => r.bounds.min.x), maxX = parts.Max(r => r.bounds.max.x);
            float minY = parts.Min(r => r.bounds.min.y), maxY = parts.Max(r => r.bounds.max.y);
            float s = PsbScale;

            var face = parts.First(r => r.sprite.name.Trim() == "face").bounds;
            float faceDocX = (face.center.x - minX) * 100f;

            var root = Rect(parent, "Character");
            root.anchorMin = root.anchorMax = C;
            root.pivot = new Vector2(0, 1);
            root.sizeDelta = new Vector2(maxX - minX, maxY - minY) * 100f * s;
            root.anchoredPosition = P(PsbFaceScreenX - faceDocX * s, PsbDeskTopScreenY - PsbDeskTopDocY * s, C);
            var rig = root.gameObject.AddComponent<DrawCharacterRig>();

            // 首の位置（face の下の真ん中）
            var neck = new Vector2((face.center.x - minX) * 100f, (maxY - (face.min.y + face.size.y * 0.05f)) * 100f);
            RectTransform head = null;
            RectTransform hairC = null;
            Vector2 hairCPt = Vector2.zero;

            foreach (var sr in parts)
            {
                string n = sr.sprite.name.Trim();
                var b = sr.bounds;
                float w = b.size.x * 100f, h = b.size.y * 100f;
                float left = (b.min.x - minX) * 100f, top = (maxY - b.max.y) * 100f;
                var pv = PartPivot(n);
                var pt = new Vector2(left + pv.x * w, top + (1f - pv.y) * h); // 回る中心（絵の px、下が +）

                RectTransform holder = root;
                Vector2 holderPt = Vector2.zero;   // 親の基準点（絵の px）
                Vector2 anchor = new Vector2(0, 1); // 親の左上
                if (n == "hair_highlight" && hairC != null)
                {
                    holder = hairC; holderPt = hairCPt; anchor = hairC.pivot; // 髪のツヤは前髪と一緒に動く
                }
                else if (HeadParts.Any(k => n.StartsWith(k)))
                {
                    if (head == null)
                    {
                        head = Rect(root, "Head");
                        head.anchorMin = head.anchorMax = new Vector2(0, 1);
                        head.sizeDelta = Vector2.zero;
                        head.anchoredPosition = new Vector2(neck.x, -neck.y) * s;
                        rig.head = head;
                    }
                    holder = head; holderPt = neck; anchor = new Vector2(0.5f, 0.5f);
                }

                var rt = Rect(holder, n);
                rt.anchorMin = rt.anchorMax = anchor;
                rt.pivot = pv;
                rt.sizeDelta = new Vector2(w, h) * s;
                rt.anchoredPosition = new Vector2(pt.x - holderPt.x, -(pt.y - holderPt.y)) * s;
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = sr.sprite;
                img.raycastTarget = false;

                switch (n)
                {
                    case "body": rig.body = rt; break;
                    case "arm_R": rig.rightHand = rt; break;
                    case "hair_ahoge": rig.ahoge = rt; break;
                    case "braid_L": rig.braidL = rt; break;
                    case "braid_R": rig.braidR = rt; break;
                    case "hair_front_L": rig.sideL = rt; break;
                    case "hair_front_R": rig.sideR = rt; break;
                    case "hair_front_C": rig.hairCenter = rt; hairC = rt; hairCPt = pt; break;
                    case "brow_panic": rig.brow = rt; break;
                    case "fx_extra": rig.fxSweat = rt; rt.gameObject.SetActive(false); break;
                    case "fx_gloom": rig.fxGloom = rt.gameObject; rt.gameObject.SetActive(false); break;
                    case "eye_panic_open": rig.eyeOpen = rt.gameObject; break;
                    case "eye_panic_half": rig.eyeHalf = rt.gameObject; rt.gameObject.SetActive(false); break;
                    case "eye_panic_close": rig.eyeClosed = rt.gameObject; rt.gameObject.SetActive(false); break;
                    case "mouth_close": rig.mouthClosed = rt.gameObject; break;
                    case "mouth_half": rig.mouthHalf = rt.gameObject; rt.gameObject.SetActive(false); break;
                    case "mouth_panic": rig.mouthAseri = rt.gameObject; rt.gameObject.SetActive(false); break;
                }
            }
            return rig;
        }

        /// <summary>ほかの画面用：仮のバーと文字だけの HUD。</summary>
        static Hud BuildTempHud(RectTransform parent)
        {
            var hudRt = Rect(parent, "HUD(仮)");
            Stretch(hudRt);
            var hud = hudRt.gameObject.AddComponent<Hud>();
            Panel(hudRt, "HudPanel", TL, P(330, 175, TL), new Vector2(600, 310));
            Label(hudRt, "やる気", P(120, 70));
            hud.motivationFill = Bar(hudRt, "Motivation", P(420, 70), new Vector2(380, 32), GaugeRed);
            Label(hudRt, "体力", P(120, 130));
            hud.heartFills = new Image[5];
            for (int i = 0; i < 5; i++)
                hud.heartFills[i] = Bar(hudRt, $"Stamina{i}", P(262 + 77 * i, 130), new Vector2(64, 32), new Color32(0xF0, 0x7A, 0x90, 255));
            Label(hudRt, "進捗", P(120, 190));
            hud.progressFill = Bar(hudRt, "Progress", P(360, 190), new Vector2(260, 32), ProgressBlue);
            hud.progressText = Txt(hudRt, "ProgressText", fBody, 30, Brown, TL, P(600, 190, TL), new Vector2(200, 44), TextAlignmentOptions.MidlineLeft);
            Label(hudRt, "所持金", P(120, 250));
            hud.moneyText = Txt(hudRt, "MoneyText", fBody, 36, Brown, TL, P(360, 250, TL), new Vector2(260, 48), TextAlignmentOptions.MidlineLeft);
            hud.feeText = Txt(hudRt, "FeeText", fBody, 24, Brown, TL, P(360, 292, TL), new Vector2(260, 36), TextAlignmentOptions.MidlineLeft);
            Panel(hudRt, "DaysPanel", TR, P(1760, 90, TR), new Vector2(260, 130));
            Txt(hudRt, "DaysLabel", fBody, 28, Brown, TR, P(1760, 52, TR), new Vector2(240, 40), TextAlignmentOptions.Center).text = "締切まで";
            hud.daysNumber = Txt(hudRt, "Days", fBody, 56, Brown, TR, P(1745, 110, TR), new Vector2(120, 64), TextAlignmentOptions.MidlineRight);
            Txt(hudRt, "DaysUnit", fBody, 30, Brown, TR, P(1835, 116, TR), new Vector2(60, 50), TextAlignmentOptions.MidlineLeft).text = "日";
            hud.motivationAnchor = Anchor(hudRt, "MotivationAnchor", TL, P(760, 80, TL));
            hud.staminaAnchor = Anchor(hudRt, "StaminaAnchor", TL, P(760, 130, TL));
            hud.progressAnchor = Anchor(hudRt, "ProgressAnchor", TL, P(780, 190, TL));
            hud.moneyAnchor = Anchor(hudRt, "MoneyAnchor", TL, P(760, 250, TL));
            hud.progressFormat = "{0}%";
            hud.floatTemplate = FloatTemplate(hudRt);
            return hud;
        }

        /// <summary>②-1 のあとの「今日の成果」（仮素材）。</summary>
        static DayResult BuildDayResult(RectTransform parent)
        {
            var rt = Rect(parent, "DayResult");
            Stretch(rt);
            rt.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.05f, 0.05f, 0.45f);
            var dr = rt.gameObject.AddComponent<DayResult>();
            var panel = Panel(rt, "Panel", C, Vector2.zero, new Vector2(1000, 660));
            var title = Txt(panel, "Title", fBody, 60, Brown, C, new Vector2(0, 250), new Vector2(800, 90), TextAlignmentOptions.Center);
            title.text = "今日の成果";
            title.fontStyle = FontStyles.Bold;
            string[] labels = { "やる気", "体力", "所持金", "進捗" };
            for (int i = 0; i < 4; i++)
            {
                float y = 140 - i * 84;
                Txt(panel, "Label" + i, fBody, 40, Brown, C, new Vector2(-370, y), new Vector2(200, 64), TextAlignmentOptions.MidlineLeft).text = labels[i];
                dr.values[i] = Txt(panel, "Value" + i, fBody, 40, Brown, C, new Vector2(-30, y), new Vector2(440, 64), TextAlignmentOptions.Center);
                dr.deltas[i] = Txt(panel, "Delta" + i, fBody, 40, Brown, C, new Vector2(340, y), new Vector2(260, 64), TextAlignmentOptions.MidlineRight);
                dr.deltas[i].fontStyle = FontStyles.Bold;
            }
            dr.note = Txt(panel, "Note", fBody, 32, Brown, C, new Vector2(0, -190), new Vector2(820, 50), TextAlignmentOptions.Center);
            dr.nextButton = MakeButton(panel, "Next", "次へ", C, new Vector2(0, -262), new Vector2(320, 80));
            rt.gameObject.SetActive(false);
            return dr;
        }

        static FloatText FloatTemplate(RectTransform parent)
        {
            var floatTxt = Txt(parent, "FloatTemplate", fBody, 38, Brown, C, Vector2.zero, new Vector2(420, 60), TextAlignmentOptions.Center);
            floatTxt.fontStyle = FontStyles.Bold;
            var ft = floatTxt.gameObject.AddComponent<FloatText>();
            ft.label = floatTxt;
            floatTxt.gameObject.SetActive(false);
            return ft;
        }

        static void Label(RectTransform parent, string text, Vector2 pos) =>
            Txt(parent, "Label_" + text, fBody, 30, Brown, TL, pos, new Vector2(140, 44), TextAlignmentOptions.MidlineLeft).text = text;

        /// <summary>仮のバー。中身の Image（Filled）を返す。</summary>
        static Image Bar(RectTransform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var back = Img(parent, name + "Back", "temp_white", TL, pos);
            back.rectTransform.sizeDelta = size;
            back.color = new Color32(0xE6, 0xDC, 0xD2, 255);
            back.raycastTarget = false;
            back.gameObject.AddComponent<Outline>().effectColor = Brown;
            var fill = Img(back.rectTransform, "Fill", "temp_white", C, Vector2.zero);
            Stretch(fill.rectTransform);
            fill.color = color;
            Fill(fill);
            return fill;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 0.97f, 0.92f, 0.92f);
            img.raycastTarget = false;
            rt.gameObject.AddComponent<Outline>().effectColor = Brown;
            return rt;
        }

        // ---------- アンカー ----------
        static readonly Vector2 C = new Vector2(.5f, .5f), TL = new Vector2(0, 1), TR = new Vector2(1, 1),
            BL = new Vector2(0, 0), BR = new Vector2(1, 0), T = new Vector2(.5f, 1), B = new Vector2(.5f, 0), L = new Vector2(0, .5f);

        /// <summary>1920x1080（左上が原点、下が +y）の中心座標を、アンカーからの位置に変える。</summary>
        static Vector2 P(float x, float y) => P(x, y, TL);
        static Vector2 P(float x, float y, Vector2 anchor) => new Vector2(x - anchor.x * 1920f, -(y - (1f - anchor.y) * 1080f));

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

        static RectTransform Anchor(Transform parent, string name, Vector2 anchor, Vector2 pos)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        static Image Img(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pos, float scale = 1f)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((sprite.StartsWith("temp_") ? TempDir : UIDir) + sprite + ".png");
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = C;
            img.SetNativeSize();
            rt.sizeDelta *= scale;
            rt.anchoredPosition = pos;
            return img;
        }

        static void Fill(Image img)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.raycastTarget = false;
        }

        static TMP_Text Txt(Transform parent, string name, TMP_FontAsset font, float size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAlignmentOptions align)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = box;
            rt.anchoredPosition = pos;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = Brown;
            ol.effectDistance = new Vector2(3, -3);
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Cream;
            cb.highlightedColor = new Color32(0xFF, 0xD9, 0xD2, 255);
            cb.pressedColor = new Color32(0xF2, 0xB0, 0xA8, 255);
            cb.selectedColor = Cream;
            cb.disabledColor = new Color32(0xB8, 0xAE, 0xA8, 160);
            b.colors = cb;
            var t = Txt(rt, "Label", fBody, 38, Brown, C, Vector2.zero, size, TextAlignmentOptions.Center);
            t.text = label;
            Stretch(t.rectTransform);
            return b;
        }

        // ---------- アセット ----------
        static void SetupSprites(string dir)
        {
            foreach (var path in Directory.GetFiles(dir, "*.png"))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                if (ti == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                bool dot = name.StartsWith("100gauge_") || name.StartsWith("100HPgauge_") || name.StartsWith("calendar_") || name.StartsWith("choice_");
                var filter = dot ? FilterMode.Point : FilterMode.Bilinear;
                bool dirty = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.filterMode != filter;
                if (!dirty) continue;
                ti.filterMode = filter;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        static TMP_FontAsset MakeFont(string fontPath, string outPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = Path.GetFileNameWithoutExtension(outPath);
            AssetDatabase.CreateAsset(fa, outPath);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static GameBalance MakeBalance()
        {
            var b = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);
            if (b != null) return b;
            Directory.CreateDirectory("Assets/Data");
            b = ScriptableObject.CreateInstance<GameBalance>();
            AssetDatabase.CreateAsset(b, BalancePath);
            return b;
        }
    }
}
