using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// デバッグの画面（行動選択の「デバッグ」から開く。2026-12-06、Litasan）。
    /// 切り替え（ON/OFF）と、やる気・体力・所持金を数字で入れる欄、来る通知の選択。
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        public Button noMotivationToggle;
        public Button noStaminaToggle;
        public Button forceEventToggle;
        public Button oshiDropToggle;
        [Tooltip("②-1 の動きのパターンを順に切り替える（試し）")]
        public Button beatToggle;
        [Tooltip("②-1 の数字の見せ方を順に切り替える（試し）")]
        public Button numberToggle;
        public TMP_InputField motivationInput;
        public TMP_InputField staminaInput;
        public TMP_InputField moneyInput;
        [Tooltip("来る通知：0＝ランダム、1〜＝GameBalance.suddenEvents の順")]
        public TMP_Dropdown eventDropdown;
        public Button backButton;
        [Tooltip("タイトルに戻る（シーンを読み直す。持ち物・ステージは最初から）")]
        public Button titleButton;
        [Tooltip("値を変えたら表示を合わせる HUD")]
        public Hud hud;

        GameState s;
        GameBalance b;

        void Awake()
        {
            noMotivationToggle.onClick.AddListener(() => { DebugSettings.noMotivationCost = !DebugSettings.noMotivationCost; Refresh(); });
            noStaminaToggle.onClick.AddListener(() => { DebugSettings.noStaminaCost = !DebugSettings.noStaminaCost; Refresh(); });
            forceEventToggle.onClick.AddListener(() => { DebugSettings.forceEvent = !DebugSettings.forceEvent; Refresh(); });
            oshiDropToggle.onClick.AddListener(() => { DebugSettings.oshiDropAlways = !DebugSettings.oshiDropAlways; Refresh(); });
            motivationInput.onEndEdit.AddListener(v => SetMotivation(v));
            staminaInput.onEndEdit.AddListener(v => SetStamina(v));
            moneyInput.onEndEdit.AddListener(v => SetMoney(v));
            eventDropdown.onValueChanged.AddListener(i => DebugSettings.forcedEventIndex = i - 1);
            backButton.onClick.AddListener(Close);
            if (numberToggle) numberToggle.onClick.AddListener(() => { DebugSettings.numberPattern = (NumberEffective(b) + 1) % NumberPop.StyleNames.Length; Refresh(); });
            if (beatToggle) beatToggle.onClick.AddListener(() => { DebugSettings.beatPattern = (BeatMotion.Effective(b) + 1) % BeatMotion.PatternNames.Length; Refresh(); });
            if (titleButton) titleButton.onClick.AddListener(BackToTitle);
        }

        public bool IsOpen => gameObject.activeSelf;

        public void Open(GameState state, GameBalance balance)
        {
            s = state; b = balance;
            var opts = new List<string> { "ランダム" };
            foreach (var e in b.suddenEvents) opts.Add(e.preview);
            eventDropdown.ClearOptions();
            eventDropdown.AddOptions(opts);
            eventDropdown.SetValueWithoutNotify(Mathf.Clamp(DebugSettings.forcedEventIndex + 1, 0, opts.Count - 1));
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() => gameObject.SetActive(false);

        /// <summary>タイトルに戻る（全ステージクリアの「最初から」と同じ。コレクションとデバッグの設定は残る）。</summary>
        public void BackToTitle()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }

        public void SetMotivation(string v) { if (int.TryParse(v, out int n)) s.motivation = Mathf.Clamp(n, 0, b.maxMotivation); Refresh(); }
        public void SetStamina(string v) { if (int.TryParse(v, out int n)) s.stamina = Mathf.Clamp(n, 0, b.maxStamina); Refresh(); }
        public void SetMoney(string v) { if (int.TryParse(v, out int n)) s.money = Mathf.Max(0, n); Refresh(); }

        void Refresh()
        {
            SetLabel(noMotivationToggle, "やる気が減らない", DebugSettings.noMotivationCost);
            SetLabel(noStaminaToggle, "体力が減らない", DebugSettings.noStaminaCost);
            SetLabel(forceEventToggle, "スマホの通知が必ず来る", DebugSettings.forceEvent);
            SetLabel(oshiDropToggle, "推し活（強）で必ずアイテム", DebugSettings.oshiDropAlways);
            if (numberToggle)
            {
                int m = NumberEffective(b);
                bool isDef = b != null && m == b.numberPattern;
                numberToggle.GetComponentInChildren<TMP_Text>().text = $"数字：{(isDef ? NumberPop.StyleNames[m] : "<color=#D83A5A>" + NumberPop.StyleNames[m] + "</color>")}";
            }
            if (beatToggle)
            {
                int n = BeatMotion.Effective(b);
                bool isDefault = b != null && n == b.drawMotionPattern;
                beatToggle.GetComponentInChildren<TMP_Text>().text = $"②-1 の動き：{(isDefault ? BeatMotion.PatternNames[n] + "（本採用）" : "<color=#D83A5A>" + BeatMotion.PatternNames[n] + "</color>")}";
            }
            if (s == null) return;
            motivationInput.SetTextWithoutNotify(s.motivation.ToString());
            staminaInput.SetTextWithoutNotify(s.stamina.ToString());
            moneyInput.SetTextWithoutNotify(s.money.ToString());
            if (hud) hud.Bind(s, true);
        }

        static int NumberEffective(GameBalance b) =>
            Mathf.Clamp(DebugSettings.numberPattern >= 0 ? DebugSettings.numberPattern : b != null ? b.numberPattern : 0, 0, NumberPop.StyleNames.Length - 1);

        static void SetLabel(Button b, string name, bool on) =>
            b.GetComponentInChildren<TMP_Text>().text = $"{name}：{(on ? "<color=#D83A5A>ON</color>" : "OFF")}";
    }
}
