using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Developer-only daylight preview keyed to the World Clock (GDD Configurable World Time / DEC-002 Day/Night are
    // still *Proposed*). Plain C#, deterministic: the same seconds-of-day always give the same pitch, yaw and intensity.
    // These keyframes are soft placeholder preview values, not final art direction, timings or player settings.
    public static class DaylightPreviewCurve
    {
        public readonly struct Key
        {
            public readonly float Minute;    // minute of day, 0..1440
            public readonly float Pitch;     // degrees above the horizon (light X rotation)
            public readonly float Yaw;       // degrees (light Y rotation); interpolated along the shortest arc
            public readonly float Intensity;

            public Key(float minute, float pitch, float yaw, float intensity)
            {
                Minute = minute;
                Pitch = pitch;
                Yaw = yaw;
                Intensity = intensity;
            }
        }

        // Soft preview values. The sun swings 15° of yaw per hour (one turn a day) so every segment, including the
        // 19:30 → 00:00 wrap, is a short continuous arc. Night keeps a low, dim "moonlight" key above the horizon
        // instead of a light pointing up from below (intended to keep the valley legible; not yet checked by eye).
        private static readonly Key[] Keys =
        {
            new(0f,    38f, -150f,   .12f), // 00:00 night
            new(270f,  20f,  -82.5f, .12f), // 04:30 late night
            new(330f,   4f,  -67.5f, .35f), // 05:30 dawn
            new(420f,  18f,  -45f,   .95f), // 07:00 morning
            new(720f,  62f,   30f,  1.40f), // 12:00 midday
            new(1020f, 22f,  105f,  1.00f), // 17:00 afternoon
            new(1110f,  4f,  127.5f, .35f), // 18:30 dusk
            new(1170f, 20f,  142.5f, .12f), // 19:30 night
        };

        public static int KeyCount => Keys.Length;
        public static Key GetKey(int index) => Keys[index];

        // Evaluates the curve at any seconds-of-day; values outside [0, 86400) wrap, so 24:00 equals 00:00.
        // NaN or infinite input evaluates as 00:00. Piecewise linear: continuous everywhere, midnight included.
        public static void Evaluate(double secondsOfDay, out float pitch, out float yaw, out float intensity)
        {
            double minute = double.IsNaN(secondsOfDay) || double.IsInfinity(secondsOfDay) ? 0d : secondsOfDay / 60d;
            minute %= WorldClock.MinutesPerDay;
            if (minute < 0d) minute += WorldClock.MinutesPerDay;

            int last = Keys.Length - 1;
            Key a = Keys[last];
            Key b = Keys[0];
            double start = a.Minute - WorldClock.MinutesPerDay;
            double end = b.Minute;
            if (minute >= Keys[last].Minute)
            {
                start = a.Minute;
                end = b.Minute + WorldClock.MinutesPerDay;
            }
            else
            {
                for (int i = 0; i < last; i++)
                {
                    if (minute >= Keys[i].Minute && minute < Keys[i + 1].Minute)
                    {
                        a = Keys[i];
                        b = Keys[i + 1];
                        start = a.Minute;
                        end = b.Minute;
                        break;
                    }
                }
            }

            float t = (float)((minute - start) / (end - start));
            pitch = a.Pitch + (b.Pitch - a.Pitch) * t;
            yaw = Mathf.Repeat(a.Yaw + Mathf.DeltaAngle(a.Yaw, b.Yaw) * t + 180f, 360f) - 180f;
            intensity = a.Intensity + (b.Intensity - a.Intensity) * t;
        }
    }

    // Opt-in, developer-only. Drives ONLY the rotation and intensity of the one directional Light it is given, from
    // PrototypeWorldClock. Added by ValleyTrailCourse only when its "Daylight preview" toggle is on (default off).
    // Never searches for lights and never touches RenderSettings, ambient, sky, fog, colour, shadows or weather.
    // Initialize is one-shot: the clock and Light cannot be swapped later. A property that already holds the curve
    // value is not written and therefore not restored. On disable/destroy, or if the World Clock is destroyed, it
    // restores only values it actually wrote, and only where they still hold what it wrote; if anything else writes
    // the same property, the preview yields that property for good (no tug of war).
    public sealed class PrototypeDaylightPreview : MonoBehaviour
    {
        // Changes smaller than these are skipped: no Transform/Light write unless the value really moved.
        public const float AngleWriteThreshold = .01f;
        public const float IntensityWriteThreshold = .001f;

        private PrototypeWorldClock worldClock;
        private Light sun;
        private Transform sunTransform;
        private bool initialized;

        private bool active;
        private bool started;
        private bool ownsRotation;
        private bool ownsIntensity;
        private bool wroteRotation;
        private bool wroteIntensity;
        private Quaternion baselineLocalRotation;
        private float baselineIntensity;
        // What the light should hold if nobody else touched it: the baseline until we write, then our last write.
        private Quaternion expectedLocalRotation;
        private float expectedIntensity;
        private float lastPitch;
        private float lastYaw;
        private float lastIntensity;

        public bool IsInitialized => initialized;
        public bool IsDriving => active && (ownsRotation || ownsIntensity);
        public bool OwnsRotation => active && ownsRotation;
        public bool OwnsIntensity => active && ownsIntensity;
        public Light Target => sun;
        // Diagnostics for developer checks: property writes and restores actually made on the light.
        public int WriteCount { get; private set; }
        public int RestoreCount { get; private set; }

        // One-shot. A second call is refused (returns false, warning) so the driver never holds one Light's restore
        // point while driving another. To bind a different Light, destroy this component and add a new one.
        public bool Initialize(PrototypeWorldClock clock, Light directionalSun)
        {
            if (initialized)
            {
                Debug.LogWarning("Daylight preview: already initialized; the clock and Light cannot be changed (add a new component instead).");
                return false;
            }
            worldClock = clock;
            sun = directionalSun;
            sunTransform = sun != null ? sun.transform : null;
            initialized = true;
            if (isActiveAndEnabled)
            {
                Acquire();
            }
            return true;
        }

        public static bool IsValidTarget(Light light) => light != null && light.type == LightType.Directional;

        private void OnEnable()
        {
            if (initialized)
            {
                Acquire();
            }
        }

        private void OnDisable() => Release();

        private void Acquire()
        {
            if (active)
            {
                return;
            }
            if (worldClock == null)
            {
                Debug.LogWarning("Daylight preview: no World Clock; preview stays off.");
                return;
            }
            if (sun == null)
            {
                Debug.LogWarning("Daylight preview: no Light assigned (ValleyTrailCourse > Daylight preview sun); preview stays off.");
                return;
            }
            if (sun.type != LightType.Directional)
            {
                Debug.LogWarning($"Daylight preview: '{sun.name}' is a {sun.type} light, not Directional; preview stays off.");
                return;
            }

            baselineLocalRotation = sunTransform.localRotation;
            baselineIntensity = sun.intensity;
            expectedLocalRotation = baselineLocalRotation;
            expectedIntensity = baselineIntensity;
            ownsRotation = true;
            ownsIntensity = true;
            wroteRotation = false;
            wroteIntensity = false;
            started = false;
            active = true;
            Apply();
        }

        private void Release()
        {
            if (!active)
            {
                return;
            }
            active = false;
            if (sun == null)
            {
                return;
            }
            if (ownsRotation && wroteRotation && SameRotation(sunTransform.localRotation, expectedLocalRotation))
            {
                sunTransform.localRotation = baselineLocalRotation;
                RestoreCount++;
            }
            if (ownsIntensity && wroteIntensity && sun.intensity == expectedIntensity)
            {
                sun.intensity = baselineIntensity;
                RestoreCount++;
            }
        }

        private void LateUpdate()
        {
            if (active)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (worldClock == null)
            {
                // The bound World Clock was destroyed: hand back what we still own and stop (Release copes with a
                // missing sun too).
                Debug.LogWarning("Daylight preview: World Clock is gone; restoring owned sun values and stopping.");
                Release();
                return;
            }
            if (sun == null)
            {
                // The light was destroyed: nothing left to drive or restore.
                active = false;
                return;
            }
            if (sun.type != LightType.Directional)
            {
                Debug.LogWarning($"Daylight preview: '{sun.name}' is no longer Directional; preview yields it.");
                ownsRotation = false;
                ownsIntensity = false;
                active = false;
                return;
            }

            if (started)
            {
                if (ownsRotation && !SameRotation(sunTransform.localRotation, expectedLocalRotation))
                {
                    ownsRotation = false;
                    Debug.LogWarning("Daylight preview: sun rotation was changed elsewhere; preview stops driving rotation.");
                }
                if (ownsIntensity && sun.intensity != expectedIntensity)
                {
                    ownsIntensity = false;
                    Debug.LogWarning("Daylight preview: sun intensity was changed elsewhere; preview stops driving intensity.");
                }
            }

            DaylightPreviewCurve.Evaluate(worldClock.Clock.SecondsOfDay, out float pitch, out float yaw, out float intensity);
            if (ownsRotation)
            {
                Quaternion target = Quaternion.Euler(pitch, yaw, 0f);
                bool needed = started
                    ? Mathf.Abs(pitch - lastPitch) >= AngleWriteThreshold || Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) >= AngleWriteThreshold
                    : AngleBetween(sunTransform.rotation, target) >= AngleWriteThreshold;
                if (needed)
                {
                    sunTransform.rotation = target;
                    expectedLocalRotation = sunTransform.localRotation;
                    wroteRotation = true;
                    WriteCount++;
                }
                if (needed || !started)
                {
                    lastPitch = pitch;
                    lastYaw = yaw;
                }
            }
            if (ownsIntensity)
            {
                bool needed = Mathf.Abs(intensity - (started ? lastIntensity : sun.intensity)) >= IntensityWriteThreshold;
                if (needed)
                {
                    sun.intensity = intensity;
                    expectedIntensity = sun.intensity;
                    wroteIntensity = true;
                    WriteCount++;
                }
                if (needed || !started)
                {
                    lastIntensity = intensity;
                }
            }
            started = true;
        }

        // Exact component match: what we wrote is read back bit for bit unless someone else wrote.
        private static bool SameRotation(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        // Small-angle-accurate angle in degrees (Quaternion.Angle reports 0 below ~0.16°).
        private static float AngleBetween(Quaternion a, Quaternion b)
        {
            Quaternion d = Quaternion.Inverse(a) * b;
            float v = Mathf.Sqrt(d.x * d.x + d.y * d.y + d.z * d.z);
            return 2f * Mathf.Atan2(v, Mathf.Abs(d.w)) * Mathf.Rad2Deg;
        }
    }
}
