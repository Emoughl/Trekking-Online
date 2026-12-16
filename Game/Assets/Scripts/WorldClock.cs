using System;

namespace TrekkingOnline.Prototype
{
    // Prototype World Clock (DEC-002 Configurable Time Scale). Plain C#, no Unity time source: it only moves when
    // Advance is called with real seconds, so the same sequence of Advance calls always gives the same time.
    // Shows a 24-hour time of day only; no calendar, day/night, weather, pause, persistence or multiplayer sync.
    public sealed class WorldClock
    {
        public const double SecondsPerDay = 86400d;
        public const int MinutesPerDay = 1440;

        // 12x is the GDD's *proposed* playtest default, not a final or player-facing rate.
        public const float DefaultRate = 12f;
        // Developer guard rails for the rate: above 0 (no frozen or reversed clock) and at most one in-game day
        // per real minute. These are prototype limits, not a design decision on configuration limits.
        public const float MinRateExclusive = 0f;
        public const float MaxRate = 1440f;

        // Prototype morning: the ValleyTrail slice starts at 07:00. A placeholder for playtesting, not a design decision.
        public const int DefaultStartHour = 7;
        public const int DefaultStartMinute = 0;

        private double worldSeconds;
        // Neumaier compensation: keeps the rounding lost by worldSeconds += step, so long runs of small frame
        // steps stay within a few ulps of the exact sum instead of drifting.
        private double compensation;

        public float Rate { get; private set; }
        public int StartHour { get; }
        public int StartMinute { get; }
        // True when the requested rate or start time was rejected and the default was used instead.
        public bool UsedFallbackRate { get; private set; }
        public bool UsedFallbackStart { get; }

        // Prototype numeric horizon: the clock refuses to go past one million in-game days (about 2,740 in-game
        // years; at the 1440x maximum rate that is still about 1.9 real years). It keeps totals far inside the range
        // where a double still resolves well below a minute and DaysElapsed fits a long. Not a gameplay limit.
        public const long MaxWorldDays = 1_000_000;
        public const double MaxTotalWorldSeconds = MaxWorldDays * SecondsPerDay;

        // Frame steps such as 1/60 s are not exact in binary, so a sum meant to land on a whole minute can be a hair
        // short. Minute and day boundaries therefore count as reached within 1 µs.
        public const double BoundaryToleranceSeconds = 1e-6;

        // Seconds since 00:00 of the starting in-game day (start time included). Never negative.
        public double TotalWorldSeconds => worldSeconds + compensation;
        // 0 on the starting day, +1 at each midnight rollover. Not a calendar date.
        public long DaysElapsed => (long)Math.Floor((TotalWorldSeconds + BoundaryToleranceSeconds) / SecondsPerDay);
        public double SecondsOfDay => Math.Max(0d, TotalWorldSeconds - DaysElapsed * SecondsPerDay);
        // Truncated like a real clock: 07:00:59 still reads 07:00.
        public int MinuteOfDay => Math.Min(MinutesPerDay - 1,
            (int)((TotalWorldSeconds + BoundaryToleranceSeconds - DaysElapsed * SecondsPerDay) / 60d));
        public int Hour => MinuteOfDay / 60;
        public int Minute => MinuteOfDay % 60;

        public WorldClock() : this(DefaultStartHour, DefaultStartMinute, DefaultRate)
        {
        }

        public WorldClock(int startHour, int startMinute, float rate)
        {
            if (IsValidStart(startHour, startMinute))
            {
                StartHour = startHour;
                StartMinute = startMinute;
            }
            else
            {
                StartHour = DefaultStartHour;
                StartMinute = DefaultStartMinute;
                UsedFallbackStart = true;
            }
            worldSeconds = (StartHour * 60d + StartMinute) * 60d;

            if (!TrySetRate(rate))
            {
                Rate = DefaultRate;
                UsedFallbackRate = true;
            }
        }

        public static bool IsValidStart(int hour, int minute) => hour >= 0 && hour < 24 && minute >= 0 && minute < 60;

        public static bool IsValidRate(float rate) =>
            !float.IsNaN(rate) && !float.IsInfinity(rate) && rate > MinRateExclusive && rate <= MaxRate;

        // Changes the rate from now on; elapsed time is kept. Invalid values are ignored (returns false).
        public bool TrySetRate(float rate)
        {
            if (!IsValidRate(rate))
            {
                return false;
            }
            Rate = rate;
            UsedFallbackRate = false;
            return true;
        }

        // Both values already passed ActiveTripSnapshot.IsValid. Clear old accumulated rounding.
        internal void ApplyValidatedRestore(double totalSeconds, float rate)
        {
            worldSeconds = totalSeconds;
            compensation = 0d;
            Rate = rate;
            UsedFallbackRate = false;
        }

        // Moves the clock by realSeconds * Rate. Refused (returns false, state untouched) for NaN, infinite or
        // negative input, and for any step that would overflow or carry the total past MaxTotalWorldSeconds.
        // The clock never runs backwards. Everything is checked before any field changes.
        public bool Advance(double realSeconds)
        {
            if (double.IsNaN(realSeconds) || double.IsInfinity(realSeconds) || realSeconds < 0d)
            {
                return false;
            }
            double step = realSeconds * Rate;
            if (double.IsNaN(step) || double.IsInfinity(step) || step > MaxTotalWorldSeconds - TotalWorldSeconds)
            {
                return false;
            }
            double sum = worldSeconds + step;
            compensation += Math.Abs(worldSeconds) >= Math.Abs(step)
                ? (worldSeconds - sum) + step
                : (step - sum) + worldSeconds;
            worldSeconds = sum;
            return true;
        }

        // "HH:mm", 24-hour, invariant digits. Allocates: callers cache it per MinuteOfDay.
        public static string FormatHhMm(int minuteOfDay)
        {
            int m = ((minuteOfDay % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
            int h = m / 60;
            int mm = m % 60;
            return new string(new[] { (char)('0' + h / 10), (char)('0' + h % 10), ':', (char)('0' + mm / 10), (char)('0' + mm % 10) });
        }
    }
}
