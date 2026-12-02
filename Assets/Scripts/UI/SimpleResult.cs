using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Dojin
{
    /// <summary>原稿以外の行動の結果（仮の演出）。キャラのセリフと数値の変化だけ見せる。</summary>
    public class SimpleResult : MonoBehaviour
    {
        public Hud hud;
        public CharacterAnimator character;
        public TMP_Text caption;
        public GameObject playerBubble;
        public TMP_Text playerBubbleText;
        public float duration = 2.6f;

        public IEnumerator Run(ActionType a, GameState s, GameBalance b, System.Random rng, Action<Delta> onDone)
        {
            gameObject.SetActive(true);
            caption.text = ActionLogic.Label(a);
            var d = ActionLogic.ResolveOther(a, s, b, rng);
            playerBubbleText.text = a switch
            {
                ActionType.Rest => "ふぁ～、よく寝た…",
                ActionType.Oshi => "推しは今日も尊い…！",
                ActionType.OshiStrong => d.money < 0 ? "グッズ全部買っちゃった…！" : "ライブ最高だった…！！",
                ActionType.Job => "おつかれさまでした～",
                ActionType.SickRest => "おとなしく寝てよう…",
                _ => "",
            };
            playerBubble.SetActive(true);
            character.SetMode(a == ActionType.SickRest || a == ActionType.Job ? CharacterAnimator.Mode.Tired : CharacterAnimator.Mode.Happy);
            yield return new WaitForSeconds(0.4f);
            hud.ShowDelta(d);
            yield return new WaitForSeconds(duration);
            character.SetMode(CharacterAnimator.Mode.Idle);
            playerBubble.SetActive(false);
            gameObject.SetActive(false);
            onDone?.Invoke(d);
        }
    }
}
