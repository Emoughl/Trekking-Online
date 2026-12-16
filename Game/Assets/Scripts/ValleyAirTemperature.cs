using System;

namespace TrekkingOnline.Prototype
{
    // ValleyTrail ambient (air) temperature estimate for display only: a first step toward GDD "Body Temperature and
    // Environmental Exposure". It is NOT body temperature. Plain C#, no Unity types, no state and no clock of its own:
    // the same inputs always give the same value, so a restored trip (F9) shows the restored time's value at once.
    //
    // Inputs are only the World Clock minute of day and the hiker's height relative to the trailhead station.
    // Deliberately absent: rain, wind, shelter, garments, wetness, activity and any effect on the body or saves.
    // All numbers are prototype placeholders for playtesting, not balanced or approved values.
    public static class ValleyAirTemperature
    {
        // Station (trailhead) daily cycle: a smooth cosine with its minimum at 03:00 and its maximum at 15:00.
        public const double StationMinCelsius = 9d;
        public const double StationMaxCelsius = 18d;
        public const int ColdestMinuteOfDay = 3 * 60;
        public const int WarmestMinuteOfDay = 15 * 60;
        public const int MinutesPerDay = 24 * 60;

        // Standard-atmosphere lapse rate: air cools this much per metre above the station.
        public const double LapseCelsiusPerMeter = 0.0065d;

        // Inputs and the result are clamped, so a bad reading never shows an absurd value.
        public const double MinRelativeElevationMeters = -1000d;
        public const double MaxRelativeElevationMeters = 3000d;
        public const double MinCelsius = -30d;
        public const double MaxCelsius = 40d;

        // Station temperature at a minute of the day; minutes outside 0..1439 wrap around the day.
        public static double StationCelsius(int minuteOfDay)
        {
            int minute = ((minuteOfDay % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
            double mean = (StationMinCelsius + StationMaxCelsius) * .5d;
            double amplitude = (StationMaxCelsius - StationMinCelsius) * .5d;
            double phase = (minute - ColdestMinuteOfDay) / (double)MinutesPerDay * Math.PI * 2d;
            return mean - amplitude * Math.Cos(phase);
        }

        // False (no estimate) when the relative elevation is NaN or infinite.
        public static bool TryEstimateCelsius(int minuteOfDay, float relativeElevationMeters, out double celsius)
        {
            if (float.IsNaN(relativeElevationMeters) || float.IsInfinity(relativeElevationMeters))
            {
                celsius = double.NaN;
                return false;
            }
            double elevation = Clamp(relativeElevationMeters, MinRelativeElevationMeters, MaxRelativeElevationMeters);
            celsius = Clamp(StationCelsius(minuteOfDay) - LapseCelsiusPerMeter * elevation, MinCelsius, MaxCelsius);
            return true;
        }

        // Whole degrees for display, rounded half up (deterministic, no banker's rounding, never "-0").
        public static bool TryGetDisplayCelsius(int minuteOfDay, float relativeElevationMeters, out int wholeCelsius)
        {
            if (!TryEstimateCelsius(minuteOfDay, relativeElevationMeters, out double celsius))
            {
                wholeCelsius = 0;
                return false;
            }
            wholeCelsius = (int)Math.Floor(celsius + .5d);
            return true;
        }

        private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
    }
}
