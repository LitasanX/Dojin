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
        /// <summary>この行動で手に入れたアイテム（推し活（強）の持ち帰り）。</summary>
        public ItemId gotItem;
        /// <summary>原稿で効いたアイテムの説明（今日の成果に出す）。空なら何もない。</summary>
        public string note;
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

        /// <summary>その行動を今選べるか。体調不良・進捗・バイトのコスト（2026-12-06、Litasan）を見る。</summary>
        public static bool CanDo(ActionType a, GameState s, GameBalance b)
        {
            if (s.sick) return a == ActionType.SickRest;
            return a switch
            {
                ActionType.SickRest => false,
                ActionType.Draw => !s.ProgressDone,
                ActionType.Job => (DebugSettings.noMotivationCost || s.motivation >= -b.jobMotivation)
                                  && (DebugSettings.noStaminaCost || s.stamina >= -b.jobStamina),
                _ => true,
            };
        }

        /// <summary>選べない理由（カーソルを合わせたときに出す）。選べるなら null。</summary>
        public static string WhyNot(ActionType a, GameState s, GameBalance b)
        {
            if (CanDo(a, s, b)) return null;
            return a switch
            {
                ActionType.Draw => "原稿はもう完成している。",
                ActionType.Job => "やる気か体力が足りなくて、バイトに行けない…\n（やる気 " + (-b.jobMotivation) + "・体力 " + (-b.jobStamina) + " 以上が必要）",
                _ => null,
            };
        }

        /// <summary>原稿を描いた結果。やる気は「描き終えた時点」の値で計算する（ブースト・突発イベントが効く）。</summary>
        public static Delta ResolveDraw(GameState s, GameBalance b, float progressMultiplier, System.Random rng)
        {
            var d = new Delta();
            int beforePct = s.ProgressPercent;

            float t = s.motivation / (float)b.maxMotivation;
            float gain = b.drawBaseGain * Mathf.Lerp(b.drawMulAtZero, b.drawMulAtMax, t) * progressMultiplier;
            s.AddProgress(gain);

            // 推し活（強）の持ち帰り：次の原稿で1回だけ効く。サイン色紙は、缶バッジとタオルを両方持っていなければ先に使う
            var inv = s.inventory;
            bool freeMot = false, freeSta = false;
            var notes = new System.Collections.Generic.List<string>();
            if (inv.charmBoth && !(inv.charmMotivation && inv.charmStamina))
            {
                inv.charmBoth = false; freeMot = freeSta = true;
                notes.Add(b.Item(ItemId.CharmBoth).name + "：やる気も体力も使わなかった");
            }
            else
            {
                if (inv.charmMotivation) { inv.charmMotivation = false; freeMot = true; notes.Add(b.Item(ItemId.CharmMotivation).name + "：やる気を使わなかった"); }
                if (inv.charmStamina) { inv.charmStamina = false; freeSta = true; notes.Add(b.Item(ItemId.CharmStamina).name + "：体力を使わなかった"); }
            }
            if (!freeSta && inv.permStamina && rng.NextDouble() < b.permStaminaFreeChance)
            {
                freeSta = true;
                notes.Add(b.Item(ItemId.PermStamina).name + "：体力を使わなかった");
            }
            int motCost = freeMot ? 0 : DrawMotivationCost(s, b);
            d.motivation = Apply(s, -motCost, 0);
            d.stamina = freeSta ? 0 : Apply(s, 0, -b.drawStaminaCost);
            d.note = string.Join("\n", notes);
            d.progressPercent = s.ProgressPercent - beforePct;

            if (rng.NextDouble() < SickChance(s.stamina, b))
            {
                s.sick = true;
                d.becameSick = true;
            }
            return d;
        }

        /// <summary>原稿で使うやる気（推しのアクリルスタンドで減る）。</summary>
        public static int DrawMotivationCost(GameState s, GameBalance b) =>
            s.inventory.permMotivation ? Mathf.RoundToInt(b.drawMotivationCost * b.permMotivationCostRate) : b.drawMotivationCost;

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
                    d.gotItem = RollOshiStrongDrop(s, b, rng);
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

        /// <summary>推し活（強）で時々アイテムを持ち帰る（2026-12-06、Litasan）。同じものをもう持っていたらもらえない。</summary>
        static ItemId RollOshiStrongDrop(GameState s, GameBalance b, System.Random rng)
        {
            if (DebugSettings.oshiDropAlways)
            {
                // デバッグ：まだ持っていないものから必ず1つ
                var free = new System.Collections.Generic.List<ItemId>();
                foreach (var c in new[] { ItemId.CharmMotivation, ItemId.CharmStamina, ItemId.CharmBoth })
                    if (s.inventory.HasRoomFor(c)) free.Add(c);
                if (free.Count == 0) return ItemId.None;
                var pick = free[rng.Next(free.Count)];
                s.inventory.Add(pick);
                return pick;
            }
            if (rng.NextDouble() >= b.oshiStrongDropChance) return ItemId.None;
            var w = b.oshiStrongDropWeights;
            int total = Mathf.Max(1, w.x + w.y + w.z);
            int r = rng.Next(total);
            var id = r < w.x ? ItemId.CharmMotivation : r < w.x + w.y ? ItemId.CharmStamina : ItemId.CharmBoth;
            if (!s.inventory.HasRoomFor(id)) return ItemId.None;
            s.inventory.Add(id);
            return id;
        }

        /// <summary>原稿中にエナドリ・カップ麺を使う。持っていなければ何もしない。</summary>
        public static bool UseConsumable(ItemId id, GameState s, GameBalance b, out Delta d)
        {
            d = new Delta();
            if (!s.inventory.Has(id)) return false;
            var item = b.Item(id);
            s.inventory.Remove(id);
            if (item.stamina != 0) d.stamina = Apply(s, 0, item.stamina);
            if (item.motivation != 0) d.motivation = Apply(s, item.motivation, 0);
            return true;
        }

        /// <summary>買えるか。買えないときは理由を返す。</summary>
        public static string WhyCannotBuy(ItemId id, GameState s, GameBalance b)
        {
            var item = b.Item(id);
            if (s.inventory.Has(id)) return "もう持っている。";
            if (!s.inventory.HasRoomFor(id))
                return Inventory.IsDrink(id) ? "エナドリはどちらか1本しか持てない。" : "カップ麺はどちらか1個しか持てない。";
            if (s.money < item.price) return "お金が足りない。";
            return null;
        }

        public static bool Buy(ItemId id, GameState s, GameBalance b)
        {
            if (WhyCannotBuy(id, s, b) != null) return false;
            s.AddMoney(-b.Item(id).price);
            s.inventory.Add(id);
            return true;
        }

        /// <summary>やる気・体力を足し、実際に変わった量を返す（上限・下限で切れた分を除く）。</summary>
        public static int Apply(GameState s, int motivation, int stamina)
        {
            if (motivation != 0)
            {
                if (motivation < 0 && DebugSettings.noMotivationCost) return 0;
                int before = s.motivation;
                s.AddMotivation(motivation);
                return s.motivation - before;
            }
            if (stamina < 0 && DebugSettings.noStaminaCost) return 0;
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
