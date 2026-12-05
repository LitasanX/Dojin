using System.Collections.Generic;

namespace Dojin
{
    /// <summary>
    /// 手に入れたことがあるもの：コレクション（効果なし）と、アイテム（ItemKey）。2026-12-06、Litasan。
    /// セーブはまだないので、ゲームを起動している間だけ覚えておく（「最初から」でも消えない）。
    /// </summary>
    public static class CollectionBook
    {
        static readonly HashSet<string> got = new HashSet<string>();

        public static bool Has(string id) => got.Contains(id);

        /// <summary>手に入れる。初めてなら true（「NEW」を出す）。</summary>
        public static bool Add(string id) => got.Add(id);

        public static int Count => got.Count;

        /// <summary>アイテム（エナドリなど）を手に入れたことの記録に使う名前。</summary>
        public static string ItemKey(ItemId id) => "item:" + id;
    }
}
