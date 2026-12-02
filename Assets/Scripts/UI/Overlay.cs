using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>ステージ開始・リザルト・期限切れなどの仮の全画面パネル。</summary>
    public class Overlay : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text body;
        public Button button;
        public TMP_Text buttonLabel;

        bool pressed;

        void Awake() => button.onClick.AddListener(() => pressed = true);

        public IEnumerator ShowAndWait(string titleText, string bodyText, string buttonText)
        {
            title.text = titleText;
            body.text = bodyText;
            buttonLabel.text = buttonText;
            pressed = false;
            gameObject.SetActive(true);
            while (!pressed) yield return null;
            gameObject.SetActive(false);
        }

        /// <summary>テスト用：ボタンを押したことにする。</summary>
        public void Press() => pressed = true;
    }
}
