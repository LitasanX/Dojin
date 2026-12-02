using UnityEngine;

namespace Dojin
{
    /// <summary>状態の変化量（画面の「+10」などの表示にも使う）。</summary>
    public struct Delta
    {
        public int motivation;
        public int stamina;
        public int money;
        public int progressPercent;
        public bool becameSick;
    }

    /// <summary>行動の結果の計算。画面に依存しない（シミュレーターからも使う）。</summary>
    public static class ActionLogic
    {
        public static string Label(ActionType a) => a switch
        {
            ActionType.Draw => "原稿を描く",
            ActionType.Rest => "休む",
            ActionType.Oshi => "推し活",
            ActionType.OshiStrong => "推し活（強）",
            ActionType.Job => "バイト",
            ActionType.SickRest => "休む（強制）",
            _ => a.ToString(),
        };

        public static string Hint(ActionType a) => a switch
        {
            ActionType.Draw => "やる気と体力を使って原稿を進める。やる気が高いほどはかどる。",
            ActionType.Rest => "体力が大きく回復する。やる気も少し戻る。",
            ActionType.Oshi => "やる気が大きく回復する。体力も少し戻る。",
            ActionType.OshiStrong => "やる気がとても大きく回復する。ただし体力やお金がどれだけ減るかは行ってみないと分からない。",
            ActionType.Job => "お金が大きく増える。やる気と体力は少し減る。",
            ActionType.SickRest => "体調を崩してしまった…。今日は休むしかない。",
            _ => "",
        };

        /// <summary>原稿を描いた結果。やる気は「描き終えた時点」の値で計算する（ブースト・突発イベントが効く）。</summary>
        public static Delta ResolveDraw(GameState s, GameBalance b, float progressMultiplier, System.Random rng)
        {
            var d = new Delta();
            int beforePct = s.ProgressPercent;

            float t = s.motivation / (float)b.maxMotivation;
            float gain = b.drawBaseGain * Mathf.Lerp(b.drawMulAtZero, b.drawMulAtMax, t) * progressMultiplier;
            s.AddProgress(gain);

            d.motivation = Apply(s, -b.drawMotivationCost, 0);
            d.stamina = Apply(s, 0, -b.drawStaminaCost);
            d.progressPercent = s.ProgressPercent - beforePct;

            if (rng.NextDouble() < SickChance(s.stamina, b))
            {
                s.sick = true;
                d.becameSick = true;
            }
            return d;
        }

        public static float SickChance(int stamina, GameBalance b)
        {
            if (stamina <= 0) return 1f;
            int under = b.sickStaminaThreshold - stamina + 1;
            return under <= 0 ? 0f : Mathf.Clamp01(under * b.sickChancePerPoint);
        }

        /// <summary>原稿以外の行動の結果。</summary>
        public static Delta ResolveOther(ActionType a, GameState s, GameBalance b, System.Random rng)
        {
            var d = new Delta();
            switch (a)
            {
                case ActionType.Rest:
                    d.motivation = Apply(s, b.restMotivation, 0);
                    d.stamina = Apply(s, 0, b.restStamina);
                    break;
                case ActionType.Oshi:
                    d.motivation = Apply(s, b.oshiMotivation, 0);
                    d.stamina = Apply(s, 0, b.oshiStamina);
                    break;
                case ActionType.OshiStrong:
                {
                    d.motivation = Apply(s, b.oshiStrongMotivation, 0);
                    int staLoss = rng.Next(b.oshiStrongStaminaLoss.x, b.oshiStrongStaminaLoss.y + 1);
                    int moneyLoss = rng.Next(b.oshiStrongMoneyLoss.x / 500, b.oshiStrongMoneyLoss.y / 500 + 1) * 500;
                    if (staLoss == 0 && moneyLoss == 0) staLoss = 1; // 何も減らない回はない
                    d.stamina = Apply(s, 0, -staLoss);
                    d.money = ApplyMoney(s, -moneyLoss);
                    break;
                }
                case ActionType.Job:
                    d.motivation = Apply(s, b.jobMotivation, 0);
                    d.stamina = Apply(s, 0, b.jobStamina);
                    d.money = ApplyMoney(s, b.jobMoney);
                    break;
                case ActionType.SickRest:
                    d.motivation = Apply(s, b.sickRestMotivation, 0);
                    d.stamina = Apply(s, 0, b.sickRestStamina);
                    s.sick = false;
                    break;
            }
            return d;
        }

        /// <summary>やる気・体力を足し、実際に変わった量を返す（上限・下限で切れた分を除く）。</summary>
        public static int Apply(GameState s, int motivation, int stamina)
        {
            if (motivation != 0)
            {
                int before = s.motivation;
                s.AddMotivation(motivation);
                return s.motivation - before;
            }
            int bs = s.stamina;
            s.AddStamina(stamina);
            return s.stamina - bs;
        }

        public static int ApplyMoney(GameState s, int money)
        {
            int before = s.money;
            s.AddMoney(money);
            return s.money - before;
        }
    }
}
