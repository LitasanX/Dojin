using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dojin.EditorTools
{
    /// <summary>
    /// 仮の数値でステージがクリアできるかを自動プレイで測る（Dojin/Test/Balance Sim）。
    /// 結果はコンソールに [SIM] で出す。ゲーム本体の数値は変えない。
    /// </summary>
    public static class BalanceSim
    {
        const int Runs = 3000;

        enum Policy { Planner, PlannerShop, ShopAlways, DrinkOnly, Random }

        [MenuItem("Dojin/Test/Balance Sim")]
        public static void Run() => Debug.Log(Measure(null));

        /// <summary>コードの初期値に tweak をかけて測る（script eval から値を変えて試算する）。</summary>
        public static string Measure(System.Action<GameBalance> tweak)
        {
            var b = ScriptableObject.CreateInstance<GameBalance>(); // コードの初期値で測る（アセットは測った後に作り直す）
            tweak?.Invoke(b);
            var sb = new StringBuilder("[SIM] ");
            for (int st = 0; st < b.stages.Count; st++)
            {
                foreach (Policy p in System.Enum.GetValues(typeof(Policy)))
                {
                    var rng = new System.Random(1234 + st);
                    int win = 0, days = 0, sickDays = 0;
                    for (int r = 0; r < Runs; r++)
                    {
                        var res = Play(b, st, p, rng);
                        if (res.win) { win++; days += res.days; }
                        sickDays += res.sick;
                    }
                    sb.Append($"| st{st + 1} {p}: clear {100f * win / Runs:0.0}% days {(win > 0 ? days / (float)win : 0):0.0} sick/run {sickDays / (float)Runs:0.00} ");
                }
            }
            return sb.ToString();
        }

        struct Result { public bool win; public int days; public int sick; }

        static Result Play(GameBalance b, int stage, Policy p, System.Random rng)
        {
            var s = new GameState(b, stage, b.StartInventory());
            var res = new Result();
            for (int day = 1; day <= s.stage.days; day++)
            {
                s.daysLeft = s.stage.days - day + 1;
                var a = Choose(s, b, p, rng);
                if (a == ActionType.SickRest) res.sick++;
                if (a == ActionType.Draw)
                {
                    float mul = 1f;
                    if (p != Policy.Random)
                    {
                        // 通知は開いた場合の平均として、起きたら1つ引いて効果を入れる
                        if (rng.NextDouble() < b.suddenEventChance)
                        {
                            var e = b.suddenEvents[rng.Next(b.suddenEvents.Count)];
                            ActionLogic.Apply(s, e.motivation, 0);
                            if (e.stamina != 0) ActionLogic.Apply(s, 0, e.stamina);
                            ActionLogic.ApplyMoney(s, e.money);
                            mul = e.progressMultiplier;
                        }
                        if (p == Policy.ShopAlways || p == Policy.DrinkOnly)
                        {
                            // お金があれば毎回買って使う（足りない分はあとでバイトで稼ぐ）
                            if (p == Policy.ShopAlways && s.money >= b.Item(ItemId.Ramen).price) ActionLogic.Buy(ItemId.Ramen, s, b);
                            if (s.money >= b.Item(ItemId.Drink).price) ActionLogic.Buy(ItemId.Drink, s, b);
                            if (s.stamina < b.maxStamina) ActionLogic.UseConsumable(ItemId.Ramen, s, b, out _);
                            if (s.stamina > 2) ActionLogic.UseConsumable(ItemId.Drink, s, b, out _);
                        }
                        if (p == Policy.PlannerShop)
                        {
                            // 入稿料に余るお金があれば、描く前にエナドリとカップ麺を買って使う（2026-12-06：持っているときだけ使える）
                            TryBuy(s, b, ItemId.Ramen);
                            TryBuy(s, b, ItemId.Drink);
                            if (s.stamina < b.maxStamina) ActionLogic.UseConsumable(ItemId.Ramen, s, b, out _);
                            if (s.stamina > 2) ActionLogic.UseConsumable(ItemId.Drink, s, b, out _);
                        }
                    }
                    ActionLogic.ResolveDraw(s, b, mul, rng);
                }
                else ActionLogic.ResolveOther(a, s, b, rng);

                if (s.CanSubmit) { res.win = true; res.days = day; return res; }
            }
            return res;
        }

        static void TryBuy(GameState s, GameBalance b, ItemId id)
        {
            if (s.money - b.Item(id).price >= s.stage.fee) ActionLogic.Buy(id, s, b);
        }

        static ActionType Choose(GameState s, GameBalance b, Policy p, System.Random rng)
        {
            if (s.sick) return ActionType.SickRest;
            if (p == Policy.Random)
            {
                var opts = new[] { ActionType.Draw, ActionType.Rest, ActionType.Oshi, ActionType.OshiStrong, ActionType.Job };
                var a = opts[rng.Next(opts.Length)];
                if (a == ActionType.Draw && s.ProgressDone) a = ActionType.Job;
                return ActionLogic.CanDo(a, s, b) ? a : ActionType.Rest;
            }
            int jobsNeeded = Mathf.Max(0, Mathf.CeilToInt((s.stage.fee - s.money) / (float)b.jobMoney));
            bool canJob = ActionLogic.CanDo(ActionType.Job, s, b);
            if (s.ProgressDone || s.daysLeft <= jobsNeeded)
                return canJob ? ActionType.Job : s.stamina < -b.jobStamina ? ActionType.Rest : ActionType.Oshi;
            if (s.stamina <= b.sickStaminaThreshold) return ActionType.Rest;
            if (s.motivation < 35) return ActionType.Oshi;
            return ActionType.Draw;
        }
    }
}
