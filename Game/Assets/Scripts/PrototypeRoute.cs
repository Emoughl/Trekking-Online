using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeRoute : MonoBehaviour
    {
        [Flags]
        public enum Trail
        {
            None = 0,
            Direct = 1,
            Gentle = 2,
            Mixed = Direct | Gentle
        }

        private const int ElevationSampleCount = 32;
        // The real sign sits about 6.6 m from the checkpoint, plus the player's reading reach. Keep this
        // planning radius separate: expanding the checkpoint box would credit a different physical path.
        private const float JunctionPlanningRadiusMeters = 10.5f;
        private const float JunctionPlanningHeightMeters = 3f;
        private const float LookoutPlanningRadiusMeters = 5.2f;
        private const float LookoutPlanningHeightMeters = 2.5f;
        private const float StationarySpeedMetersPerSecond = .15f;

        private GUIStyle journeyTitle;
        private Texture2D trailBadge;
        private Texture2D directRidge;
        private Texture2D gentleRidge;
        public Rect JourneyRect { get; private set; }

        private GUIStyle heading;
        private GUIStyle caption;
        private GUIStyle line;
        private GUIStyle checkActiveStyle;
        private GUIStyle checkDoneStyle;
        private GUIStyle checkPendingStyle;
        private GUIStyle progressStyle;
        private GUIStyle warningStyle;
        private GUIStyle elevHeaderStyle;
        private GUIStyle elevMetricStyle;
        private GUIStyle elevAxisStyle;
        private int cachedScaleKey;

        private PrototypeWalker walker;
        private CharacterController walkerController;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;
        private PrototypeControls controls;
        private PrototypeJournal journal;
        private bool junctionOverlayWasOpen;
        // Rain note on the fork card. Weather is looked up once (it is added after the route); the Direct wet-rock check runs
        // once, lazily, over the Direct points with the walker's own wet-rock predicate: 1 = rock, 0 = none, -1 = not yet.
        internal const string WetRockForkNote = "Mưa · Dốc có đá ướt, bước chậm";
        private PrototypeValleyWeather forkWeather;
        private bool forkWeatherLookedUp;
        private int directWetRock = -1;

        private float[] directRelHeights;
        private float[] gentleRelHeights;
        private float directMinRel;
        private float directMaxRel;
        private float gentleMinRel;
        private float gentleMaxRel;
        private float trailheadBaseY;
        private bool elevationProfileBuilt;
        private GUIStyle planHeaderStyle;
        private GUIStyle planNoteStyle;
        private GUIStyle planValueStyle;

        // Station and fork comparisons share the cached trail points and the profile's height sampler.
        public const float GradeWindowMeters = 10f;
        public struct TrailComparison
        {
            public float OneWayMeters;
            public float BranchMeters;
            public float BranchAverageGradePercent;
            public float BranchMaxGradePercent;
        }

        public bool HasTrailComparison { get; private set; }
        public TrailComparison DirectComparison { get; private set; }
        public TrailComparison GentleComparison { get; private set; }
        public int SharedTrailPointCount { get; private set; }
        public Rect DirectPlanRowRect { get; private set; }
        public Rect GentlePlanRowRect { get; private set; }
        public Trail HighlightedPlanTrail { get; private set; }

        private void Start()
        {
            fieldMap = GetComponent<PrototypeFieldMap>();
            survival = GetComponent<PrototypeSurvival>();
            controls = GetComponent<PrototypeControls>();
            journal = GetComponent<PrototypeJournal>();
        }

        private Bounds trailhead;
        private Bounds junction;
        private Vector3 junctionAnchor;
        private Bounds destination;
        private Vector3 lookoutAnchor;
        private bool hasJunctionCheckpoint;
        private Bounds directSection;
        private Bounds gentleSection;
        private Vector3[] directCorridor;
        private Vector3[] gentleCorridor;
        internal ValleyCreekGuide CreekGuide { get; set; }
        private float corridorHalfWidth;
        private Vector3 previousPosition;
        private double? startedAt;
        private string previousResult;
        private string lastCompletedJourney;
        private string lastDirectOutbound;
        private string lastGentleOutbound;
        private float returnDistance;
        private Func<double, bool> completionGate;
        private bool earlyStationReturnRecorded;
        private RoundTripAscent walkedAscent;

        // Completed trip receipts may use this while the existing durable completion gate runs at 2/3.
        // A loaded trip continues only a known saved total from a save that still carries it. A legacy or broken
        // lineage stays unknown, so a partial measurement never masquerades as its total.
        internal float? WalkedAscentMetres => walkedAscent.GainMetres;

        // One optional, live-only station recap. Never a completed/rewarded journey or part of a save.
        internal float? EarlyStationReturnDistance { get; private set; }
        private const string EarlyStationReturnText = "Về trạm trước đỉnh";

        internal bool HasActiveTrip => startedAt.HasValue && !ReturnedToTrailhead;
        internal bool CanContinueFromStation => walker != null && !startedAt.HasValue && !ReturnedToTrailhead
            && trailhead.Contains(walker.transform.position);

        internal void ConfigureCompletionGate(Func<double, bool> gate) => completionGate = gate;

        // Read-only seams for the optional full-map walked-trace retrace. The exact station box (the same one completion and
        // F9 use), a counter bumped by every Reset and restore, and the one window it may be offered in: a natively credited
        // fork (1/3), before the lookout. None of these change progress.
        internal bool IsInsideRealTrailhead(Vector3 position) => walker != null && trailhead.Contains(position);
        internal int ProgressEpoch { get; private set; }
        internal bool InReturnTraceWindow => hasJunctionCheckpoint && HasActiveTrip && ReachedJunction && !ReachedDestination
            && CompletedCheckpoints == 1;

        internal void CaptureProgress(ActiveTripSnapshot trip)
        {
            double elapsed = Time.timeAsDouble - startedAt.GetValueOrDefault(Time.timeAsDouble);
            trip.elapsedSeconds = elapsed;
            trip.outboundElapsedSeconds = ReachedDestination ? ElapsedSeconds : elapsed;
            trip.plannedTrail = ToSavedTrail(PlannedTrail);
            trip.outboundTrail = ToSavedTrail(OutboundTrail);
            trip.returnTrail = ToSavedTrail(ReturnTrail);
            trip.plannedReturnTrail = HasLookoutReturnPaths && ReachedDestination && !ReturnedToTrailhead && CompletedCheckpoints == 2
                && (PlannedReturnTrail is Trail.Direct or Trail.Gentle) ? ToSavedTrail(PlannedReturnTrail) : TripTrail.Unassigned;
            trip.checkpointsCompleted = CompletedCheckpoints;
            trip.missedJunctionAtLookout = MissedJunctionAtLookout ? 1 : 0;
            trip.outboundMeters = HorizontalDistance;
            trip.returnMeters = returnDistance;
            // Optional: present only while this trip's whole climb history is known (never for an unknown lineage).
            trip.walkedAscentMillimetres = walkedAscent.TryCaptureMillimetres(out int ascentMm)
                ? ascentMm : ActiveTripSnapshot.AbsentWalkedAscent;
        }

        internal bool WouldRestoreIntoNextCheckpoint(int progress, Vector3 p) => progress switch
        {
            0 => junction.Contains(p),
            1 => destination.Contains(p),
            2 => trailhead.Contains(p),
            _ => true
        };

        // Applies a validated active route without invoking completion or counting the station-to-save teleport.
        internal void ApplyRestoredProgress(ActiveTripSnapshot trip, Vector3 position)
        {
            ProgressEpoch++;
            ClearEarlyStationReturn();
            // Known saved total continues with a broken support sample (no gain for the restore move); absent stays unknown.
            walkedAscent = RoundTripAscent.Restore(trip.walkedAscentMillimetres);
            startedAt = Time.timeAsDouble - trip.elapsedSeconds;
            ElapsedSeconds = trip.outboundElapsedSeconds;
            PlannedTrail = FromSavedTrail(trip.plannedTrail);
            PlannedReturnTrail = trip.checkpointsCompleted == 2 && HasLookoutReturnPaths
                && ActiveTripSnapshot.IsExplicitReturnPlan(trip.plannedReturnTrail)
                ? FromSavedTrail(trip.plannedReturnTrail) : Trail.None;
            OutboundTrail = FromSavedTrail(trip.outboundTrail);
            ReturnTrail = FromSavedTrail(trip.returnTrail);
            CompletedCheckpoints = trip.checkpointsCompleted;
            ReachedJunction = CompletedCheckpoints >= 1;
            ReachedDestination = CompletedCheckpoints == 2;
            MissedJunctionAtLookout = trip.missedJunctionAtLookout == 1;
            ReturnedToTrailhead = false;
            HorizontalDistance = trip.outboundMeters;
            returnDistance = trip.returnMeters;
            previousPosition = position;
            RoundTripElapsedSeconds = 0d;
            UpdateElevationTelemetry();
        }

        private static TripTrail ToSavedTrail(Trail trail) => trail switch
        {
            Trail.Direct => TripTrail.Direct, Trail.Gentle => TripTrail.Gentle, Trail.Mixed => TripTrail.Mixed,
            _ => TripTrail.Unassigned
        };

        private static Trail FromSavedTrail(TripTrail trail) => trail switch
        {
            TripTrail.Direct => Trail.Direct, TripTrail.Gentle => Trail.Gentle, TripTrail.Mixed => Trail.Mixed,
            _ => Trail.None
        };

        public event Action JourneyCompleted;

        public Trail PlannedTrail { get; private set; }
        public Trail PlannedReturnTrail { get; private set; }
        public bool CanPlanReturnHere => walker != null && !JunctionOverlayOpen && CanReplanAtLookout(walker.transform.position);
        public string LookoutReturnChoiceLabel => !CanPlanReturnHere ? null : PlannedReturnTrail switch
        {
            Trail.Direct => "Về lối dốc · 1/2 Đổi",
            Trail.Gentle => "Về lối thoải · 1/2 Đổi",
            _ => "Lối về · 1 Dốc / 2 Thoải"
        };

        // A recovered outlook plan is guidance only. With no plan, an exclusive walked leg can guide,
        // but a mixed sample and any optional key press are never saved as different actual movement.
        internal Trail ReturnGuidanceTrail => hasJunctionCheckpoint && ReachedDestination
            ? (!ReturnedToTrailhead && PlannedReturnTrail != Trail.None ? PlannedReturnTrail
                : (ReturnTrail is Trail.Direct or Trail.Gentle ? ReturnTrail : Trail.None))
            : Trail.None;
        public Trail OutboundTrail { get; private set; }
        public Trail ReturnTrail { get; private set; }
        public bool HasJunctionCheckpoint => hasJunctionCheckpoint;
        public bool ReachedJunction { get; private set; }
        public bool MissedJunctionAtLookout { get; private set; }
        public bool ReachedDestination { get; private set; }
        public bool ReturnedToTrailhead { get; private set; }
        public int CompletedCheckpoints { get; private set; }
        public int TotalCheckpoints => hasJunctionCheckpoint ? 3 : 2;
        public int CompletionCount { get; private set; }
        public float HorizontalDistance { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public float RoundTripDistance => HorizontalDistance + returnDistance;
        public double RoundTripElapsedSeconds { get; private set; }
        public Rect ElevationPanelRect { get; private set; }
        public Rect PanelRect { get; private set; }
        public bool LastRouteTextClipped { get; private set; }
        public bool HasElevationProfile => elevationProfileBuilt && directRelHeights != null;
        public float ElevationProfileProgress01 { get; private set; }
        public float ElevationRelativeMeters { get; private set; }
        public float ElevationProfileMaxRelativeMeters { get; private set; }
        public string ElevationProfileRouteName { get; private set; } = "Lối dốc";

        // With no trail planned (1/2) and none credited by walking yet, PrototypeFieldMap.IsGentleRouteActive falls back
        // to the steep trail, so the card only previews that default chart; its route caption says so.
        public bool IsElevationProfilePreview => PlannedTrail == Trail.None && OutboundTrail == Trail.None && ReturnGuidanceTrail == Trail.None;
        public string ElevationProfileCaption => IsElevationProfilePreview ? "Xem trước" : "Tuyến đường";

        public string CurrentObjective => ReturnedToTrailhead ? "Đã về trạm nghỉ"
            : ReachedDestination ? "Quay về trạm nghỉ"
            : hasJunctionCheckpoint && !ReachedJunction ? "Qua ngã rẽ"
            : "Đến đài ngắm cảnh";

        public void SetTrailSections(Bounds direct, Bounds gentle)
        {
            directSection = direct;
            gentleSection = gentle;
            directCorridor = null;
            gentleCorridor = null;
        }

        public void SetTrailCorridors(Vector3[] directPoints, Vector3[] gentlePoints, float halfWidth)
        {
            directCorridor = directPoints;
            gentleCorridor = gentlePoints;
            corridorHalfWidth = Mathf.Max(0.5f, halfWidth);
        }

        public void SetJunctionCheckpoint(Vector3 junctionCenter, float halfExtent, float height)
        {
            junction = CreateArrivalBounds(junctionCenter, halfExtent, height);
            junctionAnchor = junctionCenter;
            hasJunctionCheckpoint = true;
        }

        public void Initialize(PrototypeWalker player, Vector3 trailheadCenter, Vector3 destinationCenter)
        {
            Initialize(player, trailheadCenter, destinationCenter, 1.2f, 0.8f);
        }

        public void Initialize(PrototypeWalker player, Vector3 trailheadCenter, Vector3 destinationCenter,
            float arrivalHalfExtent, float arrivalHeight)
        {
            walker = player;
            walkerController = player != null ? player.GetComponent<CharacterController>() : null;
            trailheadBaseY = trailheadCenter.y;
            trailhead = CreateArrivalBounds(trailheadCenter, arrivalHalfExtent, arrivalHeight);
            destination = CreateArrivalBounds(destinationCenter, arrivalHalfExtent, arrivalHeight);
            lookoutAnchor = destinationCenter;
            walker.Respawned += ResetRoute;
            ResetRoute();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (startedAt.HasValue || walker == null || !trailhead.Contains(walker.transform.position) || keyboard == null
                || PrototypeHud.NormalHudSuppressed)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                PlannedTrail = Trail.Direct;
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                PlannedTrail = Trail.Gentle;
            }
        }

        private bool JunctionOverlayOpen => PrototypeHud.NormalHudSuppressed
            || (fieldMap != null && fieldMap.IsOpen) || (survival != null && survival.IsConditionPanelOpen)
            || (journal != null && journal.IsOpen) || (controls != null && controls.IsHudPanelOpen);

        private bool CanReplanAtJunction(Vector3 position) => hasJunctionCheckpoint && HasActiveTrip
            && IsJunctionReplanEligible(ReachedJunction, ReachedDestination, walker.IsGrounded,
                controls != null && controls.Movement.sqrMagnitude > .001f, walker.CurrentSpeed, position - junctionAnchor);

        // A stopped, grounded outbound hiker can replan after reaching the real fork. The shared lookout,
        // return leg, off-region points and altitude layers above/below the fork aren't selectable.
        internal static bool IsJunctionReplanEligible(bool reachedJunction, bool reachedDestination, bool grounded,
            bool movementRequested, float speed, Vector3 offset) =>
            reachedJunction && !reachedDestination && grounded && !movementRequested
            && speed >= 0f && speed <= StationarySpeedMetersPerSecond
            && offset.y >= -JunctionPlanningHeightMeters && offset.y <= JunctionPlanningHeightMeters
            && offset.x * offset.x + offset.z * offset.z <= JunctionPlanningRadiusMeters * JunctionPlanningRadiusMeters;

        // Shown only with the fork choice itself (stopped, grounded, outbound, no modal), on a Direct trail that has authored
        // wet rock, while rain is actually falling. Information only: both keys stay as they are.
        internal static bool ShowsWetRockForkNote(bool forkChoiceShown, bool directHasWetRock, bool raining, double intensity01) =>
            forkChoiceShown && directHasWetRock && raining && intensity01 > 0d && intensity01 <= 1d;

        private bool WetRockForkNoteVisible(bool forkChoiceShown)
        {
            if (!forkChoiceShown) return false;
            if (!forkWeatherLookedUp)
            {
                forkWeatherLookedUp = true;
                forkWeather = GetComponent<PrototypeValleyWeather>();
            }
            if (forkWeather == null || !forkWeather.Model.IsRaining) return false;
            if (directWetRock < 0) directWetRock = DirectHasAuthoredWetRock() ? 1 : 0;
            return ShowsWetRockForkNote(true, directWetRock == 1, forkWeather.Model.IsRaining, forkWeather.Model.Intensity01);
        }

        private bool DirectHasAuthoredWetRock()
        {
            if (walker == null || directCorridor == null) return false;
            for (int i = 0; i < directCorridor.Length; i++)
            {
                if (walker.IsAuthoredWetRockAt(directCorridor[i])) return true;
            }
            return false;
        }

        internal static Trail ChooseJunctionTrail(bool directPressed, bool gentlePressed) =>
            directPressed == gentlePressed ? Trail.None : directPressed ? Trail.Direct : Trail.Gentle;

        private void TryChooseJunctionPlan(Vector3 position)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            Trail requested = ChooseJunctionTrail(keyboard.digit1Key.wasPressedThisFrame, keyboard.digit2Key.wasPressedThisFrame);
            if (requested == Trail.None || requested == PlannedTrail || !CanReplanAtJunction(position)) return;
            // The existing map/GPS sees PlannedTrail; keys never touch the physical route classification or trip state.
            PlannedTrail = requested;
            if (survival != null && survival.UrgentAlert == null)
                survival.ShowHudNotice(requested == Trail.Direct ? "Đã chọn lối dốc"
                    : CreekGuide != null ? "Lối thoải qua hai cầu" : "Đã chọn lối thoải ven suối");
        }

        private bool HasLookoutReturnPaths => hasJunctionCheckpoint && fieldMap != null
            && fieldMap.DirectTrail != null && fieldMap.DirectTrail.Length >= 2
            && fieldMap.GentleTrail != null && fieldMap.GentleTrail.Length >= 2;

        private bool CanReplanAtLookout(Vector3 position) => HasLookoutReturnPaths && HasActiveTrip
            && CompletedCheckpoints == 2 && IsLookoutReturnEligible(ReachedDestination, walker.IsGrounded,
                controls != null && controls.Movement.sqrMagnitude > .001f, walker.CurrentSpeed, position - lookoutAnchor);

        internal static bool IsLookoutReturnEligible(bool reachedDestination, bool grounded, bool movementRequested,
            float speed, Vector3 offset) =>
            reachedDestination && grounded && !movementRequested && speed >= 0f && speed <= StationarySpeedMetersPerSecond
            && Mathf.Abs(offset.y) <= LookoutPlanningHeightMeters
            && offset.x * offset.x + offset.z * offset.z <= LookoutPlanningRadiusMeters * LookoutPlanningRadiusMeters;

        internal static Trail ChooseLookoutReturn(bool directPressed, bool gentlePressed, bool directHeld, bool gentleHeld)
        {
            if (directPressed && !gentlePressed && !gentleHeld) return Trail.Direct;
            if (gentlePressed && !directPressed && !directHeld) return Trail.Gentle;
            return Trail.None;
        }

        private void TryChooseLookoutReturn(Vector3 position)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !CanReplanAtLookout(position)) return;
            Trail requested = ChooseLookoutReturn(keyboard.digit1Key.wasPressedThisFrame, keyboard.digit2Key.wasPressedThisFrame,
                keyboard.digit1Key.isPressed, keyboard.digit2Key.isPressed);
            if (requested == Trail.None || requested == PlannedReturnTrail) return;
            PlannedReturnTrail = requested;
            if (survival != null && survival.UrgentAlert == null)
                survival.ShowHudNotice(requested == Trail.Direct ? "Lối về: dốc" : "Lối về: thoải");
        }

        private void TrackEarlyStationReturn(Vector3 previousSample, Vector3 position)
        {
            if (!trailhead.Contains(position))
            {
                EarlyStationReturnDistance = null;
                return;
            }

            if (earlyStationReturnRecorded || !InReturnTraceWindow
                || !walker.TryGetControlledGroundStep(out Vector3 from, out Vector3 to)
                || !from.Equals(previousSample) || !to.Equals(position) || trailhead.Contains(from)
                || !(HorizontalDistance > 0f) || !float.IsFinite(HorizontalDistance)) return;

            earlyStationReturnRecorded = true;
            EarlyStationReturnDistance = HorizontalDistance;
        }

        private void ClearEarlyStationReturn()
        {
            earlyStationReturnRecorded = false;
            EarlyStationReturnDistance = null;
        }

        private void LateUpdate()
        {
            if (walker == null)
            {
                return;
            }

            // By LateUpdate all movement and modal updates have run. Suppress keys while a modal owns the
            // screen and in the same frame it closes. The passive G readout is allowed to track the new choice.
            bool junctionOverlayOpen = JunctionOverlayOpen;
            bool junctionInputAvailable = !junctionOverlayOpen && !junctionOverlayWasOpen;
            junctionOverlayWasOpen = junctionOverlayOpen;

            if (ReturnedToTrailhead)
            {
                UpdateElevationTelemetry();
                return;
            }

            Vector3 position = walker.transform.position;
            Vector3 previousSample = previousPosition;
            Vector3 step = position - previousSample;
            previousPosition = position;
            if (walker.IsSurfaceSwimMotorFrame)
            {
                // Re-anchor without giving float/transfer a checkpoint, walked distance, summit/return or ascent.
                walkedAscent.BreakSupport();
                return;
            }
            step.y = 0f;
            float distance = step.magnitude;

            if (hasJunctionCheckpoint)
            {
                // The observer supplies a real post-Move, requested, advancing, grounded segment. Re-anchor
                // on an unsupported displacement; do not connect the two sides of a jump, skid or relocation.
                if (walker.TryGetControlledGroundStep(out Vector3 from, out Vector3 to)
                    && from.Equals(previousSample) && to.Equals(position))
                    walkedAscent.ObserveRise(to.y - from.y);
                else if ((position - previousSample).sqrMagnitude > .0001f)
                    walkedAscent.BreakSupport();
            }

            if (ReachedDestination)
            {
                if (junctionInputAvailable) TryChooseLookoutReturn(position);
                ReturnTrail |= TrailAt(position);
                returnDistance += distance;
                if (trailhead.Contains(position))
                {
                    double elapsed = Time.timeAsDouble - startedAt.GetValueOrDefault(Time.timeAsDouble);
                    if (completionGate != null && !completionGate(elapsed))
                    {
                        UpdateElevationTelemetry();
                        return;
                    }
                    RoundTripElapsedSeconds = elapsed;
                    ReturnedToTrailhead = true;
                    CompletedCheckpoints = TotalCheckpoints;
                    CompletionCount++;
                    RecordCompletedJourney();
                    JourneyCompleted?.Invoke();
                }
                UpdateElevationTelemetry();
                return;
            }

            if (!startedAt.HasValue && (distance > 0.001f || !trailhead.Contains(position)))
            {
                startedAt = Time.timeAsDouble - Time.deltaTime;
            }

            if (startedAt.HasValue)
            {
                OutboundTrail |= TrailAt(position);
                HorizontalDistance += distance;
                ElapsedSeconds = Time.timeAsDouble - startedAt.Value;
            }
            TrackEarlyStationReturn(previousSample, position);

            if (hasJunctionCheckpoint && !ReachedJunction)
            {
                if (junction.Contains(position))
                {
                    ReachedJunction = true;
                    MissedJunctionAtLookout = false;
                    CompletedCheckpoints = 1;
                }
                else if (destination.Contains(position))
                {
                    MissedJunctionAtLookout = true;
                }
                UpdateElevationTelemetry();
                return;
            }

            if (destination.Contains(position))
            {
                ReachedDestination = true;
                CompletedCheckpoints = hasJunctionCheckpoint ? 2 : 1;
            }
            else if (junctionInputAvailable && ReachedJunction)
            {
                TryChooseJunctionPlan(position);
            }

            UpdateElevationTelemetry();
        }

        private void EnsureElevationProfileBuilt()
        {
            if (elevationProfileBuilt || fieldMap == null || fieldMap.DirectTrail == null || fieldMap.DirectTrail.Length < 2)
            {
                return;
            }

            trailheadBaseY = fieldMap.DirectTrail[0].y;
            directRelHeights = BuildProfileSamples(fieldMap.DirectTrail, out directMinRel, out directMaxRel);
            if (fieldMap.GentleTrail != null && fieldMap.GentleTrail.Length >= 2)
            {
                gentleRelHeights = BuildProfileSamples(fieldMap.GentleTrail, out gentleMinRel, out gentleMaxRel);
            }
            else
            {
                gentleRelHeights = directRelHeights;
                gentleMinRel = directMinRel;
                gentleMaxRel = directMaxRel;
            }
            elevationProfileBuilt = true;
            BuildTrailComparison();
        }

        private void BuildTrailComparison()
        {
            Vector3[] direct = fieldMap.DirectTrail;
            Vector3[] gentle = fieldMap.GentleTrail;
            if (direct == null || gentle == null || direct.Length < 2 || gentle.Length < 2)
            {
                return;
            }

            // The trails share their first points (trailhead to junction); steepness is measured where they differ.
            int shared = 1;
            while (shared < direct.Length && shared < gentle.Length
                && Vector2.Distance(new Vector2(direct[shared].x, direct[shared].z), new Vector2(gentle[shared].x, gentle[shared].z)) < 0.05f)
            {
                shared++;
            }
            SharedTrailPointCount = shared;
            DirectComparison = MeasureTrail(direct, shared - 1);
            GentleComparison = MeasureTrail(gentle, shared - 1);
            HasTrailComparison = true;
        }

        // Branch distances start at the last shared waypoint, not at the hiker or signpost.
        // Keep the original simple prompt for courses where that point is not the actual junction.
        private bool CanCompareFromFork => HasTrailComparison && SharedTrailPointCount > 1
            && DirectComparison.BranchMeters > 0f && GentleComparison.BranchMeters > 0f
            && fieldMap != null && fieldMap.DirectTrail is { } trail && trail.Length >= SharedTrailPointCount
            && Vector3.Distance(trail[SharedTrailPointCount - 1], junctionAnchor) < .05f;

        private float TrailHeight(Vector3[] trail, float x, float z)
        {
            float ground = fieldMap.SampleTerrainHeight(x, z);
            return CreekGuide != null && trail == CreekGuide.Trail
                ? CreekGuide.WalkingHeight(x, z, ground) : ground;
        }

        private TrailComparison MeasureTrail(Vector3[] trail, int branchStart)
        {
            float total = 0f;
            float branch = 0f;
            for (int i = 1; i < trail.Length; i++)
            {
                float segment = Vector2.Distance(new Vector2(trail[i - 1].x, trail[i - 1].z), new Vector2(trail[i].x, trail[i].z));
                total += segment;
                if (i > branchStart) branch += segment;
            }

            // Walking height every metre along the branch, then the steepest rise over any 10 m of it.
            int steps = Mathf.Max(1, Mathf.CeilToInt(branch));
            var heights = new float[steps + 1];
            for (int k = 0; k <= steps; k++)
            {
                Vector2 p = PointAlong(trail, branchStart, Mathf.Min(branch, k));
                heights[k] = TrailHeight(trail, p.x, p.y);
            }
            int window = Mathf.Min(steps, Mathf.RoundToInt(GradeWindowMeters));
            float maxGrade = 0f;
            for (int k = 0; k + window <= steps; k++)
            {
                float run = Mathf.Min(branch, k + window) - k;
                if (run > 0.01f) maxGrade = Mathf.Max(maxGrade, (heights[k + window] - heights[k]) / run);
            }

            return new TrailComparison
            {
                OneWayMeters = total,
                BranchMeters = branch,
                BranchAverageGradePercent = branch > 0.01f ? (heights[steps] - heights[0]) / branch * 100f : 0f,
                BranchMaxGradePercent = maxGrade * 100f
            };
        }

        private static Vector2 PointAlong(Vector3[] trail, int startIndex, float distance)
        {
            for (int i = startIndex + 1; i < trail.Length; i++)
            {
                Vector2 a = new(trail[i - 1].x, trail[i - 1].z);
                Vector2 b = new(trail[i].x, trail[i].z);
                float length = Vector2.Distance(a, b);
                if (distance <= length || i == trail.Length - 1)
                {
                    return Vector2.Lerp(a, b, length > 0.0001f ? Mathf.Clamp01(distance / length) : 0f);
                }
                distance -= length;
            }
            return new Vector2(trail[^1].x, trail[^1].z);
        }

        private float[] BuildProfileSamples(Vector3[] trail, out float minRel, out float maxRel)
        {
            int n = trail.Length;
            float[] cumulative = new float[n];
            float total = 0f;
            for (int i = 1; i < n; i++)
            {
                total += Vector2.Distance(new Vector2(trail[i - 1].x, trail[i - 1].z), new Vector2(trail[i].x, trail[i].z));
                cumulative[i] = total;
            }

            var samples = new float[ElevationSampleCount];
            minRel = 0f;
            maxRel = 1f;
            for (int s = 0; s < ElevationSampleCount; s++)
            {
                float targetDist = total * (s / (float)(ElevationSampleCount - 1));
                int seg = 1;
                while (seg < n - 1 && cumulative[seg] < targetDist)
                {
                    seg++;
                }
                float segLen = Mathf.Max(0.001f, cumulative[seg] - cumulative[seg - 1]);
                float t = Mathf.Clamp01((targetDist - cumulative[seg - 1]) / segLen);
                float x = Mathf.Lerp(trail[seg - 1].x, trail[seg].x, t);
                float z = Mathf.Lerp(trail[seg - 1].z, trail[seg].z, t);
                float h = TrailHeight(trail, x, z) - trailheadBaseY;
                samples[s] = h;
                if (h < minRel) minRel = h;
                if (h > maxRel) maxRel = h;
            }
            return samples;
        }

        private void UpdateElevationTelemetry()
        {
            EnsureElevationProfileBuilt();
            if (walker == null)
            {
                return;
            }

            ElevationRelativeMeters = PrototypeHud.FootHeight(walker, walkerController) - trailheadBaseY;

            if (!elevationProfileBuilt || fieldMap == null)
            {
                return;
            }

            bool gentle = fieldMap.IsGentleRouteActive;
            ElevationProfileRouteName = gentle ? "Lối thoải" : "Lối dốc";
            ElevationProfileMaxRelativeMeters = gentle ? gentleMaxRel : directMaxRel;
            Vector3[] activePoints = fieldMap.ActiveTrailPoints;
            ElevationProfileProgress01 = ProjectProgressAlongTrail(walker.transform.position, activePoints);
        }

        private static float ProjectProgressAlongTrail(Vector3 position, Vector3[] points)
        {
            if (points == null || points.Length < 2)
            {
                return 0f;
            }

            float totalLen = 0f;
            float bestDistSqr = float.PositiveInfinity;
            float bestAlong = 0f;
            Vector2 p = new(position.x, position.z);

            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = new(points[i - 1].x, points[i - 1].z);
                Vector2 b = new(points[i].x, points[i].z);
                Vector2 ab = b - a;
                float segLen = ab.magnitude;
                if (segLen < 0.001f)
                {
                    continue;
                }
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (segLen * segLen));
                Vector2 closest = a + ab * t;
                float distSqr = (p - closest).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestAlong = totalLen + segLen * t;
                }
                totalLen += segLen;
            }

            return totalLen > 0.01f ? Mathf.Clamp01(bestAlong / totalLen) : 0f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || PrototypeHud.NormalHudSuppressed) return;
            float scale = PrototypeHud.Scale;
            float margin = PrototypeHud.Margin;
            float width = PrototypeHud.RightRailWidth;
            if (Screen.width < width + margin * 2f)
            {
                ElevationPanelRect = Rect.zero;
                PanelRect = Rect.zero;
                return;
            }

            EnsureRouteStyles();
            EnsureElevationProfileBuilt();

            int previousDepth = GUI.depth;
            GUI.depth = -4;

            bool clipped = false;
            JourneyRect = Rect.zero;
            if (hasJunctionCheckpoint && fieldMap != null && !fieldMap.IsOpen)
            {
                JourneyRect = new Rect(margin, margin, Mathf.Round(334f * scale), Mathf.Round(136f * scale));
                clipped |= DrawJourney(JourneyRect, scale);
            }
            float railX = Screen.width - margin - width;
            // The round minimap and its clock row own the upper-right corner while shown; the route card (and everything
            // that stacks under it) starts below them. With the full map open they are hidden and this is margin, as before.
            float missionTop = fieldMap != null ? fieldMap.RightRailTop : margin;
            bool cornerTaken = missionTop > margin;

            // Elevation and slope card built strictly from cached real trail/terrain heights. Upper right as before, unless the
            // minimap block holds that corner: then it moves to the left column, under the journey card (the old minimap's side),
            // so the right rail keeps room for the route card, G watch and H guide at 720p.
            if (elevationProfileBuilt && directRelHeights != null && hasJunctionCheckpoint)
            {
                float elevH = Mathf.Round(172f * scale);
                Rect elevRect = cornerTaken
                    ? new Rect(margin, JourneyRect.height > 0f ? JourneyRect.yMax + PrototypeHud.PanelGap : margin, width, elevH)
                    : new Rect(railX, margin, width, elevH);
                ElevationPanelRect = elevRect;
                clipped |= DrawElevationProfileStrip(elevRect, scale);
                if (!cornerTaken)
                {
                    missionTop = elevRect.yMax + PrototypeHud.PanelGap;
                }
            }
            else
            {
                ElevationPanelRect = Rect.zero;
            }

            bool planning = !startedAt.HasValue;
            bool showOrderHint = !planning && hasJunctionCheckpoint && !ReachedJunction && MissedJunctionAtLookout;
            bool showChecklist = hasJunctionCheckpoint;
            // While J is open it owns the rail below this card: only the three stock "previous" summary rows step aside
            // (J shows the receipts), so its history row never pushes the panel off a 720p screen. Back as soon as J closes.
            // The open C condition sheet owns the same lower rail (GDD §20 p22): the same three rows step aside, so the card
            // never reaches the sheet; back as soon as C closes.
            bool journalOwnsRail = journal != null && journal.IsOpen;
            bool conditionOwnsRail = survival != null && survival.IsConditionPanelOpen;
            bool previousStepAside = journalOwnsRail || conditionOwnsRail;
            bool showPrevious = !previousStepAside && (planning || ReturnedToTrailhead) && lastCompletedJourney != null;
            bool showDirectPrev = !previousStepAside && planning && lastDirectOutbound != null;
            bool showGentlePrev = !previousStepAside && planning && lastGentleOutbound != null;

            width = Mathf.Round(344f * scale);
            railX = Screen.width - margin - width;
            float pad = Mathf.Round(16f * scale);
            float headerH = Mathf.Round(32f * scale);
            float subH = Mathf.Round(30f * scale);
            float rowH = Mathf.Round(32f * scale);
            float divGap = Mathf.Round(12f * scale);

            bool showStats = JourneyRect.width == 0f;
            bool showJunctionChoice = walker != null && !JunctionOverlayOpen && CanReplanAtJunction(walker.transform.position);
            bool showWetRockNote = WetRockForkNoteVisible(showJunctionChoice);
            bool showForkComparison = showJunctionChoice && CanCompareFromFork;
            bool showComparison = planning && HasTrailComparison;
            float planRowH = Mathf.Round(28f * scale);
            float planNoteH = Mathf.Round(22f * scale);
            float contentH = headerH + divGap;
            if (showForkComparison) contentH += planRowH * 2f;
            else contentH += subH + (showWetRockNote ? rowH : 0f);
            if (showComparison) contentH += planRowH * 2f + planNoteH;
            else if (planning) contentH += rowH * 2f;
            else if (showStats) contentH += rowH;
            if (showChecklist) contentH += divGap + rowH * 3f;
            if (showOrderHint) contentH += rowH + Mathf.Round(4f * scale);
            if (ReturnedToTrailhead) contentH += rowH;
            if (showPrevious) contentH += rowH;
            if (showDirectPrev) contentH += rowH;
            if (showGentlePrev) contentH += rowH;

            float height = contentH + pad * 2f;
            Rect panel = new(railX, missionTop, width, height);
            PanelRect = panel;

            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.Background, PrototypeHud.WarmBorder);

            float x = panel.x + pad;
            float innerW = panel.width - pad * 2f;
            float y = panel.y + pad;

            // Header: amber mountain/diamond accent + mission title + compact counter badge.
            float iconOffset = Mathf.Round(28f * scale);
            PrototypeHud.DrawIcon(HudIcon.Flag, new Rect(x, y + 4f * scale, 23f * scale, 23f * scale),
                PrototypeHud.Cream, PrototypeHud.Accent);
            string titleText = showForkComparison ? "Từ ngã rẽ đến đài" : "Nhiệm vụ hành trình";
            string countText = hasJunctionCheckpoint ? $"{CompletedCheckpoints}/{TotalCheckpoints}" : (ReturnedToTrailhead ? "2/2" : ReachedDestination ? "1/2" : "0/2");
            float badgeW = Mathf.Round(48f * scale);
            Rect titleRect = new(x + iconOffset, y, innerW - iconOffset - badgeW - 4f, headerH);
            Rect badgeRect = new(x + innerW - badgeW, y + Mathf.Round(1.5f * scale), badgeW, headerH - Mathf.Round(3f * scale));
            PrototypeHud.DrawShadowLabel(titleRect, titleText, heading);
            PrototypeHud.DrawRoundedPanel(badgeRect, PrototypeHud.PanelInner, PrototypeHud.Accent, Mathf.Round(5f * scale), 1f);
            GUI.Label(badgeRect, countText, progressStyle);
            clipped |= PrototypeHud.IsTextClipped(titleText, heading, titleRect.width);
            y += headerH + Mathf.Round(3f * scale);

            PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
            y += divGap - Mathf.Round(3f * scale);

            // Active journey leg / status line.
            Trail activeTrail = ReachedDestination ? ReturnTrail : OutboundTrail;
            Trail guidance = ReturnGuidanceTrail != Trail.None ? ReturnGuidanceTrail : PlannedTrail;
            string trailLabel = DescribeTrail(activeTrail, DescribeTrail(guidance, "Đường chung"));
            string lookoutChoice = LookoutReturnChoiceLabel;
            string stageText = ReturnedToTrailhead ? "Đã hoàn thành"
                : EarlyStationReturnDistance.HasValue ? EarlyStationReturnText
                : planning ? "Chọn lối đi"
                : ReachedDestination ? (lookoutChoice ?? $"Lượt về · {trailLabel}")
                : showJunctionChoice ? (CreekGuide != null ? "Ngã rẽ · 1 Dốc / 2 Qua cầu" : "Ngã rẽ · 1 Dốc / 2 Ven suối")
                : $"Lượt đi · {trailLabel}";
            Rect stageRect = new(x, y, innerW, subH);
            if (!showForkComparison)
            {
                PrototypeHud.DrawShadowLabel(stageRect, stageText, caption);
                clipped |= PrototypeHud.IsTextClipped(stageText, caption, stageRect.width);
                y += subH;
            }
            if (!showForkComparison && showWetRockNote)
            {
                Rect noteRect = new(x, y, innerW, rowH);
                GUI.Label(noteRect, WetRockForkNote, line);
                clipped |= PrototypeHud.IsTextClipped(WetRockForkNote, line, noteRect.width);
                y += rowH;
            }

            DirectPlanRowRect = GentlePlanRowRect = Rect.zero;
            HighlightedPlanTrail = Trail.None;
            if (showComparison || showForkComparison)
            {
                clipped |= DrawTrailComparison(x, stageRect, innerW, planRowH, planNoteH, ref y, showForkComparison, showWetRockNote);
            }
            else if (planning)
            {
                string planLine = PlannedTrail == Trail.None
                    ? "[1] Lối dốc   ·   [2] Lối thoải"
                    : $"Đã chọn {DescribeTrail(PlannedTrail, "")}   ·   1/2 Đổi";
                Rect planRect = new(x, y, innerW, rowH);
                GUI.Label(planRect, planLine, line);
                clipped |= PrototypeHud.IsTextClipped(planLine, line, planRect.width);
                y += rowH;

                const string moveHint = "WASD Di chuyển · Chuột phải Xoay";
                Rect moveRect = new(x, y, innerW, rowH);
                GUI.Label(moveRect, moveHint, checkPendingStyle);
                clipped |= PrototypeHud.IsTextClipped(moveHint, checkPendingStyle, moveRect.width);
                y += rowH;
            }
            else if (showStats)
            {
                double elapsed = ReturnedToTrailhead ? RoundTripElapsedSeconds : Time.timeAsDouble - startedAt.Value;
                string statLine = EarlyStationReturnDistance is float stationDistance
                    ? $"{stationDistance:F0} m đã đi   ·   Có thể đi tiếp"
                    : $"{RoundTripDistance:F0} m   ·   {elapsed:F1} giây";
                Rect statRect = new(x, y, innerW, rowH);
                GUI.Label(statRect, statLine, line);
                clipped |= PrototypeHud.IsTextClipped(statLine, line, statRect.width);
                y += rowH;
            }

            // Ordered ValleyTrail checkpoint checklist.
            if (showChecklist)
            {
                y += Mathf.Round(3f * scale);
                PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
                y += divGap - Mathf.Round(3f * scale);

                clipped |= DrawChecklistItem(x, y, innerW, rowH, "Qua ngã rẽ", ReachedJunction, !ReachedJunction);
                y += rowH;
                clipped |= DrawChecklistItem(x, y, innerW, rowH, "Đến đài ngắm cảnh", ReachedDestination, ReachedJunction && !ReachedDestination);
                y += rowH;
                clipped |= DrawChecklistItem(x, y, innerW, rowH, "Quay về trạm nghỉ", ReturnedToTrailhead, ReachedDestination && !ReturnedToTrailhead);
                y += rowH;
            }

            if (showOrderHint)
            {
                y += Mathf.Round(3f * scale);
                const string hintText = "Cần qua ngã rẽ trước khi lên đài";
                Rect hintBox = new(x, y, innerW, rowH);
                PrototypeHud.DrawRoundedRect(hintBox, PrototypeHud.AccentSoft, Mathf.Round(5f * scale));
                Rect hintLabelRect = new(x + 6f, y, innerW - 12f, rowH);
                GUI.Label(hintLabelRect, hintText, warningStyle);
                clipped |= PrototypeHud.IsTextClipped(hintText, warningStyle, hintLabelRect.width);
                y += rowH + 1f;
            }

            if (ReturnedToTrailhead)
            {
                string resetLine = journal != null ? "R chuyến mới  ·  J xem nhật ký" : "Nhấn R để bắt đầu chuyến mới";
                Rect resetRect = new(x, y, innerW, rowH);
                GUI.Label(resetRect, resetLine, warningStyle);
                clipped |= PrototypeHud.IsTextClipped(resetLine, warningStyle, resetRect.width);
                y += rowH;
            }

            if (showPrevious)
            {
                Rect prevRect = new(x, y, innerW, rowH);
                GUI.Label(prevRect, lastCompletedJourney, checkPendingStyle);
                clipped |= PrototypeHud.IsTextClipped(lastCompletedJourney, checkPendingStyle, prevRect.width);
                y += rowH;
            }
            if (showDirectPrev)
            {
                Rect dRect = new(x, y, innerW, rowH);
                GUI.Label(dRect, lastDirectOutbound, checkPendingStyle);
                clipped |= PrototypeHud.IsTextClipped(lastDirectOutbound, checkPendingStyle, dRect.width);
                y += rowH;
            }
            if (showGentlePrev)
            {
                Rect gRect = new(x, y, innerW, rowH);
                GUI.Label(gRect, lastGentleOutbound, checkPendingStyle);
                clipped |= PrototypeHud.IsTextClipped(lastGentleOutbound, checkPendingStyle, gRect.width);
            }

            LastRouteTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        // Same 1/2 keys and planned-trail highlight at the station and at the fork.
        private bool DrawTrailComparison(float x, Rect stageRect, float innerW, float rowH, float noteH, ref float top,
            bool fromFork, bool wetRock)
        {
            float y = top;
            float s = PrototypeHud.Scale;
            float colW = Mathf.Round(62f * s);
            float maxX = x + innerW - colW;
            float avgX = maxX - colW;
            float lenX = fromFork ? maxX : avgX - colW;
            bool clipped = false;

            if (fromFork)
            {
                // Trade the grade columns for the current hazard and real rest option, even with N off.
                string gentle = CreekGuide != null ? "Thoải · Qua hai cầu" : "Thoải · Ven suối";
                if (fieldMap.RestSpot.HasValue)
                    gentle = CreekGuide != null ? "Thoải · Cầu và trại nghỉ" : "Thoải · Gần trại nghỉ";
                clipped |= Row(Trail.Direct, "1", wetRock ? "Dốc · Đá ướt, đi chậm" : "Lối dốc", DirectComparison);
                clipped |= Row(Trail.Gentle, "2", gentle, GentleComparison);
                top = y;
                return clipped;
            }

            clipped |= Header(lenX, "Dài");
            clipped |= Header(avgX, "TB");
            clipped |= Header(maxX, "Max");

            clipped |= Row(Trail.Direct, "1", "Lối dốc", DirectComparison);
            clipped |= Row(Trail.Gentle, "2", "Lối thoải", GentleComparison);

            const string note = "Một chiều · dốc sau ngã rẽ, Max theo 10 m";
            Rect noteRect = new(x, y, innerW, noteH);
            GUI.Label(noteRect, note, planNoteStyle);
            clipped |= Overflows(note, planNoteStyle, noteRect.width);
            y += noteH;
            top = y;
            return clipped;

            bool Header(float left, string text)
            {
                Rect r = new(left, stageRect.y + Mathf.Round(4f * s), colW, stageRect.height);
                GUI.Label(r, text, planHeaderStyle);
                return Overflows(text, planHeaderStyle, r.width);
            }

            bool Row(Trail trail, string key, string name, TrailComparison metrics)
            {
                bool selected = PlannedTrail == trail;
                Rect row = new(x - Mathf.Round(6f * s), y, innerW + Mathf.Round(12f * s), rowH);
                if (trail == Trail.Direct) DirectPlanRowRect = row; else GentlePlanRowRect = row;
                if (selected)
                {
                    HighlightedPlanTrail = trail;
                    PrototypeHud.DrawRoundedPanel(row, PrototypeHud.AccentSoft, PrototypeHud.Accent, Mathf.Round(5f * s), 1f);
                }

                float keyH = Mathf.Round(19f * s);
                Rect keyRect = new(x, y + Mathf.Round((rowH - keyH) * .5f), keyH, keyH);
                PrototypeHud.DrawRoundedPanel(keyRect, PrototypeHud.BackgroundDeep,
                    selected ? PrototypeHud.Accent : PrototypeHud.WarmBorderStrong, Mathf.Round(4f * s), 1f);
                progressStyle.normal.textColor = selected ? PrototypeHud.Accent : PrototypeHud.Cream;
                GUI.Label(keyRect, key, progressStyle);
                progressStyle.normal.textColor = PrototypeHud.Accent;

                Rect nameRect = new(keyRect.xMax + Mathf.Round(7f * s), y, lenX - keyRect.xMax - Mathf.Round(7f * s), rowH);
                GUIStyle nameStyle = checkActiveStyle;
                nameStyle.normal.textColor = selected ? PrototypeHud.Accent : PrototypeHud.Cream;
                GUI.Label(nameRect, name, nameStyle);
                nameStyle.normal.textColor = PrototypeHud.Cream;
                string length = $"{(fromFork ? metrics.BranchMeters : metrics.OneWayMeters):F0} m";
                GUI.Label(new Rect(lenX, y, colW, rowH), length, planValueStyle);
                bool overflow = Overflows(name, nameStyle, nameRect.width) || Overflows(length, planValueStyle, colW);
                if (!fromFork)
                {
                    string average = $"{metrics.BranchAverageGradePercent:F0}%";
                    string steepest = $"{metrics.BranchMaxGradePercent:F0}%";
                    GUI.Label(new Rect(avgX, y, colW, rowH), average, planValueStyle);
                    GUI.Label(new Rect(maxX, y, colW, rowH), steepest, planValueStyle);
                    overflow |= Overflows(average, planValueStyle, colW) || Overflows(steepest, planValueStyle, colW);
                }
                y += rowH;
                return overflow;
            }

            // Stricter than the shared check: these narrow columns must fit without wrapping.
            static bool Overflows(string text, GUIStyle style, float width) => style.CalcSize(new GUIContent(text)).x > width;
        }

        private bool DrawJourney(Rect rect, float s)
        {
            PrototypeHud.DrawRoundedPanel(rect, PrototypeHud.Background, PrototypeHud.WarmBorder);
            float pad = Mathf.Round(14f * s);
            float size = Mathf.Round(66f * s);
            float x = rect.x + pad + size + pad;
            float w = rect.xMax - x - pad;
            if (trailBadge == null) trailBadge = CreateTrailBadge();
            GUI.DrawTexture(new Rect(rect.x + pad, rect.y + pad, size, size), trailBadge);
            const string area = "Thung lũng Thông";
            string surface = walker.CurrentSurface;
            GUI.Label(new Rect(x, rect.y + 16f * s, w, 32f * s), area, journeyTitle);
            GUI.Label(new Rect(x, rect.y + 48f * s, w, 27f * s), surface, line);
            float bottom = rect.y + Mathf.Round(91f * s);
            PrototypeHud.Fill(new Rect(rect.x + pad, bottom, rect.width - 2f * pad, 1f), PrototypeHud.Divider);
            double elapsed = ReturnedToTrailhead ? RoundTripElapsedSeconds : Time.timeAsDouble - (startedAt ?? Time.timeAsDouble);
            string distance = $"Đã đi   {(EarlyStationReturnDistance ?? RoundTripDistance):F0} m";
            Rect readout = new(rect.x + pad, bottom, rect.width * .53f, rect.yMax - bottom);
            GUI.Label(readout, distance, checkActiveStyle);
            if (EarlyStationReturnDistance.HasValue)
            {
                // Snapshot distance at arrival, not a new elapsed-time claim about older/resumed trips.
                const string resume = "Có thể đi tiếp";
                Rect resumeRect = new(readout.xMax, bottom, rect.xMax - pad - readout.xMax, readout.height);
                GUI.Label(resumeRect, resume, checkActiveStyle);
                return PrototypeHud.IsTextClipped(area, journeyTitle, w) || PrototypeHud.IsTextClipped(surface, line, w)
                    || PrototypeHud.IsTextClipped(distance, checkActiveStyle, readout.width)
                    || PrototypeHud.IsTextClipped(resume, checkActiveStyle, resumeRect.width);
            }

            string duration = $"{TimeSpan.FromSeconds(elapsed):mm\\:ss}";
            if (elapsed >= 3600) duration = $"{(int)(elapsed / 3600)}:" + duration;
            Vector2 clock = new(rect.x + rect.width * .63f, readout.center.y);
            PrototypeHud.DrawDisc(clock, 17f * s, PrototypeHud.CreamMuted);
            PrototypeHud.DrawDisc(clock, 14f * s, PrototypeHud.BackgroundDeep);
            PrototypeHud.DrawLine(clock, clock + Vector2.up * 5f * s, 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(clock, clock + new Vector2(4f, 2f) * s, 1.6f, PrototypeHud.Cream);
            Rect timer = new(clock.x + 15f * s, bottom, rect.xMax - clock.x - pad - 15f * s, readout.height);
            GUI.Label(timer, duration, checkActiveStyle);
            return PrototypeHud.IsTextClipped(area, journeyTitle, w) || PrototypeHud.IsTextClipped(surface, line, w)
                || PrototypeHud.IsTextClipped(distance, checkActiveStyle, readout.width)
                || PrototypeHud.IsTextClipped(duration, checkActiveStyle, timer.width);
        }

        // A trail patch, drawn in local coordinates once for this course.
        private static Texture2D CreateTrailBadge()
        {
            const int n = 144;
            var badge = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Valley Trail", mipMapBias = -.45f };
            var pixels = new Color32[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = i / (n - 1f), y = j / (n - 1f);
                float r = Vector2.Distance(new Vector2(x,y), new Vector2(.5f,.5f));
                if (r > .493f) continue;
                Color32 color = new(244, 183, 83, 255);
                if (r < .467f) color = new(29, 44, 35, 255);
                if (r < .448f)
                {
                    color = Color.Lerp(new Color32(255, 196, 101, 255), new Color32(237, 108, 48, 255), (y - .38f) * 1.8f);
                    if (Vector2.Distance(new Vector2(x,y), new Vector2(.62f,.69f)) < .15f) color = new(255, 240, 173, 255);
                    float ridge = .79f - Mathf.Abs(x - .39f) * 1.22f;
                    if (y < .62f - .72f * Mathf.Abs(x - .81f)) color = new(115, 107, 66, 255);
                    if (y < ridge)
                    {
                        color = x < .39f ? new Color32(89, 113, 85, 255) : new Color32(45, 69, 62, 255);
                        if (y > .64f + .026f * Mathf.Sin(58f * x)) color = new(255, 241, 196, 255);
                    }
                    if (y < .23f + .51f * Mathf.Abs(x - .5f)) color = new(23, 48, 40, 255);
                    if (y < .38f && Mathf.Abs(x - .5f - .095f * Mathf.Sin(17f * y)) < .19f * (.4f - y))
                        color = new(240, 187, 87, 255);
                    float tree = Mathf.Abs(x - .5f);
                    if (y < .49f && y > .22f && Mathf.Abs(tree - .29f) < (.52f - y) * .34f + .02f * Mathf.Sin(y * 80f))
                        color = new(18, 40, 32, 255);
                }
                pixels[j * n + i] = color;
            }
            PrototypeHud.SetArtwork(badge, pixels);
            return badge;
        }

        private static Texture2D BuildRidge(float[] heights, float min, float max)
        {
            const int width = 640, height = 180;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp, name = "Elevation profile"
            };
            var pixels = new Color32[width * height];
            for (int i = 0; i < width; i++)
            {
                float f = i * (heights.Length - 1f) / (width - 1);
                int k = Mathf.Min(heights.Length - 2, (int)f);
                float h = Mathf.Lerp(heights[k], heights[k + 1], f - k);
                float edge = Mathf.InverseLerp(min, max, h) * (height - 1);
                for (int j = 0; j < height && j <= edge + 2; j++)
                {
                    Color32 tint = Color.Lerp(new Color32(64, 75, 24, 208), new Color32(176, 192, 57, 248), j / (float)height);
                    pixels[j * width + i] = j >= edge - 2 ? new Color32(241, 244, 163, 255) : tint;
                }
            }
            PrototypeHud.SetArtwork(texture, pixels);
            return texture;
        }

        private bool DrawElevationProfileStrip(Rect rect, float scale)
        {
            PrototypeHud.DrawRoundedPanel(rect, PrototypeHud.Background, PrototypeHud.WarmBorder);

            float padX = Mathf.Round(16f * scale);
            float padY = Mathf.Round(12f * scale);
            float headerH = Mathf.Round(54f * scale);
            float x = rect.x + padX;
            float w = rect.width - padX * 2f;
            float y = rect.y + padY;
            bool gentle = fieldMap != null && fieldMap.IsGentleRouteActive;
            float[] samples = gentle ? gentleRelHeights : directRelHeights;
            float minRel = Mathf.Min(0f, gentle ? gentleMinRel : directMinRel);
            float maxRel = Mathf.Max(4f, Mathf.Ceil((gentle ? gentleMaxRel : directMaxRel) / 2f) * 2f);
            float elevation = Mathf.Abs(ElevationRelativeMeters) < .05f ? 0f : ElevationRelativeMeters;
            float slope = walker != null ? walker.CurrentSlopeDegrees : 0f;
            float first = Mathf.Round(126f * scale);
            float second = Mathf.Round(142f * scale);
            bool clipped = Metric(x, first, ElevationProfileCaption, ElevationProfileRouteName);
            clipped |= Metric(x + first, second, "So với trạm", $"{elevation:+0.0;-0.0;+0.0} m");
            clipped |= Metric(x + first + second, w - first - second, "Độ dốc", $"{slope:F0}°");
            PrototypeHud.Fill(new Rect(x, y + headerH, w, 1f), PrototypeHud.Divider);

            bool Metric(float left, float width, string label, string value)
            {
                GUI.Label(new Rect(left, y, width, 19f * scale), label, elevHeaderStyle);
                GUI.Label(new Rect(left, y + 19f * scale, width, 30f * scale), value, elevMetricStyle);
                if (left > x)
                    PrototypeHud.Fill(new Rect(left - 16f * scale, y + 4f * scale, 1f, 38f * scale), PrototypeHud.Divider);
                return PrototypeHud.IsTextClipped(label, elevHeaderStyle, width) || PrototypeHud.IsTextClipped(value, elevMetricStyle, width);
            }

            // Recessed chart area with left Y-axis ticks (relative meters above Trailhead).
            float chartTop = y + headerH + Mathf.Round(10f * scale);
            float chartH = rect.yMax - padY - chartTop;
            float axisW = Mathf.Round(48f * scale);
            Rect chartRect = new(x + axisW, chartTop, w - axisW, chartH);

            PrototypeHud.DrawRoundedPanel(chartRect, PrototypeHud.PanelInner, PrototypeHud.Divider, Mathf.Round(4f * scale), 1f);

            // Left relative-height labels & hairline grid.
            string topTick = $"+{maxRel:F0}m";
            string midTick = $"+{(minRel + maxRel) * 0.5f:F0}m";
            string botTick = $"{minRel:+0;-0;+0}m";
            float tickH = Mathf.Round(18f * scale);
            GUI.Label(new Rect(x, chartRect.y - 1f, axisW - 4f, tickH), topTick, elevAxisStyle);
            GUI.Label(new Rect(x, chartRect.center.y - tickH * 0.5f, axisW - 4f, tickH), midTick, elevAxisStyle);
            GUI.Label(new Rect(x, chartRect.yMax - tickH + 1f, axisW - 4f, tickH), botTick, elevAxisStyle);

            PrototypeHud.Fill(new Rect(chartRect.x + 2f, chartRect.center.y, chartRect.width - 4f, 1f), PrototypeHud.Divider);
            PrototypeHud.Fill(new Rect(chartRect.x + 2f, chartRect.y + chartRect.height * 0.25f, chartRect.width - 4f, 1f),
                new Color(0.45f, 0.44f, 0.34f, 0.14f));
            PrototypeHud.Fill(new Rect(chartRect.x + 2f, chartRect.y + chartRect.height * 0.75f, chartRect.width - 4f, 1f),
                new Color(0.45f, 0.44f, 0.34f, 0.14f));

            // Plot cached real route elevation fill & ridge curve.
            float plotPadX = Mathf.Round(6f * scale);
            float plotPadY = Mathf.Round(5f * scale);
            float plotLeft = chartRect.x + plotPadX;
            float plotW = chartRect.width - plotPadX * 2f;
            float plotTop = chartRect.y + plotPadY;
            float plotBot = chartRect.yMax - plotPadY;
            float plotH = Mathf.Max(8f, plotBot - plotTop);

            if (samples != null && samples.Length >= 2)
            {
                if (gentle && gentleRidge == null) gentleRidge = BuildRidge(samples, minRel, maxRel);
                if (!gentle && directRidge == null) directRidge = BuildRidge(samples, minRel, maxRel);
                GUI.DrawTexture(new Rect(plotLeft, plotTop, plotW, plotH), gentle ? gentleRidge : directRidge);
                // Summit marker at right end of outbound curve.
                float endY = plotBot - Mathf.InverseLerp(minRel, maxRel, samples[^1]) * plotH;
                PrototypeHud.DrawDisc(new Vector2(plotLeft + plotW, endY), 5f * scale, PrototypeHud.FlagRed);

                // Glowing amber dot marking player's real progress along the active route profile.
                float dotX = plotLeft + Mathf.Clamp01(ElevationProfileProgress01) * plotW;
                float clampedElev = Mathf.Clamp(ElevationRelativeMeters, minRel, maxRel);
                float dotY = plotBot - Mathf.InverseLerp(minRel, maxRel, clampedElev) * plotH;
                PrototypeHud.DrawDisc(new Vector2(dotX, dotY), 16f * scale, PrototypeHud.PanelInner);
                PrototypeHud.DrawDisc(new Vector2(dotX, dotY), 12f * scale, PrototypeHud.Accent);
                PrototypeHud.DrawDisc(new Vector2(dotX, dotY), 5f * scale, PrototypeHud.Cream);
            }

            return clipped;
        }

        private bool DrawChecklistItem(float x, float y, float width, float height, string text, bool done, bool active)
        {
            float scale = PrototypeHud.Scale;
            float boxSize = Mathf.Round(17f * scale);
            if (active)
                PrototypeHud.DrawRoundedRect(new Rect(x - 6f * scale, y, width + 12f * scale, height),
                    new Color(.77f, .48f, .04f, .11f), 5f * scale);
            Rect box = new(x, y + Mathf.Round((height - boxSize) * 0.5f), boxSize, boxSize);
            if (done)
            {
                PrototypeHud.DrawRoundedPanel(box, PrototypeHud.PanelInner, PrototypeHud.CompleteGreen, Mathf.Round(2.5f * scale), 1.15f);
                Vector2 mid = box.center + new Vector2(-1, 3) * scale;
                PrototypeHud.DrawLine(mid + new Vector2(-4,-4) * scale, mid, 2f * scale, PrototypeHud.CompleteGreen);
                PrototypeHud.DrawLine(mid, mid + new Vector2(7,-8) * scale, 2f * scale, PrototypeHud.CompleteGreen);
            }
            else if (active)
            {
                PrototypeHud.DrawRoundedPanel(box, PrototypeHud.AccentSoft, PrototypeHud.Accent, Mathf.Round(2.5f * scale), 1.25f);
                PrototypeHud.DrawDiamond(box.center, 7f * scale, PrototypeHud.Accent);
            }
            else
            {
                PrototypeHud.DrawRoundedPanel(box, PrototypeHud.PanelInner, PrototypeHud.WarmBorder, Mathf.Round(2.5f * scale), 1f);
            }

            float textX = x + boxSize + Mathf.Round(7f * scale);
            Rect labelRect = new(textX, y, width - (textX - x), height);
            GUIStyle style = done ? checkDoneStyle : active ? checkActiveStyle : checkPendingStyle;
            GUI.Label(labelRect, text, style);
            return PrototypeHud.IsTextClipped(text, style, labelRect.width);
        }

        private void EnsureRouteStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (heading != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            journeyTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(22), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.Cream }
            };
            heading = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(20),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Accent }
            };
            caption = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(17),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            line = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            checkActiveStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(17),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            checkDoneStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CompleteGreen }
            };
            checkPendingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            progressStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Accent }
            };
            warningStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Accent }
            };
            elevHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            elevMetricStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(21),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            planHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            planNoteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            planValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                normal = { textColor = PrototypeHud.Cream }
            };
            elevAxisStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
        }

        private void ResetRoute()
        {
            ProgressEpoch++;
            ClearEarlyStationReturn();
            walkedAscent = default;
            if (ReachedDestination)
            {
                previousResult = $"Lượt đi trước   {FormatResult(ElapsedSeconds, HorizontalDistance)}";
            }
            ReachedJunction = false;
            MissedJunctionAtLookout = false;
            ReachedDestination = false;
            ReturnedToTrailhead = false;
            CompletedCheckpoints = 0;
            PlannedTrail = Trail.None;
            PlannedReturnTrail = Trail.None;
            OutboundTrail = Trail.None;
            ReturnTrail = Trail.None;
            previousPosition = walker.transform.position;
            startedAt = null;
            HorizontalDistance = 0f;
            ElapsedSeconds = 0;
            returnDistance = 0f;
            RoundTripElapsedSeconds = 0;
            UpdateElevationTelemetry();
        }

        // About one hiker width (CharacterController radius 0.5 m). When the two trail centrelines are this close in
        // distance, the hiker straddles the line between them and the spot cannot be credited to either trail.
        private const float TrailAmbiguityMeters = 1f;

        private Trail TrailAt(Vector3 position)
        {
            if (directCorridor != null || gentleCorridor != null)
            {
                // The junction and lookout arrival areas belong to both trails (the corridors already leave out these
                // shared points), so standing there counts for neither, even where one corridor's end reaches in.
                if ((hasJunctionCheckpoint && junction.Contains(position)) || destination.Contains(position))
                {
                    return Trail.None;
                }

                // Credit the closest centreline that passes the corridor test (half-width and 3.5 m height). Where the
                // corridors overlap and both centrelines are about equally close, the spot is shared: neither counts.
                float direct = ClosestCorridorDistance(position, directCorridor, corridorHalfWidth);
                float gentle = GentleCorridorDistance(position);
                if (direct < 0f)
                {
                    return gentle < 0f ? Trail.None : Trail.Gentle;
                }
                if (gentle < 0f)
                {
                    return Trail.Direct;
                }
                if (Mathf.Abs(direct - gentle) < TrailAmbiguityMeters)
                {
                    return Trail.None;
                }
                return direct < gentle ? Trail.Direct : Trail.Gentle;
            }
            if (directSection.Contains(position))
            {
                return Trail.Direct;
            }
            return gentleSection.Contains(position) ? Trail.Gentle : Trail.None;
        }

        // Measure both physical corridors independently; never join the summit back to the creek.
        private float GentleCorridorDistance(Vector3 position)
        {
            float bank = ClosestCorridorDistance(position, gentleCorridor, corridorHalfWidth);
            if (CreekGuide == null || !CreekGuide.CanFollow(position, corridorHalfWidth)) return bank;
            float crossing = ClosestCorridorDistance(position, CreekGuide.Crossing, corridorHalfWidth);
            return crossing >= 0f && (bank < 0f || crossing < bank) ? crossing : bank;
        }

        // Horizontal distance to the closest centreline segment within the corridor half-width whose height is within
        // 3.5 m of the position, or -1 when no segment qualifies.
        private static float ClosestCorridorDistance(Vector3 position, Vector3[] points, float halfWidth)
        {
            if (points == null || points.Length < 2)
            {
                return -1f;
            }

            float maxDistanceSqr = halfWidth * halfWidth;
            float bestSqr = float.MaxValue;
            Vector2 p = new(position.x, position.z);
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a3 = points[i - 1];
                Vector3 b3 = points[i];
                Vector2 a = new(a3.x, a3.z);
                Vector2 b = new(b3.x, b3.z);
                Vector2 ab = b - a;
                float lengthSqr = ab.sqrMagnitude;
                float t = lengthSqr > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr) : 0f;
                Vector2 closest = a + ab * t;
                float distanceSqr = (p - closest).sqrMagnitude;
                if (distanceSqr <= maxDistanceSqr && distanceSqr < bestSqr)
                {
                    float segmentY = Mathf.Lerp(a3.y, b3.y, t);
                    if (Mathf.Abs(position.y - segmentY) <= 3.5f)
                    {
                        bestSqr = distanceSqr;
                    }
                }
            }
            return bestSqr == float.MaxValue ? -1f : Mathf.Sqrt(bestSqr);
        }

        private void RecordCompletedJourney()
        {
            lastCompletedJourney = $"Khứ hồi trước   {FormatResult(RoundTripElapsedSeconds, RoundTripDistance)}";
            string outbound = FormatResult(ElapsedSeconds, HorizontalDistance);
            switch (OutboundTrail)
            {
                case Trail.Direct:
                    lastDirectOutbound = $"Lối dốc lần trước   {outbound}";
                    break;
                case Trail.Gentle:
                    lastGentleOutbound = $"Lối thoải lần trước   {outbound}";
                    break;
            }
        }

        private static string DescribeTrail(Trail trail, string emptyLabel)
        {
            return trail switch
            {
                Trail.Direct => "Lối dốc",
                Trail.Gentle => "Lối thoải",
                Trail.Mixed => "Cả hai lối",
                _ => emptyLabel
            };
        }

        private static Bounds CreateArrivalBounds(Vector3 groundCenter, float halfExtent, float height)
        {
            return new Bounds(groundCenter + Vector3.up * (height * 0.25f),
                new Vector3(halfExtent * 2f, height, halfExtent * 2f));
        }

        private static string FormatResult(double elapsedSeconds, float horizontalDistance)
        {
            return $"{horizontalDistance:F0} m     {elapsedSeconds:F1} giây";
        }

        private void OnDestroy()
        {
            if (trailBadge != null) Destroy(trailBadge);
            if (directRidge != null) Destroy(directRidge);
            if (gentleRidge != null) Destroy(gentleRidge);
            if (walker != null)
            {
                walker.Respawned -= ResetRoute;
            }
        }
    }

    // Count positive, backed excursions, not every positive foot sample. A turn must clear 35 cm in
    // the opposite direction before it starts another leg. Smaller oscillations neither ratchet the
    // running high point nor discard a slow, sustained climb; true repeated ascents still count.
    internal struct RoundTripAscent
    {
        internal const double TurnMetres = .35d;
        internal const float MaxMetres = 100_000f;
        private double height, trough, summit, committed;
        private bool climbing, unknown;

        private double Gain => committed + (climbing ? summit - trough : 0d);
        internal float? GainMetres => !unknown && Gain >= TurnMetres && Gain <= MaxMetres
            ? (float)Gain : null;

        internal void ObserveRise(float signedMetres)
        {
            if (unknown) return;
            if (!float.IsFinite(signedMetres))
            {
                MarkUnknown();
                return;
            }

            height += signedMetres;
            if (climbing)
            {
                summit = Math.Max(summit, height);
                if (summit - height >= TurnMetres)
                {
                    committed += summit - trough;
                    trough = height;
                    climbing = false;
                }
            }
            else
            {
                trough = Math.Min(trough, height);
                if (height - trough >= TurnMetres)
                {
                    summit = height;
                    climbing = true;
                }
            }
            if (Gain > MaxMetres) MarkUnknown();
        }

        internal void BreakSupport()
        {
            if (unknown) return;
            committed = Gain;
            height = trough = summit = 0d;
            climbing = false;
        }

        internal void MarkUnknown()
        {
            this = default;
            unknown = true;
        }

        // Save seam: the cumulative proved gain (committed legs plus the leg in progress, as BreakSupport would keep),
        // floored to whole millimetres so a save never claims more than was walked. False once the lineage is unknown.
        internal const int MaxMillimetres = (int)(MaxMetres * 1000d);

        internal bool TryCaptureMillimetres(out int millimetres)
        {
            millimetres = 0;
            double gain = Gain;
            if (unknown || !double.IsFinite(gain) || gain < 0d || gain > MaxMetres) return false;
            // The epsilon keeps an exact restored value stable across repeated F5/F9 (no 1 mm drift per cycle).
            millimetres = (int)Math.Min(MaxMillimetres, Math.Floor(gain * 1000d + 1e-6));
            return true;
        }

        // Restore seam: a known saved total becomes committed history with no support sample, exactly like
        // BreakSupport, so the restore relocation adds nothing and only later genuine grounded rises count.
        // Absent (negative) or out-of-range input is an unknown lineage, never a measured zero.
        internal static RoundTripAscent Restore(int savedMillimetres)
        {
            var ascent = default(RoundTripAscent);
            if (savedMillimetres < 0 || savedMillimetres > MaxMillimetres) ascent.MarkUnknown();
            else ascent.committed = savedMillimetres / 1000d;
            return ascent;
        }
    }
}
