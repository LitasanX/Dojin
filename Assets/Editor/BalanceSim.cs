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
            DebugSettings.Reset(); // デバッグの設定が残っていても測る値を変えない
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


        // ---- ステージを通して測る（turn:2：早く入稿したごほうびの試算） ----

        /// <summary>
        /// ステージ1→2→3 を通して遊ぶ。premium[i] が true のステージは高級エナドリ・高級カップ麺を買う。
        /// 入稿したら reward(残り日数, 次のステージの状態の準備) でごほうびを渡す。期限切れはそのステージをやり直す（持ち物は始めに戻す）。
        /// 返す文字列：ステージごとの1回目のクリア率・平均日数・平均残り日数。
        /// </summary>
        /// <summary>通しの遊び方。prem＝ステージごとに高級を買うか（例 "PPN"）、perm＝買う永続アイテム（M＝アクリルスタンド、S＝ゲーミングチェア）、oshi＝やる気が低いとき推し活（強）にする。</summary>
        public class ChainPlan
        {
            public string prem = "NNN";
            public string perm = "";
            public bool oshiStrong;
        }

        public static string MeasureChain(System.Action<GameBalance> tweak, bool[] premium, int bonusPerDay, bool itemReward, int runs = 3000)
        {
            var plan = new ChainPlan { prem = string.Concat(System.Array.ConvertAll(premium, x => x ? "P" : "N")) };
            return MeasurePlan(tweak, plan, bonusPerDay, itemReward, runs);
        }

        /// <summary>遊び方を文字列で渡す版（script eval 用）。例 "prem=PPN perm=MS oshi=1"。</summary>
        public static string MeasurePlan(string planText, int runs = 3000)
        {
            var plan = new ChainPlan();
            foreach (var kv in planText.Split(' '))
            {
                var p = kv.Split('=');
                if (p.Length != 2) continue;
                if (p[0] == "prem") plan.prem = p[1];
                if (p[0] == "perm") plan.perm = p[1];
                if (p[0] == "oshi") plan.oshiStrong = p[1] == "1";
            }
            return MeasurePlan(null, plan, 0, false, runs);
        }

        static string MeasurePlan(System.Action<GameBalance> tweak, ChainPlan plan, int bonusPerDay, bool itemReward, int runs)
        {
            var premium = System.Array.ConvertAll(plan.prem.ToCharArray(), c => c == 'P');
            curPlan = plan;
            DebugSettings.Reset();
            var b = ScriptableObject.CreateInstance<GameBalance>();
            tweak?.Invoke(b);
            var rng = new System.Random(4321);
            int n = b.stages.Count;
            var firstWin = new int[n]; var days = new int[n]; var left = new int[n]; var wins = new int[n];
            var hist = new int[n, 11];
            for (int r = 0; r < runs; r++)
            {
                var inv = b.StartInventory();
                int bonus = 0;
                for (int st = 0; st < n; st++)
                {
                    for (int attempt = 0; attempt < 5; attempt++)
                    {
                        var start = inv.Clone();
                        var s = new GameState(b, st, inv);
                        s.money += bonus;
                        int d = PlayChainStage(s, b, premium[st], plan, rng);
                        if (d > 0)
                        {
                            if (attempt == 0) firstWin[st]++;
                            wins[st]++; days[st] += d;
                            int rest = s.stage.days - d;
                            left[st] += rest;
                            if (attempt == 0) hist[st, rest]++;
                            bonus = rest * bonusPerDay;
                            if (itemReward) GiveItemReward(inv, rest);
                            break;
                        }
                        inv = start;
                    }
                }
            }
            var sb = new StringBuilder();
            for (int st = 0; st < n; st++)
            {
                sb.Append($"st{st + 1}{(premium[st] ? "P" : "N")}: 1st {100f * firstWin[st] / runs:0}% days {days[st] / (float)Mathf.Max(1, wins[st]):0.0} left {left[st] / (float)Mathf.Max(1, wins[st]):0.0} rest%");
                for (int k = 0; k <= 6; k++) sb.Append($" {k}:{100f * hist[st, k] / runs:0}");
                sb.Append(" | ");
            }
            return sb.ToString();
        }

        /// <summary>まだ買っていない永続アイテムがあり、ステージ1の前半（残り7日以上）なら、買うお金を稼ぐ。</summary>
        static bool NeedPermMoney(GameState s, GameBalance b, ChainPlan plan)
        {
            if (s.stageIndex != 0 || s.daysLeft < 7) return false;
            foreach (char c in plan.perm)
            {
                var pid = c == 'M' ? ItemId.PermMotivation : ItemId.PermStamina;
                if (!s.inventory.Has(pid)) return true;
            }
            return false;
        }

        /// <summary>ごほうび（アイテム）の案：残り2日以上で高級エナドリ、4日以上でさらに高級カップ麺（枠が空いていれば。ふさがっていれば高級に入れ替える）。</summary>
        static void GiveItemReward(Inventory inv, int rest)
        {
            if (rest >= 2) inv.drink = ItemId.DrinkPremium;
            if (rest >= 4) inv.ramen = ItemId.RamenPremium;
        }

        /// <summary>1ステージ遊んで、入稿した日（1〜）を返す。間に合わなければ 0。</summary>
        static ChainPlan curPlan;

        static int PlayChainStage(GameState s, GameBalance b, bool premium, ChainPlan plan, System.Random rng)
        {
            char mode = s.stageIndex < plan.prem.Length ? plan.prem[s.stageIndex] : 'N';
            premium = mode == 'P';
            var drinkId = premium || mode == 'D' ? ItemId.DrinkPremium : ItemId.Drink;
            var ramenId = premium ? ItemId.RamenPremium : ItemId.Ramen;
            for (int day = 1; day <= s.stage.days; day++)
            {
                s.daysLeft = s.stage.days - day + 1;
                // 永続アイテムは買えるだけのお金があれば先に買う（ずっと効くので早いほど得）
                foreach (char c in plan.perm)
                {
                    var pid = c == 'M' ? ItemId.PermMotivation : ItemId.PermStamina;
                    if (s.money >= b.Item(pid).price) ActionLogic.Buy(pid, s, b);
                }
                var a = Choose(s, b, Policy.ShopAlways, rng);
                if (a == ActionType.Oshi && plan.oshiStrong && s.stamina >= 6) a = ActionType.OshiStrong;
                // 永続アイテムを買うためのお金が要るうちは、原稿の前にバイトをはさむ
                if (a == ActionType.Draw && !s.ProgressDone && NeedPermMoney(s, b, plan) && ActionLogic.CanDo(ActionType.Job, s, b)) a = ActionType.Job;
                if (a == ActionType.Draw)
                {
                    float mul = 1f;
                    if (rng.NextDouble() < b.suddenEventChance)
                    {
                        var e = b.suddenEvents[rng.Next(b.suddenEvents.Count)];
                        ActionLogic.Apply(s, e.motivation, 0);
                        if (e.stamina != 0) ActionLogic.Apply(s, 0, e.stamina);
                        ActionLogic.ApplyMoney(s, e.money);
                        mul = e.progressMultiplier;
                    }
                    if (s.inventory.ramen == ItemId.None && s.money >= b.Item(ramenId).price) ActionLogic.Buy(ramenId, s, b);
                    if (s.inventory.drink == ItemId.None && s.money >= b.Item(drinkId).price) ActionLogic.Buy(drinkId, s, b);
                    if (s.inventory.ramen != ItemId.None && s.stamina < b.maxStamina) ActionLogic.UseConsumable(s.inventory.ramen, s, b, out _);
                    if (s.inventory.drink != ItemId.None && (s.stamina > 2 || s.inventory.drink == ItemId.DrinkPremium)) ActionLogic.UseConsumable(s.inventory.drink, s, b, out _);
                    ActionLogic.ResolveDraw(s, b, mul, rng);
                }
                else ActionLogic.ResolveOther(a, s, b, rng);
                if (s.CanSubmit) return day;
            }
            return 0;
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
