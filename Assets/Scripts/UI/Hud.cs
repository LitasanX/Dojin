using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>やる気ゲージ・ハート・カレンダー・進捗・所持金の表示。値はなめらかに追いかける。</summary>
    public class Hud : MonoBehaviour
    {
        public Image motivationFill;
        [Tooltip("やる気ゲージの色（左＝やる気0、右＝満タン）。空なら色を変えない")]
        public Gradient motivationGradient;
        public bool useMotivationGradient;
        public Image[] heartFills;      // 5個。1つにつき体力2
        public TMP_Text daysNumber;
        public Image progressFill;
        public TMP_Text progressText;
        public TMP_Text moneyText;
        public TMP_Text feeText;
        [Tooltip("持ち物の一覧（なくてもよい。②-1 には出さない）")]
        public TMP_Text inventoryText;
        public RectTransform motivationAnchor, staminaAnchor, moneyAnchor, progressAnchor;
        public FloatText floatTemplate;
        [Tooltip("進捗の文字。{0} に％の数字が入る")]
        public string progressFormat = "進捗 {0}%";

        GameState s;
        string shownInventory;
        float shownMot, shownSta, shownProg, shownMoney;
        const float Speed = 4f;

        public void Bind(GameState state, bool instant)
        {
            s = state;
            if (instant)
            {
                shownMot = s.motivation; shownSta = s.stamina; shownProg = s.Progress01; shownMoney = s.money;
            }
            if (feeText) feeText.text = $"入稿料 {s.stage.fee:N0}円";
            Refresh();
        }

        void Update()
        {
            if (s == null) return;
            float k = 1f - Mathf.Exp(-Speed * Time.deltaTime);
            shownMot = Mathf.Lerp(shownMot, s.motivation, k);
            shownSta = Mathf.Lerp(shownSta, s.stamina, k);
            shownProg = Mathf.Lerp(shownProg, s.Progress01, k);
            shownMoney = Mathf.Lerp(shownMoney, s.money, k);
            if (Mathf.Abs(shownMoney - s.money) < 1f) shownMoney = s.money;
            Refresh();
        }

        void Refresh()
        {
            motivationFill.fillAmount = shownMot / 100f;
            if (useMotivationGradient) motivationFill.color = motivationGradient.Evaluate(motivationFill.fillAmount); // やる気が減ると赤→青
            float sta = Mathf.Round(shownSta * 2f) / 2f;
            for (int i = 0; i < heartFills.Length; i++)
                heartFills[i].fillAmount = Mathf.Clamp(sta - i * 2f, 0f, 2f) / 2f;
            daysNumber.text = Mathf.Max(0, s.daysLeft).ToString();
            // 進捗・所持金は ②-1 の画面には出さない（参照が空なら飛ばす）
            if (progressFill) progressFill.fillAmount = shownProg;
            int pct = Mathf.Abs(shownProg - s.Progress01) < 0.003f ? s.ProgressPercent : Mathf.FloorToInt(shownProg * 100f);
            if (progressText) progressText.text = string.Format(progressFormat, pct);
            if (moneyText) moneyText.text = $"{Mathf.RoundToInt(shownMoney):N0}円";
            if (inventoryText) RefreshInventory();
        }

        void RefreshInventory()
        {
            var b = GameFlow.Instance != null ? GameFlow.Instance.balance : null;
            if (b == null || s.inventory == null) return;
            var sb = new System.Text.StringBuilder();
            foreach (var id in s.inventory.All())
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("・").Append(b.Item(id).name);
            }
            string text = sb.Length > 0 ? sb.ToString() : "なし";
            if (text == shownInventory) return;
            shownInventory = text;
            inventoryText.text = text;
        }

        /// <summary>変化量を各表示のそばに浮かべる。</summary>
        public void ShowDelta(Delta d)
        {
            if (d.motivation != 0) Float(motivationAnchor, $"やる気 {Signed(d.motivation)}", d.motivation > 0);
            if (d.stamina != 0) Float(staminaAnchor, $"体力 {Signed(d.stamina)}", d.stamina > 0);
            if (d.money != 0) Float(moneyAnchor, $"{Signed(d.money, true)}円", d.money > 0);
            if (d.progressPercent != 0) Float(progressAnchor, $"進捗 {Signed(d.progressPercent)}%", d.progressPercent > 0);
        }

        static string Signed(int v, bool money = false) => (v > 0 ? "+" : "") + (money ? v.ToString("N0") : v.ToString());

        public void Float(RectTransform anchor, string text, bool good)
        {
            if (anchor == null) return;
            var f = Instantiate(floatTemplate, anchor);
            f.gameObject.SetActive(true);
            f.Play(text, good ? new Color32(0xD8, 0x3A, 0x5A, 255) : new Color32(0x3A, 0x5A, 0xB8, 255));
        }
    }
}
