using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>②-1 のあとの「今日の成果」。やる気・体力・所持金・進捗の増減を順に見せる（仮素材）。</summary>
    public class DayResult : MonoBehaviour
    {
        public struct Snapshot
        {
            public int motivation, stamina, money, progress;
            public static Snapshot Of(GameState s) => new Snapshot
            {
                motivation = s.motivation, stamina = s.stamina, money = s.money, progress = s.ProgressPercent,
            };
        }

        public TMP_Text[] values = new TMP_Text[4];  // やる気・体力・所持金・進捗の「前 → 後」
        public TMP_Text[] deltas = new TMP_Text[4];  // 増減
        public TMP_Text note;
        public Button nextButton;
        public float rowInterval = 0.35f;
        public float countTime = 0.5f;

        static readonly Color Up = new Color32(0xD8, 0x3A, 0x5A, 255);
        static readonly Color Down = new Color32(0x3A, 0x5A, 0xB8, 255);
        static readonly Color Zero = new Color32(0x9A, 0x8A, 0x84, 255);

        bool pressed;

        void Awake() => nextButton.onClick.AddListener(() => pressed = true);

        public void Press() => pressed = true;

        public IEnumerator Show(Snapshot before, Snapshot after, string noteText, AudioClip revealSe = null)
        {
            pressed = false;
            gameObject.SetActive(true);
            var from = new[] { before.motivation, before.stamina, before.money, before.progress };
            var to = new[] { after.motivation, after.stamina, after.money, after.progress };
            for (int i = 0; i < 4; i++) { values[i].text = ""; deltas[i].text = ""; }
            note.text = "";
            nextButton.gameObject.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                float t = 0;
                while (t < countTime && !pressed)
                {
                    t += Time.deltaTime;
                    int v = Mathf.RoundToInt(Mathf.Lerp(from[i], to[i], Mathf.Clamp01(t / countTime)));
                    values[i].text = Format(i, from[i]) + "  →  " + Format(i, v);
                    yield return null;
                }
                values[i].text = Format(i, from[i]) + "  →  " + Format(i, to[i]);
                int d = to[i] - from[i];
                deltas[i].text = d == 0 ? "±0" : (d > 0 ? "+" : "−") + Format(i, Mathf.Abs(d));
                deltas[i].color = d > 0 ? Up : d < 0 ? Down : Zero;
                if (!pressed) yield return new WaitForSeconds(rowInterval);
            }
            note.text = noteText ?? "";
            SePlayer.Play(revealSe); // 全部の数字が出たところで鳴らす（体調を崩したかどうかで音を変える）
            pressed = false;
            nextButton.gameObject.SetActive(true);
            while (!pressed) yield return null;
            gameObject.SetActive(false);
        }

        static string Format(int row, int v) => row switch
        {
            2 => $"{v:N0}円",
            3 => $"{v}%",
            _ => v.ToString(),
        };
    }
}
