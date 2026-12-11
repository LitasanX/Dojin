using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>行動選択の一覧。カーソルを合わせたときだけ説明を出す。「買い物」は日を進めずにこの中で終わる。</summary>
    public class ActionMenu : MonoBehaviour
    {
        public ActionButton[] buttons;   // ActionType の順
        public TMP_Text hintText;
        public TMP_Text headerText;
        [Tooltip("買い物を開くボタン（日は進まない）")]
        public Button shopButton;
        public ShopPanel shop;
        [Tooltip("デバッグの画面を開くボタン（Editor と開発ビルドだけ出す）")]
        public Button debugButton;
        public DebugPanel debugPanel;
        [Tooltip("行動を押してから結果へ進むまでの待ち（秒、実時間）。ボタンが縮む動きを見せる（2026-12-11、外部制作者さんの依頼）")]
        public float chooseDelay = 0.15f;

        public event Action<ActionType> Chosen;

        GameState s;
        GameBalance b;

        public bool ShopOpen => (shop != null && shop.gameObject.activeSelf) || (debugPanel != null && debugPanel.IsOpen);

        void Awake()
        {
            foreach (var btn in buttons)
            {
                var ab = btn;
                ab.button.onClick.AddListener(() => Choose(ab.action));
                ab.menu = this;
            }
            if (shopButton) shopButton.onClick.AddListener(OpenShop);
            if (shop) shop.Closed += Refresh;
            if (debugButton) debugButton.onClick.AddListener(OpenDebug);
        }

        public void Show(GameState state, GameBalance balance)
        {
            s = state; b = balance;
            choosing = false;
            SetInputBlocked(false);
            gameObject.SetActive(true);
            if (shop) shop.gameObject.SetActive(false);
            if (debugPanel) debugPanel.Close();
            if (debugButton) debugButton.gameObject.SetActive(DebugSettings.Enabled);
            Refresh();
        }

        void Refresh()
        {
            hintText.text = "";
            foreach (var ab in buttons)
            {
                bool visible = s.sick ? ab.action == ActionType.SickRest : ab.action != ActionType.SickRest;
                ab.gameObject.SetActive(visible);
                ab.button.interactable = ActionLogic.CanDo(ab.action, s, b);
            }
            if (s.sick) headerText.text = "体調を崩してしまった…";
            else if (s.ProgressDone) headerText.text = "原稿は完成！ あとは入稿料を用意しよう";
            else headerText.text = "今日はなにをする？";
        }

        bool choosing;

        /// <summary>押したボタンが縮むのを待ってから決める。待つ間はほかのボタンを受け付けない（見た目は変えない）。</summary>
        void Choose(ActionType a)
        {
            if (choosing) return;
            choosing = true;
            SetInputBlocked(true);
            StartCoroutine(ChooseLater(a));
        }

        System.Collections.IEnumerator ChooseLater(ActionType a)
        {
            if (chooseDelay > 0f) yield return new WaitForSecondsRealtime(chooseDelay);
            Chosen?.Invoke(a);
        }

        void SetInputBlocked(bool blocked)
        {
            var g = GetComponent<CanvasGroup>();
            if (g == null) g = gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = !blocked;
        }

        public void OpenShop()
        {
            if (shop == null || s == null || !gameObject.activeSelf) return;
            hintText.text = "";
            shop.Open(s, b);
        }

        public void OpenDebug()
        {
            if (debugPanel == null || s == null || !gameObject.activeSelf || !DebugSettings.Enabled) return;
            debugPanel.Open(s, b);
        }

        /// <summary>デバッグの画面を閉じたら、選べる行動を合わせ直す（やる気・体力を変えたとき）。</summary>
        void Update()
        {
            if (debugPanel != null && !debugPanel.IsOpen && debugWasOpen) Refresh();
            debugWasOpen = debugPanel != null && debugPanel.IsOpen;
        }

        bool debugWasOpen;

        public void Hide()
        {
            if (shop) shop.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public void SetHint(ActionType? a)
        {
            if (!a.HasValue || s == null) { hintText.text = ""; return; }
            hintText.text = ActionLogic.WhyNot(a.Value, s, b) ?? ActionLogic.Hint(a.Value);
        }
    }
}
