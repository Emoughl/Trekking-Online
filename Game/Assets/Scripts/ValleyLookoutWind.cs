using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Local environmental audio for the bare moraine lip. Position, not camera yaw or route
    // progress, controls exposure. This voice never changes the scene listener or gameplay.
    public sealed class ValleyLookoutWind : MonoBehaviour
    {
        private Transform walker;
        private Vector3 lookout;
        private PrototypeSurvival survival;
        private AudioListener listener;
        private AudioSource source;
        private AudioClip clip;
        private bool requested;
        private bool focused;
        private bool paused;

        public float TargetGain { get; private set; }
        public float CurrentGain { get; private set; }
        public int ScheduledStartCount { get; private set; }

        internal static ValleyLookoutWind TryCreate(Transform owner, Transform walker, Vector3 lookout,
            PrototypeSurvival survival, AudioListener sceneListener)
        {
            if (owner == null || walker == null || survival == null || sceneListener == null
                || !LookoutWindSignal.Finite(lookout.x) || !LookoutWindSignal.Finite(lookout.y)
                || !LookoutWindSignal.Finite(lookout.z)) return null;

            var clip = AudioClip.Create("ValleyTrail Exposed Lookout Wind", LookoutWindPcm.SampleCount, 1,
                LookoutWindPcm.SampleRate, false);
            if (clip == null) return null;
            if (!clip.SetData(LookoutWindPcm.Make(), 0))
            {
                Destroy(clip);
                return null;
            }

            var node = new GameObject("ValleyTrail Lookout Wind");
            node.transform.SetParent(owner, false);
            var wind = node.AddComponent<ValleyLookoutWind>();
            wind.walker = walker;
            wind.lookout = lookout;
            wind.survival = survival;
            wind.listener = sceneListener;
            wind.focused = Application.isFocused;
            wind.clip = clip;
            wind.source = node.AddComponent<AudioSource>();
            wind.source.playOnAwake = false;
            wind.source.loop = true;
            wind.source.volume = 0f;
            wind.source.spatialBlend = 0f; // area exposure is already measured at the hiker, not the orbiting listener
            wind.source.dopplerLevel = 0f;
            wind.source.priority = 190; // give stock steps and boot scrape first use of real voices
            wind.source.clip = clip;
            survival.ExpeditionRepositioned += wind.Silence;
            return wind;
        }

        private void LateUpdate()
        {
            if (!focused || paused || Time.timeScale <= 0f || walker == null || !walker.gameObject.activeInHierarchy
                || listener == null || !listener.isActiveAndEnabled || AudioListener.pause
                || source == null || !source.isActiveAndEnabled || clip == null || source.clip != clip)
            {
                Silence();
                return;
            }

            Vector3 offset = walker.position - lookout;
            TargetGain = LookoutWindSignal.Target(offset.x, offset.y, offset.z);
            if (TargetGain <= 0f || (!requested && TargetGain < LookoutWindSignal.StartGain))
            {
                StopVoice();
                return;
            }

            if (!requested)
            {
                source.Play(); // once from zero gain; an interrupted/inactive backend does not spam Play
                requested = true;
                ScheduledStartCount++;
                return;
            }

            SetGain(LookoutWindSignal.Next(CurrentGain, TargetGain, Time.unscaledDeltaTime));
        }

        private void SetGain(float gain)
        {
            if (CurrentGain == gain) return;
            CurrentGain = gain;
            if (source != null) source.volume = gain;
        }

        private void StopVoice()
        {
            SetGain(0f);
            if (requested && source != null) source.Stop();
            requested = false;
        }

        private void Silence()
        {
            TargetGain = 0f;
            StopVoice();
        }

        private void OnApplicationFocus(bool value)
        {
            focused = value;
            if (!value) Silence();
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (value) Silence();
        }

        private void OnDisable() => Silence();

        private void OnDestroy()
        {
            if (survival != null) survival.ExpeditionRepositioned -= Silence;
            Silence();
            if (source != null && source.clip == clip) source.clip = null;
            if (clip != null) Destroy(clip);
        }
    }

    internal static class LookoutWindSignal
    {
        internal const float MaxGain = .11f;
        internal const float StartGain = .0005f;
        internal const float FadeSeconds = .48f;

        internal static float Target(float x, float heightFromLookout, float z)
        {
            if (!Finite(x) || !Finite(heightFromLookout) || !Finite(z) || heightFromLookout <= -4f)
                return 0f;
            float distanceSq = x * x + z * z;
            if (distanceSq >= 196f) return 0f;
            float distance = (float)Math.Sqrt(distanceSq);
            return MaxGain * Smooth((14f - distance) / 8f) * Smooth((heightFromLookout + 4f) / 2f);
        }

        // Attack is time based. The falling spatial envelope itself is smooth and is a hard
        // upper bound: a hike out of range or a restored pose outside never leaks leftover wind.
        internal static float Next(float previous, float target, float seconds)
        {
            if (!Finite(target) || target <= 0f) return 0f;
            target = Math.Min(target, MaxGain);
            if (!Finite(previous) || previous < 0f) previous = 0f;
            if (!Finite(seconds) || seconds < 0f) seconds = 0f;
            return Math.Min(target, previous + MaxGain * (Math.Min(seconds, .1f) / FadeSeconds));
        }

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static float Smooth(float value)
        {
            float t = Math.Max(0f, Math.Min(1f, value));
            return t * t * (3f - 2f * t);
        }
    }

    // Original circular, low-band turbulence. No sample library, Unity random state, streaming,
    // playback callback or per-frame allocation. The first pass primes real cyclical filter history.
    internal static class LookoutWindPcm
    {
        internal const int SampleRate = 24000;
        internal const int SampleCount = 8 * SampleRate;
        internal const float Peak = .28f;

        // Off-beat variations in air pressure and grain, not a periodic note or hard gust trigger.
        private static readonly double[] Pressure = { .71, .67, .88, .78, .99, .72, .85, .65 };
        private static readonly double[] Texture = { .88, .72, .95, .73, .82, .91, .69, .81 };

        internal static float[] Make()
        {
            var data = new float[SampleCount];
            double lowA = 0d, lowB = 0d, bodyA = 0d, bodyB = 0d, airA = 0d, airB = 0d, rimA = 0d, rimB = 0d;
            double low = Step(42d), body = Step(178d), air = Step(540d), rim = Step(1030d);
            double sum = 0d;
            for (int pass = 0; pass < 2; pass++)
            {
                uint noise = 0x4c98a7dfu;
                for (int i = 0; i < data.Length; i++)
                {
                    noise ^= noise << 13;
                    noise ^= noise >> 17;
                    noise ^= noise << 5;
                    double n = (noise >> 8) / 8388608d - 1d;
                    lowA += low * (n - lowA);
                    lowB += low * (lowA - lowB);
                    bodyA += body * (n - bodyA);
                    bodyB += body * (bodyA - bodyB);
                    airA += air * (n - airA);
                    airB += air * (airA - airB);
                    rimA += rim * (n - rimA);
                    rimB += rim * (rimA - rimB);
                    if (pass == 0) continue;
                    int cell = i / SampleRate;
                    int next = (cell + 1) % Pressure.Length;
                    double u = (i % SampleRate) / (double)SampleRate;
                    double blend = u * u * (3d - 2d * u);
                    double pressure = Pressure[cell] + (Pressure[next] - Pressure[cell]) * blend;
                    double texture = Texture[cell] + (Texture[next] - Texture[cell]) * blend;
                    double value = pressure * (1.7d * (bodyB - lowB)
                        + texture * (.46d * (airB - bodyB) + .10d * (rimB - airB)));
                    data[i] = (float)value;
                    sum += data[i];
                }
            }

            float mean = (float)(sum / data.Length);
            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] -= mean;
                peak = Math.Max(peak, Math.Abs(data[i]));
            }
            if (peak > 0f)
            {
                float scale = Peak / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= scale;
            }
            return data;
        }

        private static double Step(double hz) => 1d - Math.Exp(-2d * Math.PI * hz / SampleRate);
    }
}
