using UnityEngine;

namespace Dojin
{
    public enum ActionType
    {
        Draw,       // 原稿を描く
        Rest,       // 休む
        Oshi,       // 推し活
        OshiStrong, // 推し活（強）
        Job,        // バイト
        SickRest,   // 休む（強制）
    }

    /// <summary>1ステージ中のプレイヤーの状態。</summary>
    public class GameState
    {
        public int stageIndex;
        public StageData stage;
        public int daysLeft;
        public int motivation;
        public int stamina;
        public int money;
        public float progressRaw;
        public bool sick;
        /// <summary>持ち物。ステージをまたいで同じものを使う（GameFlow が持つ）。</summary>
        public Inventory inventory;

        GameBalance b;

        public GameState(GameBalance balance, int stageIndex, Inventory inventory = null)
        {
            this.inventory = inventory ?? new Inventory();
            b = balance;
            this.stageIndex = stageIndex;
            stage = balance.stages[stageIndex];
            daysLeft = stage.days;
            motivation = stage.startMotivation;
            stamina = stage.startStamina;
            money = stage.startMoney;
            progressRaw = 0;
            sick = false;
        }

        /// <summary>進捗（0〜1）。</summary>
        public float Progress01 => Mathf.Clamp01(progressRaw / stage.progressNeeded);
        public int ProgressPercent => Mathf.FloorToInt(Progress01 * 100f + 0.0001f);
        public bool ProgressDone => progressRaw >= stage.progressNeeded;
        public bool CanPayFee => money >= stage.fee;
        public bool CanSubmit => ProgressDone && CanPayFee;

        public void AddMotivation(int v) => motivation = Mathf.Clamp(motivation + v, 0, b.maxMotivation);
        public void AddStamina(int v) => stamina = Mathf.Clamp(stamina + v, 0, b.maxStamina);
        public void AddMoney(int v) => money = Mathf.Max(0, money + v);
        public void AddProgress(float v) => progressRaw = Mathf.Min(stage.progressNeeded, progressRaw + v);
    }
}
