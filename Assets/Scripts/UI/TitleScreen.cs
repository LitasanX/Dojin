using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// タイトル画面（turn:2、2026-12-06、Litasan。仮素材）。起動するとここから始まる。
    /// ゲームスタート → 行動選択へ。コレクション → 手に入れたことがあるものの一覧。
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        public Button startButton;
        public Button collectionButton;
        public CollectionPanel collectionPanel;

        bool started;

        void Awake()
        {
            startButton.onClick.AddListener(PressStart);
            collectionButton.onClick.AddListener(OpenCollection);
        }

        public IEnumerator Run(GameBalance balance)
        {
            started = false;
            gameObject.SetActive(true);
            collectionPanel.Init(balance);
            collectionPanel.gameObject.SetActive(false);
            while (!started) yield return null;
            gameObject.SetActive(false);
        }

        public void PressStart()
        {
            if (collectionPanel.gameObject.activeSelf) return;
            started = true;
        }

        public void OpenCollection() => collectionPanel.Open();
    }
}
