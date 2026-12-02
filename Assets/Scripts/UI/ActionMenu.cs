using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>行動選択の一覧。カーソルを合わせたときだけ説明を出す。</summary>
    public class ActionMenu : MonoBehaviour
    {
        public ActionButton[] buttons;   // ActionType の順
        public TMP_Text hintText;
        public TMP_Text headerText;

        public event Action<ActionType> Chosen;

        void Awake()
        {
            foreach (var b in buttons)
            {
                var btn = b;
                btn.button.onClick.AddListener(() => Chosen?.Invoke(btn.action));
                btn.menu = this;
            }
        }

        public void Show(GameState s)
        {
            gameObject.SetActive(true);
            hintText.text = "";
            foreach (var b in buttons)
            {
                bool visible = s.sick ? b.action == ActionType.SickRest : b.action != ActionType.SickRest;
                b.gameObject.SetActive(visible);
                b.button.interactable = !(b.action == ActionType.Draw && s.ProgressDone);
            }
            if (s.sick) headerText.text = "体調を崩してしまった…";
            else if (s.ProgressDone) headerText.text = "原稿は完成！ あとは入稿料を用意しよう";
            else headerText.text = "今日はなにをする？";
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetHint(ActionType? a) => hintText.text = a.HasValue ? ActionLogic.Hint(a.Value) : "";
    }
}
