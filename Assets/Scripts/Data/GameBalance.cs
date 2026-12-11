using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dojin
{
    /// <summary>ゲームの数値をすべてここに集める（仕様書「数値の置き場」）。</summary>
    [CreateAssetMenu(menuName = "Dojin/Game Balance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        [Header("上限")]
        public int maxMotivation = 100;
        public int maxStamina = 10;

        [Header("ステージ（全3）")]
        public List<StageData> stages = new List<StageData>
        {
            new StageData { name = "ステージ1", days = 10, progressNeeded = 100, fee = 15000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
            new StageData { name = "ステージ2", days = 10, progressNeeded = 120, fee = 20000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
            new StageData { name = "ステージ3", days = 10, progressNeeded = 140, fee = 25000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
        };

        [Header("原稿を描く")]
        [Tooltip("1回で上がる進捗の内部値の基本量")]
        public float drawBaseGain = 25f;
        [Tooltip("やる気0のときの倍率")]
        public float drawMulAtZero = 0.4f;
        [Tooltip("やる気100のときの倍率")]
        public float drawMulAtMax = 1.2f;
        public int drawMotivationCost = 20;
        public int drawStaminaCost = 2;
        [Tooltip("体力がこの値以下になると体調を崩す確率が出る")]
        public int sickStaminaThreshold = 4;
        [Tooltip("しきい値から体力が1下がるごとに増える確率")]
        public float sickChancePerPoint = 0.15f;

        [Header("休む")]
        public int restMotivation = 10;
        public int restStamina = 5;

        [Header("推し活")]
        public int oshiMotivation = 30;
        public int oshiStamina = 1;

        [Header("推し活（強）")]
        public int oshiStrongMotivation = 60;
        [Tooltip("体力の減り：この範囲から毎回決める")]
        public Vector2Int oshiStrongStaminaLoss = new Vector2Int(0, 4);
        [Tooltip("所持金の減り：この範囲から毎回決める（500円単位）")]
        public Vector2Int oshiStrongMoneyLoss = new Vector2Int(0, 8000);

        [Header("バイト")]
        public int jobMotivation = -10;
        public int jobStamina = -2;
        public int jobMoney = 8000;

        [Header("休む（強制）")]
        public int sickRestMotivation = 0;
        public int sickRestStamina = 4;

        [Header("原稿中の演出")]
        public float drawDuration = 10f;
        public float suddenEventCheckTime = 5f;
        [Range(0, 1)] public float suddenEventChance = 0.4f;

        [Header("音（BGM。2026-12-08、Litasan。OtoLogic の素材：CC BY 4.0、クレジット表記が要る）")]
        [Tooltip("タイトル〜アウトゲームと行動選択の BGM（himatubusi）。②-1 から戻ると続きから")]
        public AudioClip titleBgm;
        [Tooltip("②-1（原稿を描く）の BGM（Loop03、16秒のループ）")]
        public AudioClip drawBgm;
        [Range(0, 1)] public float bgmVolume = 0.5f;
        [Header("効果音（2026-12-08、Litasan。OtoLogic の素材）")]
        [Range(0, 1)] public float seVolume = 0.8f;
        [Tooltip("ボタンを押したときの汎用音（エナドリ・カップ麺は除く）")]
        public AudioClip seButton;
        [Tooltip("スマホの通知が出るとき")]
        public AudioClip seNotify;
        [Tooltip("スマホの通知を見て、＋の効果だけがあったとき")]
        public AudioClip seNotifyPlus;
        [Tooltip("スマホの通知を見て、－の効果があったとき（＋が混ざっていても）")]
        public AudioClip seNotifyMinus;
        [Tooltip("今日の成果：体調を崩さなかった")]
        public AudioClip seResultOk;
        [Tooltip("今日の成果：体調を崩した")]
        public AudioClip seResultSick;
        [Tooltip("エナドリを使ったとき")]
        public AudioClip seDrink;
        [Tooltip("カップ麺を使ったとき")]
        public AudioClip seRamen;

        [Tooltip("②-1 の BGM のテンポ（Loop03 は 120。16秒＝32拍）")]
        public float drawBgmBpm = 120f;
        [Tooltip("②-1 の BGM の最初の拍の位置（秒）")]
        public float drawBgmFirstBeat = 0f;

        [Header("数字の演出（2026-12-08、Litasan）")]
        [Tooltip("値の増減の数字のフォント（DelaSukoGothic）")]
        public TMPro.TMP_FontAsset numberFont;
        [Tooltip("②-1 のやる気・体力の増減の数字の大きさ")]
        public float numberSize = 60f;
        [Tooltip("ふだんの数字の見せ方（NumberPop.Style の番号。0＝1：数字だけ、1＝2A：ふきだし（フェード）、2＝2B：ふきだし（描き込み））。デバッグで切り替えられる")]
        public int numberPattern = 0;
        [Tooltip("ふきだし：増えたとき（ギザギザ）の塗りと線、減ったとき（雲）の塗りと線。仮の絵は tools/make_num_bubbles.py")]
        public Sprite numberBubbleUpFill, numberBubbleUpLine, numberBubbleDownFill, numberBubbleDownLine;
        [Tooltip("ふきだしの絵の大きさの倍率（仮の絵は 360x260。0.65 で数字が収まる大きさ）")]
        public float numberBubbleScale = 0.65f;
        [Tooltip("2C・2D：ふきだしのドロップシャドウのずらし量（px。右・上が＋）。キャラの黄色い影（右15・下5）が手本")]
        public Vector2 numberShadowOffset = new Vector2(12f, -4f);
        [Tooltip("ふきだしの形だけの絵（白）。ドロップシャドウに使う")]
        public Sprite numberBubbleUpShape, numberBubbleDownShape;

        [Header("②-1 のふきだしの文字（試し。2026-12-08、Litasan。DrawScreen プレハブの値に掛ける）")]
        [Tooltip("キャラのふきだし（ふつう・焦り）の文字の倍率")]
        public float talkBubbleTextScale = 1.25f;
        [Tooltip("スマホのふきだしの大きさの倍率（右下の角の位置は変えず、左上へ広げる）")]
        public float phoneBubbleScale = 1.5f;
        [Tooltip("スマホのふきだしの文字の倍率（見た目の大きさ。ふきだしの倍率も含めて）")]
        public float phoneBubbleTextScale = 2f;
        [Tooltip("スマホのふきだしの1行の文字数（これを超えると折り返す。2026-12-08、Litasan）")]
        public int phoneBubbleLineChars = 12;

        [Header("②-1 の拍の動き（2026-12-08、Litasan。パターン6を本採用。デバッグで切り替えて見比べられる）")]
        [Tooltip("ふだんの動きのパターン（BeatMotion.Pattern の番号。6＝アイテムはダンス、ふきだし・カレンダーは拡縮、ゲージは変化したときだけ）")]
        public int drawMotionPattern = 6;
        [Tooltip("BGM が流れていないときの拍の速さ（流れているときは drawBgmBpm に合わせる）")]
        public float beatBpm = 120f;
        [Tooltip("左右に伸び縮み：横に伸びる割合")]
        public float beatStretchX = 0.05f;
        [Tooltip("拡縮：大きくなる割合")]
        public float beatPulse = 0.04f;
        [Tooltip("ダンス：傾く角度（度）")]
        public float beatDanceLean = 1.75f;
        [Tooltip("ダンス：傾くときに縦に伸びる割合")]
        public float beatDanceStretch = 0.03f;
        [Tooltip("パターン4〜6：ゲージ（やる気・ハート）の値が増えたときに大きくなる割合")]
        public float gaugeChangePulse = 0.24f;
        [Tooltip("パターン4〜6：ゲージ（やる気・ハート）の値が減ったときに斜めに揺れる角度（度）")]
        public float gaugeMinusShake = 4f;
        [Tooltip("ダンス：潰れるときに縦に縮む割合")]
        public float beatDanceSquash = 0.07f;

        [Header("アイテム（買い物・持ち帰り。2026-12-06、Litasan。値段と効果量は Five の仮）")]
        public List<ItemData> items = new List<ItemData>
        {
            new ItemData { id = ItemId.Drink, name = "エナドリ", price = 400, motivation = 20, stamina = -1, catchCopy = "ツバサをまとえる",
                hint = "原稿中に飲むと、やる気が大きく増える（体力は少し減る）。" },
            new ItemData { id = ItemId.DrinkPremium, name = "高級エナドリ", price = 1200, motivation = 40, catchCopy = "無敵になれそう",
                hint = "原稿中に飲むと、やる気がとても大きく増える。体力は減らない。" },
            new ItemData { id = ItemId.Ramen, name = "カップ麺", price = 300, stamina = 1, catchCopy = "深夜の罪悪感",
                hint = "原稿中に食べると、体力が少し回復する。" },
            new ItemData { id = ItemId.RamenPremium, name = "高級カップ麺", price = 900, stamina = 3, catchCopy = "カロリーこそ\n正義、パワー",
                hint = "原稿中に食べると、体力が大きく回復する。" },
            new ItemData { id = ItemId.PermMotivation, name = "推しのアクリルスタンド", price = 12000,
                hint = "机に飾ると、原稿で使うやる気が 20% 減る（ずっと）。" },
            new ItemData { id = ItemId.PermStamina, name = "ゲーミングチェア", price = 12000,
                hint = "原稿を描くとき、20% の確率で体力を使わない（ずっと）。" },
            new ItemData { id = ItemId.CharmMotivation, name = "推しの缶バッジ",
                hint = "次に原稿を描くとき、やる気を使わない。（推し活（強）でもらえることがある）" },
            new ItemData { id = ItemId.CharmStamina, name = "推しのタオル",
                hint = "次に原稿を描くとき、体力を使わない。（推し活（強）でもらえることがある）" },
            new ItemData { id = ItemId.CharmBoth, name = "推しのサイン色紙",
                hint = "次に原稿を描くとき、やる気も体力も使わない。（推し活（強）でもらえることがある）" },
        };
        [Tooltip("買い物に並べる順")]
        public List<ItemId> shopItems = new List<ItemId>
        {
            ItemId.Drink, ItemId.DrinkPremium, ItemId.Ramen, ItemId.RamenPremium, ItemId.PermMotivation, ItemId.PermStamina,
        };
        [Tooltip("推しのアクリルスタンド：原稿で使うやる気の倍率")]
        public float permMotivationCostRate = 0.8f;
        [Range(0, 1), Tooltip("ゲーミングチェア：原稿で体力を使わない確率")]
        public float permStaminaFreeChance = 0.2f;
        [Range(0, 1), Tooltip("推し活（強）でアイテムを持ち帰る確率")]
        public float oshiStrongDropChance = 0.3f;
        [Tooltip("持ち帰るアイテムの重み（缶バッジ・タオル・サイン色紙）")]
        public Vector3Int oshiStrongDropWeights = new Vector3Int(4, 4, 2);

        [Tooltip("ゲームの最初に持っているもの（2026-12-06、Litasan：エナドリとカップ麺を1個ずつ）")]
        public List<ItemId> startItems = new List<ItemId> { ItemId.Drink, ItemId.Ramen };

        public ItemData Item(ItemId id) => items.Find(i => i.id == id);

        public Inventory StartInventory()
        {
            var inv = new Inventory();
            foreach (var id in startItems) inv.Add(id);
            return inv;
        }

        [Header("コレクション（効果なし。早く入稿するともらえる。2026-12-06、Litasan）")]
        public List<CollectionData> collection = new List<CollectionData>
        {
            new CollectionData { id = "s1_book", stage = 0, minDaysLeft = 0, name = "新刊の見本誌 Vol.1", description = "はじめての新刊。刷り上がった紙のにおいがする。" },
            new CollectionData { id = "s1_early", stage = 0, minDaysLeft = 3, name = "印刷所のしおり", description = "早めの入稿のお礼にもらった、印刷所のロゴ入りしおり。" },
            new CollectionData { id = "s1_best", stage = 0, minDaysLeft = 4, name = "表紙イラストの複製原画 Vol.1", description = "余裕をもって仕上げた表紙を、額に入れて飾れる大きさで。" },
            new CollectionData { id = "s2_book", stage = 1, minDaysLeft = 0, name = "新刊の見本誌 Vol.2", description = "2冊目の新刊。前より少し厚くなった。" },
            new CollectionData { id = "s2_early", stage = 1, minDaysLeft = 1, name = "印刷所のポストカード", description = "早めの入稿のお礼。季節の絵柄が入っている。" },
            new CollectionData { id = "s2_best", stage = 1, minDaysLeft = 3, name = "表紙イラストの複製原画 Vol.2", description = "締切に追われずに描けた表紙。色の塗りがていねい。" },
            new CollectionData { id = "s3_book", stage = 2, minDaysLeft = 0, name = "新刊の見本誌 Vol.3", description = "3冊目の新刊。ついにここまで来た。" },
            new CollectionData { id = "s3_early", stage = 2, minDaysLeft = 1, name = "印刷所のトートバッグ", description = "常連さんだけがもらえる、印刷所の特製トート。" },
            new CollectionData { id = "s3_best", stage = 2, minDaysLeft = 2, name = "表紙イラストの複製原画 Vol.3", description = "一番の大作の表紙。これを手にした人はほとんどいない。" },
        };

        [Header("突発イベント（スマホのAIの通知）")]
        public List<SuddenEventData> suddenEvents = new List<SuddenEventData>
        {
            // 文は 2026-12-08 に Litasan が直した（改行の位置もこのとおり。1行12文字まで）
            new SuddenEventData { preview = "推しの新情報が届きました", message = "推しの新ビジュアル公開！\nやる気が湧いてきた～！", motivation = 15 },
            new SuddenEventData { preview = "フォロワーからのメッセージ", message = "「新刊楽しみです！」\n…がんばろう。", motivation = 10, progressMultiplier = 1.1f },
            new SuddenEventData { preview = "推しの新曲のお知らせ", message = "推しの新曲が視聴できる！\n筆に魂がこもった…！", progressMultiplier = 1.3f },
            new SuddenEventData { preview = "タイムラインが盛り上がっています", message = "村が活性化している！\nつい貼り付いてしまった…", motivation = 5, progressMultiplier = 0.7f },
            new SuddenEventData { preview = "サブスクの更新のお知らせ", message = "動画サブスクの料金が\n引き落とされました。", money = -1500 },
        };
    }

    [Serializable]
    public class StageData
    {
        public string name;
        public int days = 10;
        [Tooltip("進捗100%に必要な内部値")]
        public float progressNeeded = 100f;
        [Tooltip("入稿料（円）")]
        public int fee = 15000;
        public int startMotivation = 70;
        public int startStamina = 10;
        public int startMoney = 5000;
    }

    [Serializable]
    public class ItemData
    {
        public ItemId id;
        public string name;
        [Tooltip("0 なら買えない（持ち帰り専用）")]
        public int price;
        [Tooltip("原稿中に使ったときのやる気の増減")]
        public int motivation;
        [Tooltip("原稿中に使ったときの体力の増減")]
        public int stamina;
        [TextArea] public string hint;
        [Tooltip("ショップの説明の1行目（ひとこと。外部制作者さんのデザインの文。改行してよい）")]
        [TextArea] public string catchCopy;

        /// <summary>ショップの説明（ひとこと＋効果の行）。効果は motivation・stamina から作るので、数字を変えても合う。</summary>
        public string ShopDescription()
        {
            var sb = new System.Text.StringBuilder(catchCopy ?? "");
            Effect(sb, "やる気", motivation);
            Effect(sb, "体力", stamina);
            return sb.ToString();
        }

        static void Effect(System.Text.StringBuilder sb, string what, int v)
        {
            if (v == 0) return;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append($"<color=#C00E53>{what}</color>が<color=#C00E53>{Mathf.Abs(v)}{(v > 0 ? "回復" : "減る")}</color>");
        }
    }

    [Serializable]
    public class CollectionData
    {
        public string id;
        public string name;
        [Tooltip("どのステージで手に入るか（0 から）")]
        public int stage;
        [Tooltip("入稿したときの残り日数がこれ以上なら手に入る（0＝入稿できたら）")]
        public int minDaysLeft;
        [TextArea] public string description;
    }

    [Serializable]
    public class SuddenEventData
    {
        [Tooltip("通知の題（今は画面に出さない。選ぶ前は中身を見せない仕様）")]
        public string preview;
        [TextArea] public string message;
        public int motivation;
        public int stamina;
        public int money;
        [Tooltip("今日の原稿の進捗の倍率（1で変化なし）")]
        public float progressMultiplier = 1f;
    }
}
