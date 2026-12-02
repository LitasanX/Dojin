using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 行動結果「原稿を描く」。10秒かけて描き、5秒で突発イベントを判定。
    /// 通知が来たら時間を止めて「見る／ムシ」を選ばせる。見たら中身を少し出したまま再開する。机の上の栄養ドリンクを押すとブースト。
    /// 描き終えたら「今日の成果」のリザルトを出す。
    /// </summary>
    public class DrawScene : MonoBehaviour
    {
        public Hud hud;
        public DrawCharacterRig character;
        public Button boostButton;      // 机の上の栄養ドリンク（item_drink）
        public Image boostImage;
        public Button ramenButton;      // 机の上のカップラーメン（item_cap）：体力を少し回復
        public Image ramenImage;
        public Button phoneButton;
        public RectTransform phoneRect;
        public GameObject phoneBubble;
        public TMP_Text phoneBubbleText;
        public GameObject playerBubble;
        public TMP_Text playerBubbleText;
        public GameObject playerBubbleHot;
        public TMP_Text playerBubbleHotText;
        [Tooltip("10秒の進み具合の表示（なくてもよい）")]
        public Image timerFill;
        [Header("通知の選択")]
        public Button viewButton;
        public Button skipButton;       // 画像の文字は「ムシ」
        public DayResult dayResult;
        [NonSerialized] public bool forceEventForTest;

        static readonly string[] LinesHigh = { "よし、描くぞ！", "このコマ、いい感じ！", "筆がのってきた！", "背景もこだわりたい…！" };
        static readonly string[] LinesMid = { "線がきまらない…", "ここの表情むずかしい…", "コツコツいこう…", "あと少し…" };
        static readonly string[] LinesLow = { "ねむい…", "なにも思いつかない…", "手が動かない…", "もう寝たい…" };

        enum Notify { None, Waiting, Done }
        const float MessageShowTime = 3f; // 見た通知の中身を出しておく時間

        GameState s;
        GameBalance b;
        int boostUsed;
        int ramenUsed;
        SuddenEventData pendingEvent;
        Notify notify;
        float progressMul;
        float hotUntil;
        float messageHideAt = -1;

        /// <summary>通知が来て、見るかスキップかを待っている。</summary>
        public bool EventPending => notify == Notify.Waiting;
        /// <summary>通知のせいで時間が止まっている。</summary>
        public bool Paused => notify == Notify.Waiting;
        /// <summary>10秒のうちどこまで進んだか（0〜1）。</summary>
        public float Progress01 { get; private set; }
        public bool BoostAvailable => s != null && !Paused && boostUsed < b.boostUsesPerDraw;
        public bool RamenAvailable => s != null && !Paused && ramenUsed < b.ramenUsesPerDraw;

        void Awake()
        {
            boostButton.onClick.AddListener(ClickBoost);
            phoneButton.onClick.AddListener(ClickPhone);
            viewButton.onClick.AddListener(ClickPhone);
            skipButton.onClick.AddListener(ClickSkip);
            if (ramenButton) ramenButton.onClick.AddListener(ClickRamen);
        }

        public IEnumerator Run(GameState state, GameBalance balance, System.Random rng, Action<Delta> onDone)
        {
            s = state; b = balance;
            var before = DayResult.Snapshot.Of(s);
            boostUsed = 0;
            ramenUsed = 0;
            pendingEvent = null;
            notify = Notify.None;
            progressMul = 1f;
            hotUntil = 0;
            messageHideAt = -1;
            gameObject.SetActive(true);
            phoneBubble.SetActive(false);
            playerBubbleHot.SetActive(false);
            SetNotifyButtons(false);
            boostButton.interactable = true;
            boostImage.color = Color.white;
            if (ramenButton) ramenButton.interactable = true;
            if (ramenImage) ramenImage.color = Color.white;
            Progress01 = 0;
            character.motivation = s.motivation;
            character.deadlineNear = s.daysLeft <= 3;
            character.SetMode(DrawCharacterRig.Mode.Drawing);

            float t = 0, nextLine = 0;
            bool checkedEvent = false;
            int lineIndex = rng.Next(4);
            while (t < b.drawDuration)
            {
                // 通知を見るかスキップするまで、時間を止める
                if (Paused)
                {
                    phoneRect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 40f) * (Mathf.Repeat(Time.time, 1.2f) < 0.4f ? 4f : 0f));
                    yield return null;
                    continue;
                }
                phoneRect.localRotation = Quaternion.identity;
                if (messageHideAt > 0 && Time.time >= messageHideAt)
                {
                    phoneBubble.SetActive(false);
                    messageHideAt = -1;
                }
                character.SetMode(boostUsed > 0 ? DrawCharacterRig.Mode.Hot : DrawCharacterRig.Mode.Drawing); // エナドリを飲んだら最後まで高速
                character.motivation = s.motivation;

                if (t >= nextLine && Time.time >= hotUntil)
                {
                    playerBubbleHot.SetActive(false);
                    var lines = s.motivation >= 60 ? LinesHigh : s.motivation >= 25 ? LinesMid : LinesLow;
                    playerBubbleText.text = lines[lineIndex++ % lines.Length];
                    playerBubble.SetActive(true);
                    nextLine = t + 3.3f;
                }
                if (!checkedEvent && t >= b.suddenEventCheckTime)
                {
                    checkedEvent = true;
                    if (b.suddenEvents.Count > 0 && (forceEventForTest || rng.NextDouble() < b.suddenEventChance))
                    {
                        pendingEvent = b.suddenEvents[rng.Next(b.suddenEvents.Count)];
                        // 選ぶまでは何の通知か分からないようにする
                        phoneBubbleText.text = "AIから通知が\n届きました";
                        phoneBubble.SetActive(true);
                        notify = Notify.Waiting;
                        SetNotifyButtons(true);
                        character.SetMode(DrawCharacterRig.Mode.Idle);
                        continue;
                    }
                }
                Progress01 = t / b.drawDuration;
                if (timerFill) timerFill.fillAmount = Progress01;
                t += Time.deltaTime;
                yield return null;
            }
            Progress01 = 1f;
            if (timerFill) timerFill.fillAmount = 1f;
            phoneBubble.SetActive(false);
            boostButton.interactable = false;
            if (ramenButton) ramenButton.interactable = false;

            var d = ActionLogic.ResolveDraw(s, b, progressMul, rng);
            hud.ShowDelta(new Delta { motivation = d.motivation, stamina = d.stamina }); // 進捗はリザルトで見せる
            playerBubbleHot.SetActive(false);
            playerBubble.SetActive(true);
            playerBubbleText.text = d.becameSick ? "う…なんだか寒気が…" : d.progressPercent >= 15 ? "今日はたくさん進んだ！" : "今日はここまで…";
            character.SetMode(d.becameSick ? DrawCharacterRig.Mode.Tired : DrawCharacterRig.Mode.Idle);
            yield return new WaitForSeconds(1.5f);

            // 今日の成果
            yield return dayResult.Show(before, DayResult.Snapshot.Of(s), d.becameSick);

            playerBubble.SetActive(false);
            gameObject.SetActive(false);
            onDone?.Invoke(d);
        }

        void SetNotifyButtons(bool choose)
        {
            viewButton.gameObject.SetActive(choose);
            skipButton.gameObject.SetActive(choose);
        }

        public void ClickBoost()
        {
            if (!BoostAvailable) return;
            boostUsed++;
            var d = new Delta
            {
                stamina = ActionLogic.Apply(s, 0, -b.boostStaminaCost),
                motivation = ActionLogic.Apply(s, b.boostMotivation, 0),
            };
            hud.ShowDelta(d);
            playerBubble.SetActive(false);
            playerBubbleHot.SetActive(true);
            playerBubbleHotText.text = "キタキタキタ――！！";
            hotUntil = Time.time + 2.5f;
            if (boostUsed >= b.boostUsesPerDraw)
            {
                boostButton.interactable = false;
                boostImage.color = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            }
        }

        /// <summary>通知を見る（スマホか「見る」を押す）。</summary>
        public void ClickPhone()
        {
            if (notify != Notify.Waiting) return;
            notify = Notify.Done; // 見たらそのまま時間を進める
            var e = pendingEvent;
            var d = new Delta
            {
                motivation = e.motivation != 0 ? ActionLogic.Apply(s, e.motivation, 0) : 0,
                stamina = e.stamina != 0 ? ActionLogic.Apply(s, 0, e.stamina) : 0,
            };
            if (e.money != 0) ActionLogic.ApplyMoney(s, e.money); // 所持金はリザルトで見せる
            progressMul *= e.progressMultiplier;
            phoneBubbleText.text = e.message;
            hud.ShowDelta(d);
            if (!Mathf.Approximately(e.progressMultiplier, 1f))
                hud.Float(hud.progressAnchor, $"今日の進み ×{e.progressMultiplier:0.0#}", e.progressMultiplier > 1f);
            if (e.money != 0)
                hud.Float(hud.moneyAnchor, $"{(e.money > 0 ? "+" : "")}{e.money:N0}円", e.money > 0);
            SetNotifyButtons(false);
            messageHideAt = Time.time + MessageShowTime;
        }

        /// <summary>カップラーメン：体力を少し回復（2026-12-02、Litasan）。</summary>
        public void ClickRamen()
        {
            if (!RamenAvailable) return;
            ramenUsed++;
            hud.ShowDelta(new Delta { stamina = ActionLogic.Apply(s, 0, b.ramenStamina) });
            playerBubbleHot.SetActive(false);
            playerBubbleText.text = "ずるずる…ふぅ、生き返る～";
            playerBubble.SetActive(true);
            hotUntil = Time.time + 2f; // セリフをしばらく残す
            if (ramenUsed >= b.ramenUsesPerDraw)
            {
                ramenButton.interactable = false;
                if (ramenImage) ramenImage.color = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            }
        }

        /// <summary>通知を見ずに閉じる（ムシ）。</summary>
        public void ClickSkip()
        {
            if (notify != Notify.Waiting) return;
            notify = Notify.Done;
            phoneBubble.SetActive(false);
            SetNotifyButtons(false);
        }
    }
}
