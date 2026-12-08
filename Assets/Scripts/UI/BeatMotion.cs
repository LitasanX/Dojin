using System.Collections.Generic;
using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// ②-1 のキャラ以外の要素を、拍（BPM）に合わせてゆるく動かし続ける試し（2026-12-08、Litasan）。
    /// DrawScene がプレイ中に自分の GameObject に付ける（DrawScreen プレハブは変えない）。
    /// パターンはデバッグから切り替える（DebugSettings.beatPattern）。数値は GameBalance の「②-1 の拍の動き」。
    /// 動かす要素は名前で探す（見つからないものは飛ばす）。グループ（やる気ゲージの5枚、カレンダー）は1つのかたまりとして動かす。
    /// Animator（アイテムのボタン）は子の Art を動かすので、ここではその親（ボタン）を動かす。影（SilhouetteShadow）は親の動きを写すので付いてくる。
    /// </summary>
    [DefaultExecutionOrder(-50)] // 影（SilhouetteShadow）が写す前に動かす
    public class BeatMotion : MonoBehaviour
    {
        public enum Pattern { None, StretchX, Pulse, Dance, ItemsOnly, ItemsTurns, ItemsPulse }

        public static readonly string[] PatternNames =
        {
            "なし", "左右に伸び縮み", "拡縮", "ダンス",
            "4：アイテムだけダンス", "5：アイテムダンス＋順番に左右（机も）", "6：アイテムダンス＋拡縮",
        };

        /// <summary>動かすものの役。パターンごとに、役で動き方を変える。</summary>
        enum Role { Gauge, Heart, Bubble, Calendar, Item, Desk }

        enum Motion { None, StretchX, Pulse, Dance }

        /// <summary>動かすもの。1行が1つのかたまり（"/" は子をたどる、"," で並べたものは一緒に動く）。</summary>
        static readonly (Role role, string paths)[] Targets =
        {
            (Role.Gauge, "HUD/100gauge_sita,HUD/100gauge_color,HUD/100gauge_dot,HUD/100gauge_waku,HUD/100gauge_highlight"),
            (Role.Heart, "HUD/Heart0"), (Role.Heart, "HUD/Heart1"), (Role.Heart, "HUD/Heart2"), (Role.Heart, "HUD/Heart3"), (Role.Heart, "HUD/Heart4"),
            (Role.Bubble, "textwind01"), (Role.Bubble, "textwind02"),
            (Role.Calendar, "Calendar"),
            (Role.Item, "item_drink"), (Role.Item, "item_cap"),
            (Role.Desk, "Character/table"), // 机・モニター・タブレットは1枚の絵（別々には動かせない）。パターン5だけで動かす
        };

        class Member { public RectTransform rt; public Vector3 pos; public Vector3 scale; public Quaternion rot; public RectTransform text; public Vector3 textScale; }
        class Group { public Role role; public int heart = -1; public UnityEngine.UI.Button button; public List<Member> members = new List<Member>(); public Vector2 center, bottom; }

        public GameBalance balance;
        [Tooltip("やる気・体力の変化を見る（ゲージが変わったら拡縮する）")]
        public GameState state;

        readonly List<Group> groups = new List<Group>();
        Pattern applied = Pattern.None;
        float startTime;
        int lastMotivation = -1, lastStamina = -1;
        const int Hearts = 5;
        float gaugeKick = -99;                  // 変化が起きた時刻（unscaledTime）
        bool gaugeUp;                           // 増えた（true）か減った（false）か
        readonly float[] heartKick = { -99, -99, -99, -99, -99 }; // ハートは1個ずつ（中身が変わったハートだけ動く。2026-12-08、Litasan）
        readonly bool[] heartUp = new bool[Hearts];

        /// <summary>テスト用：変化の動きの最大値（ゲージ・ハート別。[0]＝大きさ、[1]＝傾きの大きさ）。</summary>
        public static readonly float[] TestPeakGauge = new float[2];
        /// <summary>テスト用：ハート1個ずつの最大値（[i*2]＝大きさ、[i*2+1]＝傾きの大きさ）。</summary>
        public static readonly float[] TestPeakHeart = new float[10];

        Pattern Current => (Pattern)Effective(balance);

        /// <summary>今の動きの番号（デバッグで選んでいなければ GameBalance の本採用の動き）。</summary>
        public static int Effective(GameBalance b)
        {
            int n = DebugSettings.beatPattern >= 0 ? DebugSettings.beatPattern : b != null ? b.drawMotionPattern : 0;
            return Mathf.Clamp(n, 0, PatternNames.Length - 1);
        }

        void OnDisable() => Restore();

        void LateUpdate()
        {
            var p = Current;
            if (p != applied)
            {
                Restore();
                applied = p;
                if (p != Pattern.None) Capture();
                startTime = Time.unscaledTime;
            }
            WatchGauges();
            if (p == Pattern.None || balance == null) return;

            // 拍は BGM に合わせる（通知で時間が止まっても曲は流れているので、止めない）。曲がなければ beatBpm で数える
            float beat, bpm;
            var bgm = GameFlow.Instance != null ? GameFlow.Instance.Bgm : null;
            if (bgm != null && balance.drawBgm != null && bgm.Current == balance.drawBgm)
            {
                bpm = balance.drawBgmBpm;
                beat = (float)((bgm.MusicTime - balance.drawBgmFirstBeat) * bpm / 60.0);
            }
            else
            {
                bpm = balance.beatBpm;
                beat = (Time.unscaledTime - startTime) * bpm / 60f;
            }
            float beatLen = 60f / Mathf.Max(1f, bpm);

            foreach (var g in groups)
            {
                var motion = MotionOf(p, g.role, beat);
                // エナドリ・カップ麺は、使ったら（押せなくなったら）止める（2026-12-08、Litasan）
                if (g.role == Role.Item && g.button != null && !g.button.interactable) motion = Motion.None;
                GetPose(motion, beat, out var scale, out float angle, out bool fromBottom);
                if (g.role == Role.Desk) fromBottom = true; // 机は床から浮かないよう、足元を軸に
                // ゲージ（やる気・ハート）は、値が変わったときに動く（パターン4〜6。2026-12-08、Litasan）：増えたら拡大、減ったら斜めに少し揺れる
                if (p >= Pattern.ItemsOnly && (g.role == Role.Gauge || g.role == Role.Heart))
                {
                    bool gauge = g.role == Role.Gauge;
                    int hi = Mathf.Clamp(g.heart, 0, Hearts - 1);
                    float since = Time.unscaledTime - (gauge ? gaugeKick : heartKick[hi]);
                    if (since >= 0 && since < beatLen)
                    {
                        float u = since / beatLen;
                        if (gauge ? gaugeUp : heartUp[hi]) scale *= 1f + balance.gaugeChangePulse * Pulse(u);
                        else angle += balance.gaugeMinusShake * Mathf.Sin(u * Mathf.PI * 2f * 2.5f) * (1f - u); // 2往復半で小さくなって止まる
                        var peak = gauge ? TestPeakGauge : TestPeakHeart;
                        int pi = gauge ? 0 : hi * 2;
                        peak[pi] = Mathf.Max(peak[pi], scale.x); peak[pi + 1] = Mathf.Max(peak[pi + 1], Mathf.Abs(angle));
                    }
                }
                Apply(g, scale, angle, fromBottom);
            }
        }

        /// <summary>パターンと役から、今の拍での動きを決める。</summary>
        static Motion MotionOf(Pattern p, Role role, float beat)
        {
            if (role == Role.Desk && p != Pattern.ItemsTurns) return Motion.None; // 机はパターン5だけ（2026-12-08、Litasan）
            switch (p)
            {
                case Pattern.StretchX: return Motion.StretchX;
                case Pattern.Pulse: return Motion.Pulse;
                case Pattern.Dance: return Motion.Dance;
                case Pattern.ItemsOnly:
                    return role == Role.Item ? Motion.Dance : Motion.None;
                case Pattern.ItemsTurns:
                {
                    // ゲージ → ハート → ふきだし → カレンダー → 机とモニター の順に、自分の拍だけ左右に伸び縮み（5拍で1周）
                    if (role == Role.Item) return Motion.Dance;
                    int slot = role == Role.Gauge ? 0 : role == Role.Heart ? 1 : role == Role.Bubble ? 2 : role == Role.Calendar ? 3 : 4;
                    int i = ((Mathf.FloorToInt(beat) % 5) + 5) % 5;
                    return i == slot ? Motion.StretchX : Motion.None;
                }
                case Pattern.ItemsPulse:
                    if (role == Role.Item) return Motion.Dance;
                    return role == Role.Bubble || role == Role.Calendar ? Motion.Pulse : Motion.None;
            }
            return Motion.None;
        }

        void WatchGauges()
        {
            if (state == null) return;
            if (lastMotivation >= 0 && state.motivation != lastMotivation) { gaugeKick = Time.unscaledTime; gaugeUp = state.motivation > lastMotivation; }
            if (lastStamina >= 0 && state.stamina != lastStamina)
            {
                // ハート1個は体力2。中身（0〜2）が変わったハートだけ動かす
                for (int i = 0; i < Hearts; i++)
                {
                    int before = Mathf.Clamp(lastStamina - i * 2, 0, 2), after = Mathf.Clamp(state.stamina - i * 2, 0, 2);
                    if (before == after) continue;
                    heartKick[i] = Time.unscaledTime;
                    heartUp[i] = after > before;
                }
            }
            lastMotivation = state.motivation;
            lastStamina = state.stamina;
        }

        /// <summary>原稿を始めるとき（前の日の値で拡縮しないよう、今の値から見る）。</summary>
        public void Begin(GameBalance b, GameState s)
        {
            balance = b; state = s;
            lastMotivation = s.motivation; lastStamina = s.stamina;
            gaugeKick = -99;
            for (int i = 0; i < Hearts; i++) heartKick[i] = -99;
        }

        void Apply(Group g, Vector2 scale, float angle, bool fromBottom)
        {
            var rot = Quaternion.Euler(0, 0, angle);
            Vector2 a = fromBottom ? g.bottom : g.center;
            foreach (var m in g.members)
            {
                if (m.rt == null) continue;
                Vector2 d = (Vector2)m.pos - a;
                Vector2 nd = rot * new Vector2(d.x * scale.x, d.y * scale.y);
                m.rt.localPosition = new Vector3(a.x + nd.x, a.y + nd.y, m.pos.z);
                m.rt.localScale = new Vector3(m.scale.x * scale.x, m.scale.y * scale.y, m.scale.z);
                m.rt.localRotation = rot * m.rot;
                // ふきだしの中の文字は伸び縮みさせない（2026-12-08、Litasan）
                if (m.text != null) m.text.localScale = new Vector3(m.textScale.x / scale.x, m.textScale.y / scale.y, m.textScale.z);
            }
        }

        /// <summary>拍の位置（beat、1拍＝1）から、その瞬間の大きさ・傾きを出す。</summary>
        void GetPose(Motion p, float beat, out Vector2 scale, out float angle, out bool fromBottom)
        {
            var b = balance;
            float frac = beat - Mathf.Floor(beat);
            scale = Vector2.one; angle = 0; fromBottom = false;
            switch (p)
            {
                case Motion.StretchX:
                {
                    float k = Pulse(frac);
                    scale = new Vector2(1f + b.beatStretchX * k, 1f - b.beatStretchX * 0.4f * k);
                    break;
                }
                case Motion.Pulse:
                {
                    float k = Pulse(frac);
                    scale = Vector2.one * (1f + b.beatPulse * k);
                    break;
                }
                case Motion.Dance:
                {
                    // 4拍（1小節）で1周：右に傾いて伸びる → 潰れる → 左に傾いて伸びる → 潰れる（2026-12-08、Litasan：「戻る」はなくし、潰れから戻りながら次の傾きへつなぐ）
                    fromBottom = true;
                    int i = ((Mathf.FloorToInt(beat) % 4) + 4) % 4;
                    float t = EaseOut(Mathf.Clamp01(frac / 0.6f)); // 拍の頭で素早く次の形へ
                    DancePose((i + 3) % 4, out var s0, out float a0);
                    DancePose(i, out var s1, out float a1);
                    scale = Vector2.LerpUnclamped(s0, s1, t);
                    angle = Mathf.LerpUnclamped(a0, a1, t);
                    break;
                }
            }
        }

        /// <summary>ダンスの4つの形（n 拍目に向かう形）。</summary>
        void DancePose(int n, out Vector2 scale, out float angle)
        {
            var b = balance;
            var lean = new Vector2(1f - b.beatDanceStretch * 0.5f, 1f + b.beatDanceStretch);
            var squash = new Vector2(1f + b.beatDanceSquash * 0.7f, 1f - b.beatDanceSquash);
            switch (n)
            {
                case 0: scale = lean; angle = -b.beatDanceLean; break;   // 斜め右に伸びる
                case 1: scale = squash; angle = 0; break;                // 軽く潰れる
                case 2: scale = lean; angle = b.beatDanceLean; break;    // 斜め左に伸びる
                default: scale = squash; angle = 0; break;               // 軽く潰れる
            }
        }

        /// <summary>拍の頭でふくらみ、次の拍までにゆっくり戻る（0〜1）。</summary>
        static float Pulse(float frac)
        {
            const float attack = 0.15f;
            if (frac < attack) return EaseOut(frac / attack);
            float t = (frac - attack) / (1f - attack);
            return 1f - t * t * (3f - 2f * t);
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        void Capture()
        {
            groups.Clear();
            Canvas.ForceUpdateCanvases(); // 出したばかりの画面でも位置が合っているように
            foreach (var (role, line) in Targets)
            {
                var g = new Group { role = role };
                if (role == Role.Heart && int.TryParse(line.Substring(line.Length - 1), out int hn)) g.heart = hn; // "HUD/HeartN" の N
                if (role == Role.Item) g.button = (transform.Find(line) as RectTransform)?.GetComponent<UnityEngine.UI.Button>();
                foreach (var path in line.Split(','))
                {
                    var t = transform.Find(path) as RectTransform;
                    if (t == null) continue;
                    var m = new Member { rt = t, pos = t.localPosition, scale = t.localScale, rot = t.localRotation };
                    if (t.name.StartsWith("textwind") && t.Find("Text") is RectTransform tx) { m.text = tx; m.textScale = tx.localScale; }
                    g.members.Add(m);
                }
                if (g.members.Count == 0) continue;
                // かたまりの外形（親の座標）：子も含めて測る
                var parent = g.members[0].rt.parent;
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = new Vector2(float.MinValue, float.MinValue);
                var corners = new Vector3[4];
                // 絵（Graphic）の範囲だけで測る（ハートなどは外枠が画面いっぱいの大きさなので、外枠は使わない）
                foreach (var m in g.members)
                    foreach (var gr in m.rt.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    {
                        var r = gr.rectTransform;
                        if (r.rect.width <= 0 || r.rect.height <= 0) continue;
                        r.GetWorldCorners(corners);
                        foreach (var c in corners)
                        {
                            Vector2 lp = parent.InverseTransformPoint(c);
                            min = Vector2.Min(min, lp); max = Vector2.Max(max, lp);
                        }
                    }
                if (min.x > max.x) { min = max = (Vector2)g.members[0].pos; }
                g.center = (min + max) * 0.5f;
                g.bottom = new Vector2(g.center.x, min.y);
                groups.Add(g);
            }
        }

        void Restore()
        {
            foreach (var g in groups)
                foreach (var m in g.members)
                {
                    if (m.rt == null) continue;
                    m.rt.localPosition = m.pos; m.rt.localScale = m.scale; m.rt.localRotation = m.rot;
                    if (m.text != null) m.text.localScale = m.textScale;
                }
            groups.Clear();
            applied = Pattern.None;
        }
    }
}
