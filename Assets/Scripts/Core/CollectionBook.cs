using System.Collections.Generic;

namespace Dojin
{
    /// <summary>
    /// 手に入れたコレクション（効果なし。2026-12-06、Litasan）。
    /// セーブはまだないので、ゲームを起動している間だけ覚えておく（「最初から」でも消えない）。
    /// </summary>
    public static class CollectionBook
    {
        static readonly HashSet<string> got = new HashSet<string>();

        public static bool Has(string id) => got.Contains(id);

        /// <summary>手に入れる。初めてなら true（「NEW」を出す）。</summary>
        public static bool Add(string id) => got.Add(id);

        public static int Count => got.Count;
    }
}
