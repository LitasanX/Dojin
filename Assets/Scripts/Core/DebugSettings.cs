using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// デバッグモードの設定（2026-12-06、Litasan）。行動選択の「デバッグ」から変える。
    /// Editor と開発ビルドだけで使える（製品版ではボタンを出さない）。ゲームを起動している間だけ覚えておく。
    /// </summary>
    public static class DebugSettings
    {
        public static bool Enabled => Application.isEditor || Debug.isDebugBuild;

        /// <summary>やる気が減らない（原稿・バイト・通知など、減るものすべて）。</summary>
        public static bool noMotivationCost;
        /// <summary>体力が減らない（原稿・バイト・推し活（強）・エナドリなど、減るものすべて）。</summary>
        public static bool noStaminaCost;
        /// <summary>原稿の5秒目にスマホの通知が必ず来る。</summary>
        public static bool forceEvent;
        /// <summary>来る通知（GameBalance.suddenEvents の番号）。-1 ならランダム。</summary>
        public static int forcedEventIndex = -1;
        /// <summary>推し活（強）で必ずアイテムを持ち帰る（まだ持っていないものから）。</summary>
        public static bool oshiDropAlways;
        /// <summary>②-1 のキャラ以外の動きのパターン（BeatMotion.Pattern。0＝なし）。-1 なら GameBalance.drawMotionPattern（本採用の動き）。</summary>
        public static int beatPattern = -1;
        /// <summary>②-1 の数字の見せ方（NumberPop.Style の番号）。-1 なら GameBalance.numberPattern。</summary>
        public static int numberPattern = -1;

        public static void Reset()
        {
            noMotivationCost = noStaminaCost = forceEvent = oshiDropAlways = false;
            forcedEventIndex = -1;
            beatPattern = -1;
            numberPattern = -1;
        }
    }
}
