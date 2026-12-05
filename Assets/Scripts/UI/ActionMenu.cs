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

        public event Action<ActionType> Chosen;

        GameState s;
        GameBalance b;

        public bool ShopOpen => shop != null && shop.gameObject.activeSelf;

        void Awake()
        {
            foreach (var btn in buttons)
            {
                var ab = btn;
                ab.button.onClick.AddListener(() => Chosen?.Invoke(ab.action));
                ab.menu = this;
            }
            if (shopButton) shopButton.onClick.AddListener(OpenShop);
            if (shop) shop.Closed += Refresh;
        }

        public void Show(GameState state, GameBalance balance)
        {
            s = state; b = balance;
            gameObject.SetActive(true);
            if (shop) shop.gameObject.SetActive(false);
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

        public void OpenShop()
        {
            if (shop == null || s == null || !gameObject.activeSelf) return;
            hintText.text = "";
            shop.Open(s, b);
        }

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
