using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 行動結果「原稿を描く」。10秒かけて描き、5秒で突発イベントを判定。
    /// 通知が来たらスマホを出して画面を暗くし、時間を止めて「見る／ムシ」を選ばせる（スマホはふだん出さない）。見たら中身を少し出したまま再開する。机の上の栄養ドリンクを押すとブースト。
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
        [Tooltip("スマホの動き（Assets/Art/Anim/Phone.controller）。通知を待っている間は Ringing を true にする")]
        public Animator phoneAnimator;
        [Tooltip("通知のときにスマホまわり以外を暗くする（NotifyDim）")]
        public GameObject notifyDim;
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
        const float LineFreezeTime = 1f;  // 原稿の終わりのこの秒数前からは、キャラのセリフを替えない
        const float ChoiceDelay = 0.2f;   // 通知が来てから選択肢を出すまで（ゲームの時間が止まっていても進む）。選択肢の Appear の動きがこの値を前提にしているので、変えるときは外部制作者さんに伝える

        GameState s;
        GameBalance b;
        int boostUsed;
        SuddenEventData pendingEvent;
        Notify notify;
        float progressMul;
        float hotUntil;
        float messageHideAt = -1;
        float choicesAt = -1;             // 選択肢を出す時刻（unscaledTime）。-1 は出し済みか通知なし

        /// <summary>通知が来て、見るかスキップかを待っている。</summary>
        public bool EventPending => notify == Notify.Waiting;
        /// <summary>通知のせいで時間が止まっている。</summary>
        public bool Paused => notify == Notify.Waiting;
        /// <summary>10秒のうちどこまで進んだか（0〜1）。</summary>
        public float Progress01 { get; private set; }
        /// <summary>エナドリ（または高級エナドリ）を持っていて、今飲める。</summary>
        public bool BoostAvailable => s != null && !Paused && s.inventory.drink != ItemId.None;
        /// <summary>カップ麺（または高級カップ麺）を持っていて、今食べられる。</summary>
        public bool RamenAvailable => s != null && !Paused && s.inventory.ramen != ItemId.None;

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
            pendingEvent = null;
            notify = Notify.None;
            progressMul = 1f;
            hotUntil = 0;
            talkHidden = hotHidden = false;
            messageHideAt = -1;
            choicesAt = -1;
            gameObject.SetActive(true);
            ApplyBubbleTuning();
            // やる気・体力の増減は、文言なしの数字で見せる（2026-12-08、Litasan）
            hud.numberStyle = true;
            hud.numberFont = balance.numberFont;
            hud.numberSize = balance.numberSize;
            NumberPop.ShadowOffset = balance.numberShadowOffset;
            int np = DebugSettings.numberPattern >= 0 ? DebugSettings.numberPattern : balance.numberPattern;
            hud.numberPopStyle = (NumberPop.Style)Mathf.Clamp(np, 0, NumberPop.StyleNames.Length - 1);
            hud.numberBubbles = new NumberPop.Bubbles
            {
                upFill = balance.numberBubbleUpFill, upLine = balance.numberBubbleUpLine,
                downFill = balance.numberBubbleDownFill, downLine = balance.numberBubbleDownLine,
                upShape = balance.numberBubbleUpShape, downShape = balance.numberBubbleDownShape,
                scale = balance.numberBubbleScale,
            };
            var beat = GetComponent<BeatMotion>();
            if (beat == null) beat = gameObject.AddComponent<BeatMotion>();
            beat.Begin(balance, s);
            if (GameFlow.Instance != null) GameFlow.Instance.Bgm.Play(balance.drawBgm, balance.bgmVolume, restart: true); // ②-1 の BGM（毎回頭から）
            SetPhone(false); // 前の日の表示を残さない
            playerBubbleHot.SetActive(false);
            SetNotifyButtons(false);
            RefreshItems(); // 持っているものだけ押せる（2026-12-06、Litasan）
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
                    if (choicesAt > 0 && Time.unscaledTime >= choicesAt)
                    {
                        choicesAt = -1;
                        SetNotifyButtons(true);
                    }
                    SetRinging(true);
                    yield return null;
                    continue;
                }
                SetRinging(false);
                if (messageHideAt > 0 && Time.time >= messageHideAt)
                {
                    HidePhone();
                    messageHideAt = -1;
                }
                character.SetMode(boostUsed > 0 ? DrawCharacterRig.Mode.Hot : DrawCharacterRig.Mode.Drawing); // エナドリを飲んだら最後まで高速
                character.motivation = s.motivation;

                // 終わりの1秒前からはセリフを替えない（リザルトの直前に切り替わってちらついて見えるため。2026-12-08、Litasan）
                if (t >= nextLine && Time.time >= hotUntil && t < b.drawDuration - LineFreezeTime)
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
                    if (b.suddenEvents.Count > 0 && (forceEventForTest || DebugSettings.forceEvent || rng.NextDouble() < b.suddenEventChance))
                    {
                        int ei = DebugSettings.forceEvent && DebugSettings.forcedEventIndex >= 0 && DebugSettings.forcedEventIndex < b.suddenEvents.Count
                            ? DebugSettings.forcedEventIndex : rng.Next(b.suddenEvents.Count); // デバッグで通知を選べる
                        pendingEvent = b.suddenEvents[ei];
                        // 選ぶまでは何の通知か分からないようにする
                        phoneBubbleText.text = "AIから通知が\n届きました";
                        phoneRect.gameObject.SetActive(true);
                        phoneBubble.SetActive(true);
                        if (notifyDim) notifyDim.SetActive(true);
                        notify = Notify.Waiting;
                        SePlayer.Play(b.seNotify);
                        choicesAt = Time.unscaledTime + ChoiceDelay; // 選択肢は少し遅れて出す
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
            HidePhone(); // 中身の表示中に終わったときも消す（右へ出ていく）
            boostButton.interactable = false;
            if (ramenButton) ramenButton.interactable = false;

            var d = ActionLogic.ResolveDraw(s, b, progressMul, rng);
            hud.ShowDelta(new Delta { motivation = d.motivation, stamina = d.stamina }); // 進捗はリザルトで見せる
            if (!string.IsNullOrEmpty(d.note)) hud.Float(hud.motivationAnchor, d.note.Split('\n')[0], true);
            playerBubbleHot.SetActive(false);
            playerBubble.SetActive(true);
            playerBubbleText.text = d.becameSick ? "う…なんだか寒気が…" : d.progressPercent >= 15 ? "今日はたくさん進んだ！" : "今日はここまで…";
            character.SetMode(d.becameSick ? DrawCharacterRig.Mode.Tired : DrawCharacterRig.Mode.Idle);
            yield return new WaitForSeconds(1.5f);

            // 今日の成果
            string note = d.note ?? "";
            if (d.becameSick) note = (note.Length > 0 ? note + "\n" : "") + "体調を崩してしまった… 明日は休むしかない";
            yield return dayResult.Show(before, DayResult.Snapshot.Of(s), note, d.becameSick ? b.seResultSick : b.seResultOk);

            playerBubble.SetActive(false);
            if (GameFlow.Instance != null) GameFlow.Instance.Bgm.Stop();
            gameObject.SetActive(false);
            onDone?.Invoke(d);
        }

        // ---- ふきだしの文字の大きさ（2026-12-08、Litasan） ----
        // 外部制作者さんがプレハブにこの大きさを入れてくれる（2026-12-08 の返事）。それまでの間だけ、プレハブが「元の値」のときに倍率を掛ける。
        // プレハブの値が元の値から変わっていたら（入れてもらったら）何もしない。二重に掛からないようにするため。入ったのを確かめたら、この処理と GameBalance の倍率を消す。
        const float OldTalkSize = 34f, OldHotSize = 38f, OldPhoneTextSize = 22f;
        float baseTalkSize = -1, baseHotSize, basePhoneTextSize;
        Vector3 basePhoneBubbleScale;
        Vector2 basePhoneBubblePos;

        void ApplyBubbleTuning()
        {
            var bubble = (RectTransform)phoneBubble.transform;
            if (baseTalkSize < 0)
            {
                baseTalkSize = playerBubbleText.fontSize;
                baseHotSize = playerBubbleHotText.fontSize;
                basePhoneTextSize = phoneBubbleText.fontSize;
                basePhoneBubbleScale = bubble.localScale;
                basePhoneBubblePos = bubble.anchoredPosition;
            }
            if (Mathf.Approximately(baseTalkSize, OldTalkSize)) playerBubbleText.fontSize = baseTalkSize * b.talkBubbleTextScale;
            if (Mathf.Approximately(baseHotSize, OldHotSize)) playerBubbleHotText.fontSize = baseHotSize * b.talkBubbleTextScale;
            if (!Mathf.Approximately(basePhoneTextSize, OldPhoneTextSize) || basePhoneBubbleScale != Vector3.one) return;

            float k = Mathf.Max(0.1f, b.phoneBubbleScale);
            bubble.localScale = basePhoneBubbleScale * k;
            // 右下の角は動かさず、左上へ広げる（下の選択肢に重ならない・右の端からはみ出さない）
            float w = bubble.rect.width * basePhoneBubbleScale.x, h = bubble.rect.height * basePhoneBubbleScale.y;
            bubble.anchoredPosition = basePhoneBubblePos + new Vector2(-w * (k - 1f) * (1f - bubble.pivot.x), h * (k - 1f) * bubble.pivot.y);
            phoneBubbleText.fontSize = basePhoneTextSize * b.phoneBubbleTextScale / k;
            // 1行 phoneBubbleLineChars 文字で折り返す（全角1文字＝1em。少しだけ余裕をもたせ、1文字多いと入らない幅にする）
            if (b.phoneBubbleLineChars > 0)
            {
                float width = phoneBubbleText.fontSize * (b.phoneBubbleLineChars + 0.2f) + phoneBubbleText.margin.x + phoneBubbleText.margin.z;
                phoneBubbleText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
        }

        // ---- スマホのふきだしが出ている間は、キャラのふきだしを出さない（2026-12-08、Litasan） ----
        bool talkHidden, hotHidden;

        void LateUpdate()
        {
            if (phoneBubble.activeInHierarchy)
            {
                if (playerBubble.activeSelf) { playerBubble.SetActive(false); talkHidden = true; hotHidden = false; }
                if (playerBubbleHot.activeSelf) { playerBubbleHot.SetActive(false); hotHidden = true; talkHidden = false; }
            }
            else if (talkHidden || hotHidden)
            {
                // スマホのふきだしが消えたら、隠していたほうを出し直す
                if (hotHidden && Time.time < hotUntil) playerBubbleHot.SetActive(true);
                else playerBubble.SetActive(true);
                talkHidden = hotHidden = false;
            }
        }

        void SetNotifyButtons(bool choose)
        {
            viewButton.gameObject.SetActive(choose);
            skipButton.gameObject.SetActive(choose);
        }

        /// <summary>スマホ一式（本体・ふきだし・選択肢・暗転）をまとめて出し入れする。</summary>
        void SetPhone(bool on)
        {
            phoneRect.gameObject.SetActive(on);
            phoneBubble.SetActive(on);
            if (notifyDim) notifyDim.SetActive(on);
            SetNotifyButtons(false);
            choicesAt = -1;
        }

        static readonly int RingingId = Animator.StringToHash("Ringing");
        static readonly int ShownId = Animator.StringToHash("Shown");

        bool PhoneAnimatorReady => phoneAnimator != null && phoneAnimator.isActiveAndEnabled && phoneAnimator.runtimeAnimatorController != null;

        /// <summary>
        /// スマホを右へ出しながら消す（Animator の Shown を false。動きは Phone.controller の SlideOut、外部制作者さんの担当）。
        /// ふきだし・選択肢・暗転はすぐ消す。スマホ本体は画面の外で止まったまま残り、次の Run の最初の SetPhone(false) で非表示になる。
        /// </summary>
        void HidePhone()
        {
            if (PhoneAnimatorReady) phoneAnimator.SetBool(ShownId, false);
            else phoneRect.gameObject.SetActive(false);
            phoneBubble.SetActive(false);
            if (notifyDim) notifyDim.SetActive(false);
            SetNotifyButtons(false);
            choicesAt = -1;
        }

        void SetRinging(bool on)
        {
            if (PhoneAnimatorReady) phoneAnimator.SetBool(RingingId, on);
        }

        /// <summary>選択肢が出ていて、選べる。</summary>
        bool CanChoose => notify == Notify.Waiting && choicesAt < 0;

        static readonly Color UsedColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);

        /// <summary>机の上のアイテムは、持っているときだけ押せる。持っていないときは灰色。</summary>
        void RefreshItems()
        {
            // 高級版を持っているかの合図（Animator の Premium。絵の切り替えは外部制作者さん。2026-12-08）。使ったあとも、その日の原稿の間は残す
            if (s.inventory.drink != ItemId.None) SetPremium(boostButton, s.inventory.drink == ItemId.DrinkPremium);
            if (s.inventory.ramen != ItemId.None) SetPremium(ramenButton, s.inventory.ramen == ItemId.RamenPremium);
            bool hasDrink = s.inventory.drink != ItemId.None;
            boostButton.interactable = hasDrink;
            boostImage.color = hasDrink ? Color.white : UsedColor;
            bool hasRamen = s.inventory.ramen != ItemId.None;
            if (ramenButton) ramenButton.interactable = hasRamen;
            if (ramenImage) ramenImage.color = hasRamen ? Color.white : UsedColor;
        }

        static void SetPremium(Button button, bool premium)
        {
            var item = button != null ? button.GetComponent<ItemButton>() : null;
            if (item != null) item.Premium = premium;
        }

        public void ClickBoost()
        {
            if (!BoostAvailable) return;
            var id = s.inventory.drink;
            if (!ActionLogic.UseConsumable(id, s, b, out var d)) return;
            boostUsed++;
            SePlayer.Play(b.seDrink);
            hud.ShowDelta(d);
            playerBubble.SetActive(false);
            playerBubbleHot.SetActive(true);
            playerBubbleHotText.text = id == ItemId.DrinkPremium ? "極上キタ――！！" : "キタキタキタ――！！";
            hotUntil = Time.time + 2.5f;
            RefreshItems();
        }

        /// <summary>通知を見る（スマホか「見る」を押す）。</summary>
        public void ClickPhone()
        {
            if (!CanChoose) return; // 選択肢が出るまでの 0.2 秒は反応しない
            notify = Notify.Done; // 見たらそのまま時間を進める
            var e = pendingEvent;
            var d = new Delta
            {
                motivation = e.motivation != 0 ? ActionLogic.Apply(s, e.motivation, 0) : 0,
                stamina = e.stamina != 0 ? ActionLogic.Apply(s, 0, e.stamina) : 0,
            };
            if (e.money != 0) ActionLogic.ApplyMoney(s, e.money); // 所持金はリザルトで見せる
            progressMul *= e.progressMultiplier;
            // －の効果があればブザー、＋の効果だけならうれしい音（2026-12-08、Litasan）
            bool plus = e.motivation > 0 || e.stamina > 0 || e.money > 0 || e.progressMultiplier > 1f;
            bool minus = e.motivation < 0 || e.stamina < 0 || e.money < 0 || e.progressMultiplier < 1f;
            if (minus) SePlayer.Play(b.seNotifyMinus);
            else if (plus) SePlayer.Play(b.seNotifyPlus);
            phoneBubbleText.text = e.message;
            hud.ShowDelta(d);
            if (!Mathf.Approximately(e.progressMultiplier, 1f))
                hud.Float(hud.progressAnchor, $"今日の進み ×{e.progressMultiplier:0.0#}", e.progressMultiplier > 1f);
            if (e.money != 0)
                hud.Float(hud.moneyAnchor, $"{(e.money > 0 ? "+" : "")}{e.money:N0}円", e.money > 0);
            SetNotifyButtons(false);
            if (notifyDim) notifyDim.SetActive(false); // 暗転はすぐ消す。スマホと中身は少し出しておく
            messageHideAt = Time.time + MessageShowTime;
        }

        /// <summary>カップ麺：体力を回復（2026-12-02、Litasan）。持っているときだけ（2026-12-06）。</summary>
        public void ClickRamen()
        {
            if (!RamenAvailable) return;
            var id = s.inventory.ramen;
            if (!ActionLogic.UseConsumable(id, s, b, out var d)) return;
            SePlayer.Play(b.seRamen);
            hud.ShowDelta(d);
            playerBubbleHot.SetActive(false);
            playerBubbleText.text = id == ItemId.RamenPremium ? "具だくさん…！ 体に染みる～" : "ずるずる…ふぅ、生き返る～";
            playerBubble.SetActive(true);
            hotUntil = Time.time + 2f; // セリフをしばらく残す
            RefreshItems();
        }

        /// <summary>通知を見ずに閉じる（ムシ）。</summary>
        public void ClickSkip()
        {
            if (!CanChoose) return;
            notify = Notify.Done;
            HidePhone();
        }
    }
}
