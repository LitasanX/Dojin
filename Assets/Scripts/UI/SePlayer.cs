using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// 効果音を鳴らす（2026-12-08、Litasan）。GameFlow がプレイ中に BGM と一緒に作る。曲は GameBalance の「音」。
    /// 使い方：SePlayer.Play(balance.seXxx)。
    /// </summary>
    public class SePlayer : MonoBehaviour
    {
        AudioSource source;

        /// <summary>テスト用：鳴らした音の名前（新しいものが後ろ、最大 20）。</summary>
        public static readonly System.Collections.Generic.List<string> History = new System.Collections.Generic.List<string>();

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
        }

        public static void Play(AudioClip clip)
        {
            var f = GameFlow.Instance;
            if (f == null || f.Se == null || clip == null) return;
            f.Se.source.PlayOneShot(clip, f.balance.seVolume);
            History.Add(clip.name);
            if (History.Count > 20) History.RemoveAt(0);
        }
    }
}
