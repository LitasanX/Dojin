using System.Collections;
using UnityEngine;

namespace Dojin
{
    /// <summary>
    /// BGM を流す（2026-12-08、Litasan）。GameFlow がプレイ中に作る。曲は GameBalance の「音」。
    /// 1曲ずつ、ループで流す。切り替えるときは短くフェードする。
    /// MusicTime（曲の頭からの秒数）は、拍に合わせて動かす BeatMotion が使う。オーディオの時計（dspTime）に合わせつつ、毎フレームなめらかに進める。
    /// </summary>
    public class BgmPlayer : MonoBehaviour
    {
        const double StartDelay = 0.05; // 鳴らし始めを少し先にして、頭の時刻をきっちり決める
        const float FadeTime = 0.4f;

        AudioSource source;
        float volume = 1f;
        Coroutine fade;
        double dspStart;     // 曲の頭が鳴った（鳴る）オーディオの時刻
        double smoothStart;  // 同じ時刻を Time.unscaledTimeAsDouble で表したもの（ずれを少しずつ直す）

        readonly System.Collections.Generic.Dictionary<AudioClip, int> resumeAt = new System.Collections.Generic.Dictionary<AudioClip, int>();

        public AudioClip Current => source != null && source.isPlaying ? source.clip : null;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.ignoreListenerPause = true;
        }

        /// <summary>
        /// 曲を流す。同じ曲が流れていれば何もしない。前に止めた曲なら続きから（restart なら頭から）。
        /// </summary>
        public void Play(AudioClip clip, float vol, bool restart = false)
        {
            if (clip == null) { Stop(); return; }
            volume = vol;
            bool fading = fade != null;
            if (fade != null) { StopCoroutine(fade); fade = null; }
            if (!restart && source.isPlaying && source.clip == clip) { source.volume = volume; return; }
            if (source.isPlaying && !fading) Remember(); // 切り替えるときは、前の曲の位置を覚えておく
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            int from = !restart && resumeAt.TryGetValue(clip, out int at) ? at : 0;
            source.timeSamples = from;
            double fromSec = from / (double)clip.frequency;
            dspStart = AudioSettings.dspTime + StartDelay - fromSec;
            smoothStart = Time.unscaledTimeAsDouble + StartDelay - fromSec;
            source.PlayScheduled(AudioSettings.dspTime + StartDelay);
        }

        void Remember()
        {
            if (source.clip != null) resumeAt[source.clip] = source.timeSamples;
        }

        /// <summary>フェードして止める。</summary>
        public void Stop()
        {
            if (!source.isPlaying) return;
            if (fade != null) StopCoroutine(fade);
            Remember();
            fade = StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            float v0 = source.volume;
            for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(v0, 0f, t / FadeTime);
                yield return null;
            }
            source.Stop();
            source.volume = volume;
            fade = null;
        }

        /// <summary>今流れている曲の、頭からの秒数（ループしても増え続ける。続きから流したときはその位置から）。流れていなければ -1。</summary>
        public double MusicTime
        {
            get
            {
                if (source == null || source.clip == null || !source.isPlaying) return -1;
                return Time.unscaledTimeAsDouble - smoothStart;
            }
        }

        void Update()
        {
            if (source == null || !source.isPlaying) return;
            // オーディオの時計とのずれを少しずつ直す（dspTime はとびとびに進むので、そのまま使うとカクつく）
            double audioT = AudioSettings.dspTime - dspStart;
            double smoothT = Time.unscaledTimeAsDouble - smoothStart;
            double err = smoothT - audioT;
            if (System.Math.Abs(err) > 0.2) smoothStart += err;      // 大きくずれたら合わせ直す（止まった・飛んだとき）
            else smoothStart += err * 0.05;
        }
    }
}
