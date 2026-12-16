using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Explicit values are part of schema 1. Zero means absent/invalid, not a gameplay default.
    public enum TripCameraView { FirstPerson = 1, ThirdPerson = 2 }
    public enum TripTrail { Unassigned = 1, Direct = 2, Gentle = 3, Mixed = 4 }
    public enum TripActivity { OnFoot = 1, Resting = 2 }
    public enum TripSurveyStage { None = 1, Accepted = 2, Recorded = 3, Reported = 4 }

    // Transfer value for an active, unfinished ValleyTrail loop. Missing mandatory scalar fields retain their
    // invalid initializers when the store reads into a fresh instance. Never fill them in from gameplay defaults.
    [Serializable]
    public sealed class ActiveTripSnapshot
    {
        public const string ValleySceneId = "valley-trail";
        public const string ValleyLoopId = "valley-trail-loop";
        // Sanity ceilings for this prototype save slot, not shipping gameplay limits.
        public const double MaxElapsedSeconds = 365d * 86400d;
        public const float MaxDistanceMeters = 10_000_000f;
        private const float TerrainVerticalMargin = 4f;

        // Optional for v1 foundation/probe data; playable saves must assign and verify this durable identity.
        public string tripId;
        public string sceneId;
        public string routeId;
        public float playerX = float.NaN;
        public float playerY = float.NaN;
        public float playerZ = float.NaN;
        public float playerYaw = float.NaN;
        public TripCameraView cameraView;
        public float cameraYaw = float.NaN;
        public float cameraPitch = float.NaN;

        public double worldSeconds = double.NaN;
        public float worldClockRate = float.NaN;

        public TripTrail plannedTrail;
        public TripTrail outboundTrail;
        public TripTrail returnTrail;
        // Advisory v3 payload extension, scanned separately so wrong optional JSON types never deserialize as core data.
        // Loading does not change legacy files; no-plan writes still serialize the original core fields.
        [NonSerialized] public TripTrail plannedReturnTrail = TripTrail.Unassigned;
        internal bool HasWritableReturnPlan => plannedReturnTrail == TripTrail.Unassigned
            || (checkpointsCompleted == 2 && IsExplicitReturnPlan(plannedReturnTrail));
        internal static bool IsExplicitReturnPlan(TripTrail plan) => plan == TripTrail.Direct || plan == TripTrail.Gentle;

        public int checkpointsCompleted = -1;
        // Int flag so a missing field is distinguishable from false, using JsonUtility.
        public int missedJunctionAtLookout = -1;
        public double elapsedSeconds = double.NaN;
        public double outboundElapsedSeconds = double.NaN;
        public float outboundMeters = float.NaN;
        public float returnMeters = float.NaN;

        public TripActivity activity;
        public float stamina = float.NaN;
        public float fatigue = float.NaN;
        public float hydration = float.NaN;
        public string waterBottleItemId;
        public int remainingWaterSips = -1;
        // Optional v3 stock, absent by default. The raw reader, not JsonUtility, grants it after validating the trip.
        [NonSerialized] public bool hasTrailRation;
        // Optional v3 reserve in exact integer centi-units (0..10000). Scanned from raw text like the ration; an absent
        // key on an intact file means a full reserve. JsonUtility never reads or writes it.
        public const int FullTrailEnergyCenti = 10000;
        [NonSerialized] public int trailEnergyCenti = FullTrailEnergyCenti;
        // Optional v3 walked-ascent continuity in whole millimetres (0..RoundTripAscent.MaxMillimetres), scanned from raw
        // text like the reserve. Absent (-1) means unknown history (legacy, older build, broken lineage), never a zero
        // climb. Advisory: it never affects IsValid or whether a trip can be continued. JsonUtility never touches it.
        public const int AbsentWalkedAscent = -1;
        [NonSerialized] public int walkedAscentMillimetres = AbsentWalkedAscent;

        // Schema 2, scoped to VT-01 only. Zero and missing evidence are distinguishable from a clean skip.
        public TripSurveyStage surveyStage;
        public string surveyMissionId;
        public string surveyInstanceId;
        public string surveySignId;
        public string surveyCondition;
        public string surveyObserverId;
        public double surveyObservedSeconds = -1d;

        // Schema 3: the one-shower ValleyTrail weather (ValleyRainModel.Snapshot). All four at -1 = not recorded
        // (schema 1/2 files, scenes without weather). Phase != BeforeRain is the "shower already fired" flag.
        public int weatherVersion = ActiveTripWeather.AbsentInt;
        public int weatherPhase = ActiveTripWeather.AbsentInt;
        public double weatherRainElapsedSeconds = ActiveTripWeather.AbsentDouble;
        public double weatherOuterWetness = ActiveTripWeather.AbsentDouble;

        internal ActiveTripWeather.Kind WeatherKind =>
            ActiveTripWeather.Classify(weatherVersion, weatherPhase, weatherRainElapsedSeconds, weatherOuterWetness);

        internal ValleyRainModel.Snapshot WeatherSnapshot =>
            ActiveTripWeather.ToModel(weatherVersion, weatherPhase, weatherRainElapsedSeconds, weatherOuterWetness);

        internal void SetWeather(ValleyRainModel.Snapshot weather)
        {
            weatherVersion = weather.version;
            weatherPhase = weather.phase;
            weatherRainElapsedSeconds = weather.rainElapsedWorldSeconds;
            weatherOuterWetness = weather.outerWetness01;
        }

        internal bool HasNoSurveyData => string.IsNullOrEmpty(surveyMissionId) && string.IsNullOrEmpty(surveyInstanceId)
            && HasNoSurveyEvidence;

        private bool HasNoSurveyEvidence => string.IsNullOrEmpty(surveySignId) && string.IsNullOrEmpty(surveyCondition)
            && string.IsNullOrEmpty(surveyObserverId) && surveyObservedSeconds == -1d;

        internal bool HasValidSurvey()
        {
            if (surveyStage == TripSurveyStage.None) return HasNoSurveyData;
            if (surveyMissionId != PrototypeTrailSurvey.MissionId || !IsTripId(surveyInstanceId)) return false;
            if (surveyStage == TripSurveyStage.Accepted) return HasNoSurveyEvidence;
            // Reported evidence is historical, and can postdate the clock when restoring an older hike.
            return (surveyStage == TripSurveyStage.Recorded || surveyStage == TripSurveyStage.Reported)
                && HasValidSurveyEvidence(surveySignId, surveyCondition, surveyObserverId, surveyObservedSeconds)
                && (surveyStage != TripSurveyStage.Recorded || surveyObservedSeconds <= worldSeconds);
        }

        internal static bool HasValidSurveyEvidence(string sign, string condition, string observer, double observed)
            => sign == PrototypeTrailSurvey.JunctionSignId && condition == "readable" && observer == "local-trekker"
                && InRange(observed, 0d, WorldClock.MaxTotalWorldSeconds);

        public Vector3 WorldPosition => new(playerX, playerY, playerZ);

        internal static bool IsTripId(string id) => Guid.TryParseExact(id, "N", out Guid parsed)
            && parsed != Guid.Empty && parsed.ToString("N") == id;

        public static bool IsValid(ActiveTripSnapshot value)
        {
            if (value == null || value.sceneId != ValleySceneId || value.routeId != ValleyLoopId
                || (!string.IsNullOrEmpty(value.tripId) && !IsTripId(value.tripId)))
                return false;

            Vector3 origin = ValleyTrailLayout.TerrainOrigin;
            Vector3 size = ValleyTrailLayout.TerrainSize;
            // These coarse bounds do not imply a safe surface. Gameplay restore must resolve walkable ground.
            if (!InRange(value.playerX, origin.x, origin.x + size.x)
                || !InRange(value.playerY, origin.y - TerrainVerticalMargin, origin.y + size.y + TerrainVerticalMargin)
                || !InRange(value.playerZ, origin.z, origin.z + size.z)
                || !ValidYaw(value.playerYaw) || !ValidYaw(value.cameraYaw)
                || !InRange(value.cameraPitch, -60f, 65f)
                || (value.cameraView != TripCameraView.FirstPerson && value.cameraView != TripCameraView.ThirdPerson))
                return false;

            if (!InRange(value.worldSeconds, 0d, WorldClock.MaxTotalWorldSeconds)
                || !WorldClock.IsValidRate(value.worldClockRate)
                || !InRange(value.elapsedSeconds, double.Epsilon, MaxElapsedSeconds)
                || !InRange(value.outboundElapsedSeconds, double.Epsilon, value.elapsedSeconds)
                || !InRange(value.outboundMeters, 0f, MaxDistanceMeters)
                || !InRange(value.returnMeters, 0f, MaxDistanceMeters - value.outboundMeters))
                return false;

            if (!IsNamedTrail(value.plannedTrail, mixedAllowed: false)
                || !IsNamedTrail(value.outboundTrail, mixedAllowed: true)
                || !IsNamedTrail(value.returnTrail, mixedAllowed: true)
                || value.checkpointsCompleted < 0 || value.checkpointsCompleted > 2
                || (value.missedJunctionAtLookout != 0 && value.missedJunctionAtLookout != 1)
                || (value.checkpointsCompleted > 0 && value.missedJunctionAtLookout != 0))
                return false;

            if (value.checkpointsCompleted < 2 && (value.returnTrail != TripTrail.Unassigned
                || value.returnMeters != 0f || value.outboundElapsedSeconds != value.elapsedSeconds))
                return false;

            return (value.activity == TripActivity.OnFoot || value.activity == TripActivity.Resting)
                && InRange(value.stamina, 0f, 100f) && InRange(value.fatigue, 0f, 100f)
                && InRange(value.hydration, 0f, 100f)
                && value.waterBottleItemId == WaterBottleState.ItemId
                && value.remainingWaterSips >= 0 && value.remainingWaterSips <= WaterBottleState.CapacitySips
                && value.trailEnergyCenti >= 0 && value.trailEnergyCenti <= FullTrailEnergyCenti;
        }

        private static bool ValidYaw(float value) => float.IsFinite(value) && value >= 0f && value < 360f;
        private static bool InRange(double value, double min, double max) =>
            double.IsFinite(value) && value >= min && value <= max;
        private static bool IsNamedTrail(TripTrail value, bool mixedAllowed) =>
            value == TripTrail.Unassigned || value == TripTrail.Direct || value == TripTrail.Gentle
            || (mixedAllowed && value == TripTrail.Mixed);
    }
}
