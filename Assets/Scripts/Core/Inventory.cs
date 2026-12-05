namespace Dojin
{
    public enum ItemId
    {
        None,
        Drink,            // エナドリ
        DrinkPremium,     // 高級エナドリ
        Ramen,            // カップ麺
        RamenPremium,     // 高級カップ麺
        PermMotivation,   // 永続：原稿のやる気の消費 -20%
        PermStamina,      // 永続：原稿で 20% の確率で体力を消費しない
        CharmMotivation,  // 推し活（強）の持ち帰り：次の原稿でやる気を消費しない
        CharmStamina,     // 推し活（強）の持ち帰り：次の原稿で体力を消費しない
        CharmBoth,        // 推し活（強）の持ち帰り：上の両方
    }

    /// <summary>
    /// 持ち物（2026-12-06、Litasan）。
    /// エナドリ枠（エナドリ・高級エナドリで共通）とカップ麺枠（カップ麺・高級カップ麺で共通）は1つずつ。
    /// 永続アイテム・推し活（強）の持ち帰りは、それぞれ1つまで。
    /// ステージをまたいで持ち越す（期限切れでやり直すときは、そのステージの始めの持ち物に戻す）。
    /// </summary>
    public class Inventory
    {
        public ItemId drink;   // None / Drink / DrinkPremium
        public ItemId ramen;   // None / Ramen / RamenPremium
        public bool permMotivation;
        public bool permStamina;
        public bool charmMotivation;
        public bool charmStamina;
        public bool charmBoth;

        public Inventory Clone() => (Inventory)MemberwiseClone();

        public static bool IsDrink(ItemId id) => id == ItemId.Drink || id == ItemId.DrinkPremium;
        public static bool IsRamen(ItemId id) => id == ItemId.Ramen || id == ItemId.RamenPremium;

        public bool Has(ItemId id) => id switch
        {
            ItemId.Drink or ItemId.DrinkPremium => drink == id,
            ItemId.Ramen or ItemId.RamenPremium => ramen == id,
            ItemId.PermMotivation => permMotivation,
            ItemId.PermStamina => permStamina,
            ItemId.CharmMotivation => charmMotivation,
            ItemId.CharmStamina => charmStamina,
            ItemId.CharmBoth => charmBoth,
            _ => false,
        };

        /// <summary>入れる場所（枠）が空いているか。</summary>
        public bool HasRoomFor(ItemId id) => id switch
        {
            ItemId.Drink or ItemId.DrinkPremium => drink == ItemId.None,
            ItemId.Ramen or ItemId.RamenPremium => ramen == ItemId.None,
            _ => !Has(id),
        };

        public void Add(ItemId id)
        {
            switch (id)
            {
                case ItemId.Drink: case ItemId.DrinkPremium: drink = id; break;
                case ItemId.Ramen: case ItemId.RamenPremium: ramen = id; break;
                case ItemId.PermMotivation: permMotivation = true; break;
                case ItemId.PermStamina: permStamina = true; break;
                case ItemId.CharmMotivation: charmMotivation = true; break;
                case ItemId.CharmStamina: charmStamina = true; break;
                case ItemId.CharmBoth: charmBoth = true; break;
            }
        }

        public void Remove(ItemId id)
        {
            switch (id)
            {
                case ItemId.Drink: case ItemId.DrinkPremium: if (drink == id) drink = ItemId.None; break;
                case ItemId.Ramen: case ItemId.RamenPremium: if (ramen == id) ramen = ItemId.None; break;
                case ItemId.PermMotivation: permMotivation = false; break;
                case ItemId.PermStamina: permStamina = false; break;
                case ItemId.CharmMotivation: charmMotivation = false; break;
                case ItemId.CharmStamina: charmStamina = false; break;
                case ItemId.CharmBoth: charmBoth = false; break;
            }
        }

        /// <summary>持っているものを並べる（表示の順）。</summary>
        public System.Collections.Generic.IEnumerable<ItemId> All()
        {
            if (drink != ItemId.None) yield return drink;
            if (ramen != ItemId.None) yield return ramen;
            if (charmBoth) yield return ItemId.CharmBoth;
            if (charmMotivation) yield return ItemId.CharmMotivation;
            if (charmStamina) yield return ItemId.CharmStamina;
            if (permMotivation) yield return ItemId.PermMotivation;
            if (permStamina) yield return ItemId.PermStamina;
        }
    }
}
