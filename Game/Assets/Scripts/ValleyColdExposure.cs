using System;

namespace TrekkingOnline.Prototype
{
    // ValleyTrail cold-and-wet exposure WARNING only: a first, reversible step toward GDD "Body Temperature and
    // Environmental Exposure". It is NOT body temperature, hypothermia or any medical state, and it changes nothing
    // else (no stamina, injury, speed, save or input). Plain C#, no Unity types and no clock of its own: it only
    // changes when Advance is called with a world-time step the weather has already accepted.
    //
    // One bounded scalar (0..MaxSeconds world seconds) plus a hysteretic warning latch:
    // - outside real cover, air <= ColdAtOrBelowCelsius and outer wetness >= WetAtOrAbove: +1 per world second;
    // - under real cover: -2 per world second;
    // - outside and (air >= WarmAtOrAboveCelsius or wetness <= DryAtOrBelow): -1 per world second;
    // - otherwise (the band between those thresholds): hold.
    // The warning latches at WarnAtSeconds and clears at or below ClearAtOrBelowSeconds.
    // The rain shell has no warmth here: its only effect is the lower wetness the rain model already gives it.
    // Session only: reset on R, on an accepted F9 (legacy included) and when the weather is disabled; never saved.
    // All numbers are prototype placeholders for playtesting, not balanced or approved values.
    public sealed class ValleyColdExposure
    {
        public const double MaxSeconds = 240d;
        public const double WarnAtSeconds = 180d;
        public const double ClearAtOrBelowSeconds = 70d;

        public const double ColdAtOrBelowCelsius = 12d;
        public const double WarmAtOrAboveCelsius = 13d;
        public const double WetAtOrAbove = .55d;
        public const double DryAtOrBelow = .40d;

        public const double AccruePerWorldSecond = 1d;
        public const double ShelteredDecayPerWorldSecond = 2d;
        public const double ExposedDecayPerWorldSecond = 1d;

        // Same bound as ValleyRainModel.MaxStepWorldSeconds (kept literal so this type stands alone).
        public const double MaxStepWorldSeconds = 1440d;

        public const string WarningHint = "Lạnh và ướt lâu. Nên tìm chỗ trú.";

        public double ExposureSeconds { get; private set; }
        public bool Warning { get; private set; }

        // False, and nothing changes, for a step that is not finite or not in (0, MaxStepWorldSeconds], a non-finite
        // air temperature, or a wetness that is not a finite value in 0..1.
        public bool Advance(double worldSeconds, bool sheltered, double airCelsius, double wetness01)
        {
            if (!IsFinite(worldSeconds) || worldSeconds <= 0d || worldSeconds > MaxStepWorldSeconds
                || !IsFinite(airCelsius) || !IsFinite(wetness01) || wetness01 < 0d || wetness01 > 1d)
            {
                return false;
            }

            double rate;
            if (sheltered) rate = -ShelteredDecayPerWorldSecond;
            else if (airCelsius <= ColdAtOrBelowCelsius && wetness01 >= WetAtOrAbove) rate = AccruePerWorldSecond;
            else if (airCelsius >= WarmAtOrAboveCelsius || wetness01 <= DryAtOrBelow) rate = -ExposedDecayPerWorldSecond;
            else rate = 0d;

            ExposureSeconds = Math.Max(0d, Math.Min(MaxSeconds, ExposureSeconds + rate * worldSeconds));
            if (ExposureSeconds >= WarnAtSeconds) Warning = true;
            else if (ExposureSeconds <= ClearAtOrBelowSeconds) Warning = false;
            return true;
        }

        public void Reset()
        {
            ExposureSeconds = 0d;
            Warning = false;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
