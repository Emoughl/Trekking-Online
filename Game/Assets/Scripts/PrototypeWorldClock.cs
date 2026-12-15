using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Drives a WorldClock from real (unscaled) frame time, so Unity Time.timeScale does not change the clock.
    // Movement, physics, animation, camera and survival do not read it.
    public sealed class PrototypeWorldClock : MonoBehaviour
    {
        // A single finite frame longer than this (load hitch, window refocus, breakpoint) adds only this much real
        // time. NaN, infinite, zero or negative frame times add nothing.
        public const float MaxFrameRealSeconds = 1f;

        public WorldClock Clock { get; private set; } = new();

        // Developer configuration (ValleyTrailCourse Inspector fields). An invalid start time falls back to 07:00
        // and an invalid rate to 12x, each with its own warning (both invalid: two warnings). Not a player setting.
        public void Configure(int startHour, int startMinute, float rate)
        {
            Clock = new WorldClock(startHour, startMinute, rate);
            if (Clock.UsedFallbackStart)
            {
                Debug.LogWarning($"World Clock: start {startHour}:{startMinute} is not a valid 24h time; using {WorldClock.FormatHhMm(WorldClock.DefaultStartHour * 60 + WorldClock.DefaultStartMinute)}.");
            }
            if (Clock.UsedFallbackRate)
            {
                Debug.LogWarning($"World Clock: rate {rate} is outside (0, {WorldClock.MaxRate}]; using {WorldClock.DefaultRate}x.");
            }
        }

        internal static double FrameRealSeconds(float unscaledDeltaTime) =>
            float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime) || unscaledDeltaTime <= 0f ? 0d : Mathf.Min(unscaledDeltaTime, MaxFrameRealSeconds);

        private void Update()
        {
            Clock.Advance(FrameRealSeconds(Time.unscaledDeltaTime));
        }
    }
}
