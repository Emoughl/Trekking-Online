using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // A single, short spatial voice owned by ValleyTrail. It never owns a listener, a preference or a gameplay timer.
    public sealed class ValleyWetRockScrape : MonoBehaviour
    {
        private const float VoiceVolume = .32f;
        private AudioListener listener;
        private AudioSource source;
        private AudioClip clip;

        public int ConfirmedScrapeCount { get; private set; }
        public int ScheduledScrapeCount { get; private set; }
        public Vector3 LastConfirmedContact { get; private set; }
        internal bool IsPlaying => source != null && source.isPlaying;

        internal static ValleyWetRockScrape Create(Transform owner, AudioListener sceneListener)
        {
            if (owner == null || sceneListener == null) return null;
            var node = new GameObject("ValleyTrail Wet Rock Scrape");
            node.transform.SetParent(owner, false);
            var voice = node.AddComponent<ValleyWetRockScrape>();
            voice.listener = sceneListener;
            voice.source = node.AddComponent<AudioSource>();
            voice.source.playOnAwake = false;
            voice.source.loop = false;
            voice.source.volume = VoiceVolume;
            voice.source.spatialBlend = 1f;
            voice.source.dopplerLevel = 0f;
            voice.source.rolloffMode = AudioRolloffMode.Logarithmic;
            voice.source.minDistance = .8f;
            voice.source.maxDistance = 8f;

            voice.clip = AudioClip.Create("ValleyTrail Wet Rock Boot Scrape", WetRockScrapePcm.SampleCount, 1,
                WetRockScrapePcm.SampleRate, false);
            if (voice.clip != null && voice.clip.SetData(WetRockScrapePcm.Make(), 0))
                voice.source.clip = voice.clip;
            return voice;
        }

        internal void Confirm(Vector3 contact)
        {
            ConfirmedScrapeCount++;
            LastConfirmedContact = contact;
            // An inactive/listener-free setup still observes the true contact without attempting audible playback.
            if (listener == null || !listener.isActiveAndEnabled || source == null || !source.isActiveAndEnabled
                || source.clip == null) return;

            source.transform.position = contact + Vector3.up * .055f;
            source.Play(); // reuse the voice; never layer a PlayOneShot on top of an unfinished voice
            ScheduledScrapeCount++;
        }

        internal void Stop()
        {
            if (source != null) source.Stop(); // also cancel a voice paused by the existing listener
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            if (clip != null) Destroy(clip);
        }
    }

    // Original mono effect, no sources, downloads or engine random state. One gentle heel contact, granular
    // band-limited boot scuff and quick fading grit. Pure synthesis runs only once at creation, not on movement.
    internal static class WetRockScrapePcm
    {
        internal const int SampleRate = 24000;
        internal const int SampleCount = 4800;
        internal const float Peak = .27f;

        internal static float[] Make()
        {
            var data = new float[SampleCount];
            uint noiseState = 0x81926d5bu;
            double slow = 0d, fast = 0d, peak = 0d;
            for (int i = 0; i < data.Length; i++)
            {
                double t = i / (double)(SampleCount - 1);
                noiseState ^= noiseState << 13;
                noiseState ^= noiseState >> 17;
                noiseState ^= noiseState << 5;
                double n = (noiseState >> 8) / 8388608d - 1d;
                slow += .055d * (n - slow);
                fast += .34d * (n - fast);
                double grit = .78d * (fast - slow) + .14d * (n - fast);
                double grain = .78d + .14d * Math.Sin(2d * Math.PI * 13d * t)
                    + .08d * Math.Sin(2d * Math.PI * 23d * t);
                double heel = .16d * Math.Sin(2d * Math.PI * 20d * t) * Math.Exp(-24d * t);
                double env = Smooth(t / .035d) * Smooth((1d - t) / .31d) * Math.Exp(-1.9d * t);
                double value = env * (grit * grain + heel);
                data[i] = (float)value;
                peak = Math.Max(peak, Math.Abs(data[i]));
            }

            float scale = peak > 0d ? (float)(Peak / peak) : 0f;
            for (int i = 0; i < data.Length; i++)
                data[i] *= scale;
            return data;
        }

        private static double Smooth(double t)
        {
            t = Math.Min(1d, Math.Max(0d, t));
            return t * t * (3d - 2d * t);
        }
    }
}
