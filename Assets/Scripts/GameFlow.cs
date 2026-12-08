using System.Collections;
using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// turn:1 のゲームの流れ：
    /// ステージ開始 →［行動選択 → 行動結果 → 入稿判定 → 日を進める］× 期日 → リザルト／期限切れ → 次のステージ
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public GameBalance balance;
        public Hud hud;
        public CharacterAnimator character;
        public ActionMenu menu;
        public DrawScene drawScene;
        public SimpleResult simpleResult;
        public Overlay overlay;
        [Tooltip("タイトル画面（起動するとここから始まる）")]
        public TitleScreen title;
        [Tooltip("②-1 以外の画面（仮素材）のまとまり")]
        public GameObject tempScreen;
        [Tooltip("0 なら毎回ちがう乱数")]
        public int seed;

        public GameState State { get; private set; }
        /// <summary>BGM（プレイ中に作る）。</summary>
        public BgmPlayer Bgm { get; private set; }
        /// <summary>効果音（プレイ中に作る）。</summary>
        public SePlayer Se { get; private set; }
        /// <summary>持ち物（ステージをまたいで持ち越す）。</summary>
        public Inventory Inventory { get; private set; }
        public string Phase { get; private set; } = "";

        System.Random rng;
        ActionType? chosen;

        void Awake()
        {
            Instance = this;
            Bgm = new GameObject("BGM").AddComponent<BgmPlayer>();
            Bgm.transform.SetParent(transform, false);
            Se = Bgm.gameObject.AddComponent<SePlayer>();
            // シーンに AudioListener がないので、なければ BGM と一緒に置く（音が聞こえるように）
            if (FindFirstObjectByType<AudioListener>() == null) Bgm.gameObject.AddComponent<AudioListener>();
            Time.timeScale = 1f; // テストの倍速が残らないように
            Inventory = balance.StartInventory(); // 最初からエナドリとカップ麺を1個ずつ
            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            menu.Chosen += a => chosen = a;
            menu.Hide();
            drawScene.gameObject.SetActive(false);
            simpleResult.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            tempScreen.SetActive(true);
        }

        IEnumerator Start()
        {
            HookButtonSe();
            if (title != null)
            {
                Phase = "Title";
                Bgm.Play(balance.titleBgm, balance.bgmVolume);
                yield return title.Run(balance); // タイトルの曲は行動選択まで流し続ける（2026-12-08、Litasan）
            }
            int stage = 0;
            while (stage < balance.stages.Count)
            {
                bool cleared = false;
                yield return PlayStage(stage, r => cleared = r);
                if (cleared) stage++;
            }
            Phase = "AllClear";
            yield return overlay.ShowAndWait("全ステージクリア！", CollectionListText(), "最初から");
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }

        IEnumerator PlayStage(int index, System.Action<bool> result)
        {
            var inventoryAtStart = Inventory.Clone(); // 期限切れでやり直すときは、ここに戻す
            State = new GameState(balance, index, Inventory);
            var st = State.stage;
            hud.Bind(State, true);
            character.SetMode(CharacterAnimator.Mode.Idle);

            Phase = "StageStart";
            yield return overlay.ShowAndWait(st.name,
                $"締切まで {st.days}日\n入稿料 {st.fee:N0}円\n\n原稿を100%にして、入稿料を用意しよう！", "はじめる");

            while (true)
            {
                // ① 行動選択（タイトルの曲。②-1 から戻ったら続きから）
                Phase = "Select";
                Bgm.Play(balance.titleBgm, balance.bgmVolume);
                chosen = null;
                menu.Show(State, balance);
                while (chosen == null || !IsAllowed(chosen.Value))
                {
                    if (chosen != null) chosen = null; // 選べない行動は受け付けない
                    yield return null;
                }
                menu.Hide();

                // ② 行動結果（幕間イベントは turn:2 以降）
                Phase = "Result";
                var a = chosen.Value;
                if (a == ActionType.Draw)
                {
                    // ②-1 だけは外部素材の専用画面に切り替える
                    tempScreen.SetActive(false);
                    drawScene.hud.Bind(State, true);
                    yield return drawScene.Run(State, balance, rng, null);
                    tempScreen.SetActive(true);
                    hud.Bind(State, true);
                }
                else
                    yield return simpleResult.Run(a, State, balance, rng, null);

                // 入稿判定
                if (State.CanSubmit)
                {
                    State.AddMoney(-st.fee);
                    Phase = "StageClear";
                    character.SetMode(CharacterAnimator.Mode.Happy);
                    int usedDays = st.days - State.daysLeft + 1;
                    int restDays = st.days - usedDays;
                    yield return overlay.ShowAndWait("入稿完了！",
                        $"{st.name} クリア\nかかった日数 {usedDays}日 / {st.days}日（残り {restDays}日）\n\n{CollectionText(index, restDays)}",
                        index + 1 < balance.stages.Count ? "次のステージへ" : "つぎへ");
                    result(true);
                    yield break;
                }

                State.daysLeft--;
                if (State.daysLeft <= 0)
                {
                    Phase = "Over";
                    character.SetMode(CharacterAnimator.Mode.Tired);
                    string why = !State.ProgressDone ? $"原稿が間に合わなかった…（進捗 {State.ProgressPercent}%）" : "入稿料が足りなかった…";
                    yield return overlay.ShowAndWait("締切を過ぎてしまった",
                        $"{why}\n\n（極道入稿は turn:2 で入れます）", "もう一度");
                    Inventory = inventoryAtStart;
                    result(false);
                    yield break;
                }
            }
        }

        /// <summary>ボタンを押したら汎用の効果音を鳴らす（エナドリ・カップ麺は自分の音があるので除く。コレクションの枠は押しても何も起きないので除く）。</summary>
        void HookButtonSe()
        {
            foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b == drawScene.boostButton || b == drawScene.ramenButton) continue;
                if (b.GetComponent<CollectionCard>() != null) continue;
                b.onClick.AddListener(() => SePlayer.Play(balance.seButton));
            }
        }

        void Update()
        {
            // 持ったことがあるアイテムを記録する（コレクションの一覧に出す）
            if (State == null) return;
            foreach (var id in State.inventory.All()) CollectionBook.Add(CollectionBook.ItemKey(id));
        }

        bool IsAllowed(ActionType a) => !menu.ShopOpen && ActionLogic.CanDo(a, State, balance);

        /// <summary>入稿したときのコレクション。手に入れたものを足し、表示の文を返す（初めてのものに NEW）。</summary>
        string CollectionText(int stage, int restDays)
        {
            var sb = new System.Text.StringBuilder("手に入れたもの");
            string next = null;
            foreach (var c in balance.collection)
            {
                if (c.stage != stage) continue;
                if (restDays >= c.minDaysLeft)
                {
                    bool isNew = CollectionBook.Add(c.id);
                    sb.Append("\n・").Append(c.name).Append(isNew ? "  <color=#D83A5A>NEW</color>" : "");
                }
                else if (next == null) next = $"<size=28>残り {c.minDaysLeft}日以上で入稿すると、もう1つ手に入る</size>";
            }
            if (next != null) sb.Append("\n").Append(next);
            return sb.ToString();
        }

        /// <summary>全ステージクリアの画面に出すコレクションの一覧（まだのものは ？？？）。</summary>
        string CollectionListText()
        {
            var sb = new System.Text.StringBuilder($"<size=30>コレクション {CollectionBook.Count} / {balance.collection.Count}</size><size=24>");
            foreach (var c in balance.collection)
                sb.Append("\n").Append(CollectionBook.Has(c.id) ? c.name : "？？？");
            return sb.Append("</size>").ToString();
        }

        // ---- テスト用（CLI の script eval から呼ぶ） ----
        public void TestChoose(ActionType a) => chosen = a;
        public void TestPressOverlay() => overlay.Press();
        public void TestTitleStart() => title.PressStart();
        public void TestTitleCollection() => title.OpenCollection();
        public void TestOpenShop() => menu.OpenShop();
        public void TestCloseShop() => menu.shop.Close();
        public bool TestBuy(ItemId id) => menu.shop.Buy(id);
    }
}
