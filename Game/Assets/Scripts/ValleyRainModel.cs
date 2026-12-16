using System;

namespace TrekkingOnline.Prototype
{
    // ValleyTrail weather foundation: one scripted shower per hike and the wetness of the hiker's outer layer.
    // Plain C#, no Unity types and no clock of its own: it only changes when Advance is called with in-game (World
    // Clock) seconds, so the same calls always give the same state. Weather "combines the World Clock with
    // environment rules" (GDD Configurable World Time); movement, stamina and the clock itself never read it.
    //
    // Deliberately absent: temperature, wind, forecasts, cloud cover, illness, hypothermia and any effect on the
    // body. Outer-layer wetness is a state only; nothing else in the game consumes it yet.
    // All durations and rates are prototype placeholders for playtesting, not balanced or approved values.
    public sealed class ValleyRainModel
    {
        public enum Phase
        {
            // No rain yet on this hike; the shower can still start once.
            BeforeRain = 0,
            Raining = 1,
            // This hike's single shower is over; it does not come back until a new hike.
            RainOver = 2
        }

        public enum Exposure
        {
            // Under the open sky (also on the trailhead pad, which has no roof).
            Exposed = 0,
            // Physically covered: seated inside the camp tent. Stops fresh wetting only.
            Sheltered = 1
        }

        // One shower lasting 24 in-game minutes (2 real minutes at the proposed 12x clock).
        public const double RainDurationWorldSeconds = 24d * 60d;
        // Intensity ramps up and down over the first and last 2 in-game minutes instead of switching on and off.
        public const double RampWorldSeconds = 2d * 60d;
        // Exposed in full rain, a dry outer layer is soaked (1.0) after 15 in-game minutes.
        public const double WettingPerWorldSecond = 1d / (15d * 60d);
        // Out of the rain, a soaked layer is dry again after 100 in-game minutes: bounded, never instant.
        public const double DryingPerWorldSecond = 1d / (100d * 60d);
        // Sheltered while it still rains (damp air inside the tent): drying runs at this fraction of the dry rate.
        public const double ShelteredInRainDryingFactor = .5d;
        // Worn above the existing layer: less fresh rain gets through, but trapped dampness dries more slowly.
        public const double RainShellWettingFactor = .55d;
        public const double RainShellDryingFactor = .65d;
        // Largest single step accepted. One PrototypeWorldClock frame is at most 1 real second at <= 1440x, so a
        // larger jump is a clock restore or edit, not elapsed weather, and is refused (state unchanged).
        public const double MaxStepWorldSeconds = 1440d;
        // Below this the layer counts as dry for display (avoids "damp" from a rounding residue).
        public const double DryThreshold = .01d;

        public const int SnapshotVersion = 1;

        public Phase CurrentPhase { get; private set; } = Phase.BeforeRain;
        // In-game seconds since this hike's shower began; 0 before it, RainDurationWorldSeconds once it is over.
        public double RainElapsedWorldSeconds { get; private set; }
        // 0 dry .. 1 soaked. Outer layer only (shell/jacket); no per-garment or body model.
        public double OuterWetness01 { get; private set; }

        public bool IsRaining => CurrentPhase == Phase.Raining;
        public bool RainUsedThisHike => CurrentPhase != Phase.BeforeRain;

        // 0..1, trapezoid over the shower: ramp up, full, ramp down. 0 when not raining.
        public double Intensity01
        {
            get
            {
                if (CurrentPhase != Phase.Raining) return 0d;
                double t = RainElapsedWorldSeconds;
                return Clamp01(Math.Min(1d, Math.Min(t / RampWorldSeconds, (RainDurationWorldSeconds - t) / RampWorldSeconds)));
            }
        }

        // Starts this hike's shower. Refused (false, nothing changes) if it already started or finished on this hike.
        public bool TryStartRain()
        {
            if (CurrentPhase != Phase.BeforeRain) return false;
            CurrentPhase = Phase.Raining;
            RainElapsedWorldSeconds = 0d;
            return true;
        }

        // A new hike (R, or the first hike of a session): dry layer, shower available again.
        public void ResetForNewHike()
        {
            CurrentPhase = Phase.BeforeRain;
            RainElapsedWorldSeconds = 0d;
            OuterWetness01 = 0d;
        }

        // Moves weather and wetness forward by worldSeconds of in-game time. Refused (false, state untouched) for
        // NaN, infinite, negative, or steps over MaxStepWorldSeconds, or an undefined exposure. Zero is a no-op.
        // A step that crosses the end of the shower is split so the rain part and the dry part use their own rates.
        public bool Advance(double worldSeconds, Exposure exposure) => Advance(worldSeconds, exposure, false);

        internal bool Advance(double worldSeconds, Exposure exposure, bool rainShellWorn)
        {
            if (double.IsNaN(worldSeconds) || double.IsInfinity(worldSeconds) || worldSeconds < 0d
                || worldSeconds > MaxStepWorldSeconds
                || (exposure != Exposure.Exposed && exposure != Exposure.Sheltered))
            {
                return false;
            }

            double remaining = worldSeconds;
            if (CurrentPhase == Phase.Raining && remaining > 0d)
            {
                double rainLeft = RainDurationWorldSeconds - RainElapsedWorldSeconds;
                double rainPart = Math.Min(remaining, rainLeft);
                if (exposure == Exposure.Exposed)
                {
                    // Exact integral of the trapezoid intensity over the slice: the result does not depend on how
                    // the time is sliced into frames (up to floating-point rounding).
                    double rainDose = IntensityIntegral(RainElapsedWorldSeconds + rainPart) - IntensityIntegral(RainElapsedWorldSeconds);
                    double wetting = WettingPerWorldSecond * rainDose;
                    OuterWetness01 = Clamp01(OuterWetness01 + (rainShellWorn ? wetting * RainShellWettingFactor : wetting));
                }
                else
                {
                    OuterWetness01 = Clamp01(OuterWetness01 - DryingPerWorldSecond * ShelteredInRainDryingFactor * rainPart);
                }
                RainElapsedWorldSeconds += rainPart;
                remaining -= rainPart;
                if (RainElapsedWorldSeconds >= RainDurationWorldSeconds - 1e-9)
                {
                    RainElapsedWorldSeconds = RainDurationWorldSeconds;
                    CurrentPhase = Phase.RainOver;
                }
            }

            if (remaining > 0d && CurrentPhase != Phase.Raining)
            {
                double drying = DryingPerWorldSecond * remaining;
                if (rainShellWorn && CurrentPhase == Phase.RainOver) drying *= RainShellDryingFactor;
                OuterWetness01 = Clamp01(OuterWetness01 - drying);
            }
            if (OuterWetness01 < 1e-12) OuterWetness01 = 0d;
            return true;
        }

        // Integral of Intensity01 from the start of the shower to t (world seconds of full-intensity rain).
        internal static double IntensityIntegral(double t)
        {
            const double r = RampWorldSeconds, d = RainDurationWorldSeconds;
            if (t <= 0d) return 0d;
            if (t >= d) return d - r;
            if (t <= r) return t * t / (2d * r);
            if (t <= d - r) return r * .5d + (t - r);
            double left = d - t;
            return (d - r) - left * left / (2d * r);
        }

        private static double Clamp01(double v) => v < 0d ? 0d : v > 1d ? 1d : v;

        // ---- Capture / restore (not yet persisted: ActiveTrip schema 2 has no weather fields) ----

        [Serializable]
        public struct Snapshot
        {
            public int version;
            public int phase;
            public double rainElapsedWorldSeconds;
            public double outerWetness01;
        }

        public Snapshot Capture() => new()
        {
            version = SnapshotVersion,
            phase = (int)CurrentPhase,
            rainElapsedWorldSeconds = RainElapsedWorldSeconds,
            outerWetness01 = OuterWetness01
        };

        // Strict: version, phase and ranges must be consistent (BeforeRain at 0 s, RainOver at the full duration,
        // Raining strictly inside it). Never clamps or repairs a bad snapshot.
        public static bool IsValid(Snapshot s)
        {
            if (s.version != SnapshotVersion) return false;
            if (double.IsNaN(s.rainElapsedWorldSeconds) || double.IsInfinity(s.rainElapsedWorldSeconds)) return false;
            if (double.IsNaN(s.outerWetness01) || double.IsInfinity(s.outerWetness01)) return false;
            if (s.outerWetness01 < 0d || s.outerWetness01 > 1d) return false;
            return (Phase)s.phase switch
            {
                Phase.BeforeRain => s.rainElapsedWorldSeconds == 0d,
                Phase.Raining => s.rainElapsedWorldSeconds >= 0d && s.rainElapsedWorldSeconds < RainDurationWorldSeconds,
                Phase.RainOver => s.rainElapsedWorldSeconds == RainDurationWorldSeconds,
                _ => false
            };
        }

        // Applies a valid snapshot in one step; an invalid one is refused and the current state is kept.
        public bool TryRestore(Snapshot s)
        {
            if (!IsValid(s)) return false;
            CurrentPhase = (Phase)s.phase;
            RainElapsedWorldSeconds = s.rainElapsedWorldSeconds;
            OuterWetness01 = s.outerWetness01;
            return true;
        }

        // ---- Display text (Vietnamese HUD strings; pure so offline checks can measure them) ----

        public static string WeatherLabel(Phase phase) => phase switch
        {
            Phase.Raining => "Mưa",
            Phase.RainOver => "Tạnh mưa",
            _ => "Không mưa"
        };

        // Outer-layer wording for notices, by WetnessBand; "khô" when dry. Display bands, not gameplay thresholds.
        public static string WetnessLabel(double wetness01) => WetnessBand(wetness01) switch
        {
            1 => "ẩm",
            2 => "ướt",
            3 => "ướt đẫm",
            _ => "khô"
        };

        // 0 dry, 1 damp (< .35), 2 wet (< .75), 3 soaked.
        public static int WetnessBand(double wetness01) =>
            double.IsNaN(wetness01) || wetness01 < DryThreshold ? 0 : wetness01 < .35d ? 1 : wetness01 < .75d ? 2 : 3;
    }
}
