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

        [Header("行動選択のスマホ（なくてもよい。2026-12-11）")]
        [Tooltip("カレンダーのマス Day01〜Day16 の親。各マスの Cross（過ぎた日）・Today（今日）・Extra（延長中の今日）を出し入れする")]
        public Transform calendarDays;
        [Tooltip("残りの日数が少ないとき、日数の数字の色を変える")]
        public bool useLowDaysColor;
        [Tooltip("残りがこの日数以下で色を変える")]
        public int lowDaysThreshold = 3;
        public Color lowDaysColor = new Color32(0xA0, 0x14, 0x1E, 0xFF);
        Color normalDaysColor;
        bool daysColorKept;
        int shownToday = -1;

        /// <summary>
        /// ②-1 の数字の演出（2026-12-08、Litasan）。true のとき、やる気・体力の増減は文言なしの数字（NumberPop）で見せる。
        /// DrawScene がプレイ中に入れる（プレハブの値は変えない）。
        /// </summary>
        [System.NonSerialized] public bool numberStyle;
        [System.NonSerialized] public TMP_FontAsset numberFont;
        [System.NonSerialized] public float numberSize = 60f;
        [System.NonSerialized] public Vector2 numberOffset = new Vector2(-30f, 0f);
        [System.NonSerialized] public NumberPop.Style numberPopStyle;
        [System.NonSerialized] public NumberPop.Bubbles numberBubbles;
        NumberPop motivationPop, staminaPop;

        GameState s;
        string shownInventory;
        float shownMot, shownSta, shownProg, shownMoney;
        const float Speed = 4f;

        public void Bind(GameState state, bool instant)
        {
            s = state;
            shownToday = -1;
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
            if (useLowDaysColor)
            {
                if (!daysColorKept) { normalDaysColor = daysNumber.color; daysColorKept = true; }
                daysNumber.color = s.daysLeft <= lowDaysThreshold ? lowDaysColor : normalDaysColor;
            }
            if (calendarDays) RefreshCalendar();
            // 進捗・所持金は ②-1 の画面には出さない（参照が空なら飛ばす）
            if (progressFill) progressFill.fillAmount = shownProg;
            int pct = Mathf.Abs(shownProg - s.Progress01) < 0.003f ? s.ProgressPercent : Mathf.FloorToInt(shownProg * 100f);
            if (progressText) progressText.text = string.Format(progressFormat, pct);
            if (moneyText) moneyText.text = $"{Mathf.RoundToInt(shownMoney):N0}"; // 「¥」はプレハブの別の文字（2026-12-11）
            if (inventoryText) RefreshInventory();
        }

        /// <summary>
        /// カレンダーの印（外部制作者さんの決まり、2026-12-11）。今日＝ステージの何日目か（最初の日が Day01）。
        /// 今日より前のマスに Cross。今日のマスは、入稿日（stage.days）までは Today、そのあと 15 日目までは Extra（極道入稿の延長）、16 日目（イベント当日）は何も出さない。
        /// </summary>
        void RefreshCalendar()
        {
            int today = s.stage.days - s.daysLeft + 1;
            if (today == shownToday) return;
            shownToday = today;
            for (int i = 0; i < calendarDays.childCount; i++)
            {
                var day = calendarDays.GetChild(i);
                if (!day.name.StartsWith("Day") || !int.TryParse(day.name.Substring(3), out int n)) continue; // マスの名前 Day01〜Day16 で何日目かを決める
                SetMark(day, "Cross", n < today);
                SetMark(day, "Today", n == today && n <= s.stage.days);
                SetMark(day, "Extra", n == today && n > s.stage.days && n <= 15);
            }
        }

        static void SetMark(Transform day, string name, bool on)
        {
            var t = day.Find(name);
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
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
            if (numberStyle)
            {
                // 同じ場所に前の数字が残っていたら消して、新しい数字に替える
                if (d.motivation != 0) motivationPop = Pop(motivationPop, motivationAnchor, d.motivation);
                if (d.stamina != 0) staminaPop = Pop(staminaPop, staminaAnchor, d.stamina);
            }
            else
            {
                if (d.motivation != 0) Float(motivationAnchor, $"やる気 {Signed(d.motivation)}", d.motivation > 0);
                if (d.stamina != 0) Float(staminaAnchor, $"体力 {Signed(d.stamina)}", d.stamina > 0);
            }
            if (d.money != 0) Float(moneyAnchor, $"{Signed(d.money, true)}円", d.money > 0);
            if (d.progressPercent != 0) Float(progressAnchor, $"進捗 {Signed(d.progressPercent)}%", d.progressPercent > 0);
        }

        NumberPop Pop(NumberPop old, RectTransform anchor, int value)
        {
            if (anchor == null) return old;
            if (old != null) Destroy(old.gameObject);
            return NumberPop.Show(anchor, value, numberFont, numberSize, numberOffset, numberPopStyle, numberBubbles);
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
