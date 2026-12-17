using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeWalker : MonoBehaviour
    {
        public enum MovementPace
        {
            Idle,
            Resting,
            SlowWalk,
            Walk,
            Run,
            Swimming
        }

        public readonly struct SurfaceInfo
        {
            public readonly string Label;
            public readonly float SpeedMultiplier;
            public readonly float ExertionMultiplier;
            public readonly bool IsOffTrail;

            public SurfaceInfo(string label, float speedMultiplier, float exertionMultiplier, bool isOffTrail)
            {
                Label = label;
                SpeedMultiplier = speedMultiplier;
                ExertionMultiplier = exertionMultiplier;
                IsOffTrail = isOffTrail;
            }
        }

        [SerializeField, Min(0f)] private float walkSpeed = 4f;
        [SerializeField, Min(0f)] private float slowWalkSpeed = 2.2f;
        [SerializeField, Min(0f)] private float runSpeed = 5.8f;
        [SerializeField, Min(0f)] private float groundStickSpeed = 2f;

        private CharacterController controller;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeHikerVisual visual;
        private PrototypeControls controls;
        private PrototypeSurvival survival;
        private Func<Vector3, SurfaceInfo> surfaceSampler;
        private bool trekkingPhysicsEnabled;
        private const float PeakRainRockSpeedFactor = .8f;
        private const string RainRockLabel = "Đá ướt";
        private TerrainCollider wetRockTerrain;
        private Func<Vector3, bool> authoredRockAtContact;
        private Func<double> exposedRainIntensity;
        private bool terrainContactThisMove;
        private bool supportedByWetRockTerrain;
        private WetRockFooting wetRockFooting;
        private ValleyWetRockScrape scrapeVoice;
        private ValleyTrailFootfalls footfalls;
        private ValleyTarnWading tarnWading;
        private ValleyTarnSurfaceSwim surfaceSwim;
        private int surfaceSwimMotorFrame = -1;
        private int swimEntryProbeFrame = -1;
        private bool swimEntryPossible;
        private bool scrapePending;
        // One native wet-rock slip, at most one fatigue charge. Armed only at a native skid onset, decided once on
        // that episode's first moving skid frame, cleared by R/F9 and an airborne cut. Session-only, never saved.
        private enum SlipFatigue : byte { None, Pending, Charged }
        private SlipFatigue slipFatigue;
        private SprintRearm sprintRearm;
        private ValleyTrekkingPole trekkingPole;

        private Vector3 spawnPosition;
        private float verticalVelocity;
        private int resetFrame = -1;

        // Session-only ValleyTrail stance: never saved. F5/F9 refuse while crouched, so every snapshot and restore
        // preflight still sees the standing capsule. Bottom and radius stay fixed; only the top comes down.
        internal const float CrouchHeight = 1.45f;
        private const float CrouchSpeed = 1.65f;
        internal const string HeadBlockedNotice = "Vướng phía trên, chưa đứng lên được.";
        private float standHeight;
        private Vector3 standCenter;
        private Func<float, float, bool> crouchWaterAt;
        private bool runHeldSinceStand;
        private readonly Collider[] headroomHits = new Collider[8];
        public bool IsCrouched { get; private set; }

        public event Action Respawned;

        public float CurrentSlopeDegrees { get; private set; }
        public float SignedTravelGrade { get; private set; }
        public float CurrentSpeed { get; private set; }

        private int controlledGroundStepFrame = -1;
        private Vector3 controlledGroundStepFrom;
        private Vector3 controlledGroundStepTo;

        // Observer only: give the route the exact endpoints of this frame's accepted on-foot Move.
        // A relocation, or a different current position after Move, cannot serve as a crossing.
        internal bool TryGetControlledGroundStep(out Vector3 from, out Vector3 to)
        {
            from = controlledGroundStepFrom;
            to = controlledGroundStepTo;
            return controlledGroundStepFrame == Time.frameCount && resetFrame != Time.frameCount
                && to.Equals(transform.position);
        }
        public float CurrentSlopeSpeedFactor { get; private set; } = 1f;
        public float CurrentWetRockSpeedFactor { get; private set; } = 1f;
        // Last moving input's local terrain-water sample, not a swimming or save state.
        public float CurrentTarnDepthMeters { get; private set; }
        public float CurrentTarnSpeedFactor { get; private set; } = 1f;
        public bool IsSurfaceSwimming => surfaceSwim != null && surfaceSwim.IsAfloat;
        public float SurfaceSwimWaterY => surfaceSwim != null ? surfaceSwim.WaterY : float.NaN;
        public float SurfaceSwimStroke01 => surfaceSwim != null ? surfaceSwim.Stroke01 : 0f;
        // Includes the last native compact move at a bank (or the open-mouth handoff), not a land sample.
        public bool IsSurfaceSwimMotorFrame => surfaceSwimMotorFrame == Time.frameCount;
        internal bool SurfaceSwimBlocksGroundActions => surfaceSwim != null
            && (surfaceSwim.OwnsMotor || IsSurfaceSwimMotorFrame || CanEnterSurfaceSwim());
        public string CurrentSurface { get; private set; } = "Đường mòn";
        public bool IsOffTrail { get; private set; }
        public float CurrentSurfaceExertion { get; private set; } = 1f;
        public MovementPace CurrentPace { get; private set; } = MovementPace.Idle;
        public bool SprintRearmRequired => sprintRearm.NeedsFreshCommand;
        internal bool PoleSupportsMovingEffort => !IsCrouched && trekkingPole != null && trekkingPole.SupportsMovingEffort;
        internal bool SprintRearmHintRequested => SprintRearmRequired && !IsCrouched && controls != null && controls.RunHeld
            && controls.Movement.sqrMagnitude > .001f;
        public bool IsGrounded { get; private set; }
        internal bool IsWetRockSkidding => wetRockFooting.IsSkidding;
        // This frame's own ground Move started supported (grounded, not airborne, as the previous frame left it), ended with
        // ground below, and had no wet-rock skid in it, including a skid's last frame (skid time spent this frame although
        // the footing state has already dropped). Standing still or walking normally both count. Reset, restore, swim and
        // paused frames have no such Move.
        private int stableGroundMoveFrame = -1;
        internal bool StableGroundMoveThisFrame => stableGroundMoveFrame == Time.frameCount;
        internal bool WetRockWarning => wetRockFooting.ShowWarning;
        internal bool RecentWetRockSkid => wetRockFooting.ShowFeedback;
        internal bool WetRockSlipCharged => slipFatigue == SlipFatigue.Charged;
        // Seconds since the controller last reported ground contact (0 while grounded). There is no jump or climb state:
        // a sustained value means the hiker is falling (stepped off a ledge, dropped from a height).
        public float AirborneSeconds { get; private set; }
        public Vector3 FacingForward
        {
            get
            {
                if ((orbitCamera == null || !orbitCamera.IsFirstPerson) && visual != null)
                {
                    Vector3 forward = visual.transform.forward;
                    forward.y = 0f;
                    if (forward.sqrMagnitude > 0.0001f)
                    {
                        return forward.normalized;
                    }
                }
                return orbitCamera != null ? orbitCamera.Heading * Vector3.forward : Vector3.forward;
            }
        }

        public void SetOrbitCamera(PrototypeOrbitCamera camera)
        {
            orbitCamera = camera;
        }

        public void SetVisual(PrototypeHikerVisual hiker)
        {
            visual = hiker;
        }

        public void SetControls(PrototypeControls input)
        {
            controls = input;
        }

        internal void SetTrekkingPole(ValleyTrekkingPole pole) => trekkingPole = pole;

        // ValleyTrail opt-in. Without a water predicate (every other course) crouch is never offered.
        internal void ConfigureCrouch(Func<float, float, bool> waterAt) => crouchWaterAt = waterAt;

        internal void SetFootfalls(ValleyTrailFootfalls voice) => footfalls = voice;

        internal void SetTarnWading(ValleyTarnWading source)
        {
            tarnWading = source;
            ClearTarnSample();
        }

        internal void EnableTarnSurfaceSwimPilot(ValleyTarnWading source) =>
            surfaceSwim = ValleyTarnSurfaceSwim.Create(source, controller);

        internal bool UnsafeSurfaceSwimSnapshot(Vector3 standingRoot) =>
            surfaceSwim != null && surfaceSwim.UnsafeSnapshot(standingRoot);

        private Vector3 CurrentSole => transform.position + Vector3.up * (controller.center.y - controller.height * .5f);

        private bool CanEnterSurfaceSwim()
        {
            if (swimEntryProbeFrame == Time.frameCount) return swimEntryPossible;
            swimEntryProbeFrame = Time.frameCount;
            swimEntryPossible = surfaceSwim != null && resetFrame != Time.frameCount
                && IsGrounded && AirborneSeconds <= 0f && !wetRockFooting.IsSkidding
                && (survival == null || !survival.IsResting) && surfaceSwim.CanEnter(CurrentSole);
            return swimEntryPossible;
        }

        private bool RunSurfaceSwimMotor(Vector3 input, float dt)
        {
            if (surfaceSwim == null) return false;
            bool alreadyOwnedMotor = surfaceSwim.OwnsMotor;
            if (!alreadyOwnedMotor)
            {
                if (!(dt > 0f) || !CanEnterSurfaceSwim() || !surfaceSwim.TryBegin(CurrentSole)) return false;
                if (IsCrouched)
                {
                    IsCrouched = false; // the motor just took ownership of the compact capsule
                    visual?.SetCrouchPose(false);
                    orbitCamera?.SetCrouchEye(false);
                }
                survival?.StopResting();
                survival?.CancelCreekFilter();
                survival?.CancelTrailRation();
                survival?.CancelCampMeal();
                trekkingPole?.ClearUse();
                footfalls?.Stop();
                ClearWetRockContact();
                ClearTarnSample();
                CurrentSlopeDegrees = SignedTravelGrade = 0f;
                CurrentSlopeSpeedFactor = CurrentSurfaceExertion = 1f;
                verticalVelocity = 0f;
            }

            surfaceSwimMotorFrame = Time.frameCount;
            Vector3 moved = surfaceSwim.Step(input, dt, out bool settledOnLand, out float paddledMetres);
            // TryBegin marks the hiker afloat before Step. The first Move is the handoff, even with input.
            float timeScale = Time.timeScale;
            if (alreadyOwnedMotor && paddledMetres > 0f && resetFrame != Time.frameCount
                && timeScale > 0f && float.IsFinite(timeScale))
                survival?.ApplySwimDistance(paddledMetres);
            CurrentSpeed = dt > .0001f ? new Vector2(moved.x, moved.z).magnitude / dt : 0f;
            // Even if the compact body brushed the bank, only the next *standing* stock Move may publish
            // ground motion; the float/egress itself never counts as accepted land.
            IsGrounded = false;
            AirborneSeconds = settledOnLand || surfaceSwim.IsAfloat ? 0f : AirborneSeconds + dt;
            CurrentPace = surfaceSwim.IsAfloat ? MovementPace.Swimming : MovementPace.Idle;
            CurrentSurface = surfaceSwim.IsAfloat ? "Mặt hồ" : "Địa hình";
            IsOffTrail = false;
            if (settledOnLand)
            {
                verticalVelocity = 0f;
                // Never turn a Shift held through water directly into a post-egress sprint.
                runHeldSinceStand = controls != null && controls.PhysicalRunHeld;
            }
            if (visual != null)
            {
                if (survival != null) visual.SetExertion(survival.Fatigue / 100f, survival.Stamina / 100f, false, false);
                visual.SetPoleGripPose(false, dt);
                visual.ApplyMotion(moved, false, dt, 0f);
            }
            return true;
        }

        private void ResetSurfaceSwim()
        {
            surfaceSwim?.CancelAndRestoreShape();
            swimEntryProbeFrame = surfaceSwimMotorFrame = -1;
            swimEntryPossible = false;
        }

        private void ClearTarnSample()
        {
            CurrentTarnDepthMeters = 0f;
            CurrentTarnSpeedFactor = 1f;
        }

        public void SetSurvival(PrototypeSurvival survivalSystem)
        {
            survival = survivalSystem;
        }

        public void ConfigureTrekkingMode(bool enabled, Func<Vector3, SurfaceInfo> sampler = null)
        {
            trekkingPhysicsEnabled = enabled;
            surfaceSampler = sampler;
        }

        // Optional ValleyTrail-only input. Ordinary courses and their four-field SurfaceInfo keep their own defaults.
        internal void ConfigureWetRock(TerrainCollider terrain, Func<Vector3, bool> sampleAuthoredRock,
            Func<double> sampleExposedRainIntensity, ValleyWetRockScrape audioVoice = null)
        {
            wetRockTerrain = terrain;
            authoredRockAtContact = sampleAuthoredRock;
            exposedRainIntensity = sampleExposedRainIntensity;
            ClearWetRockContact();
            scrapeVoice = audioVoice;
        }

        private void ClearWetRockContact()
        {
            scrapePending = false;
            slipFatigue = SlipFatigue.None;
            if (scrapeVoice != null) scrapeVoice.Stop();
            terrainContactThisMove = false;
            supportedByWetRockTerrain = false;
            wetRockFooting.Reset();
            CurrentWetRockSpeedFactor = 1f;
            if (CurrentSurface == RainRockLabel) CurrentSurface = "Đường mòn";
        }

        // Read-only: whether the configured ValleyTrail wet-rock predicate (the one the slowdown uses) covers this terrain XZ.
        // False when no authored rock is configured. Not used for movement.
        internal bool IsAuthoredWetRockAt(Vector3 terrainPoint) =>
            wetRockTerrain != null && authoredRockAtContact != null && authoredRockAtContact(terrainPoint);

        // CharacterController reports actual contacts during the existing Move call. Also require Below and
        // the existing downward ground sample; a separate floor mesh or a terrain side contact isn't enough.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (surfaceSwim != null && surfaceSwim.OwnsMotor)
            {
                surfaceSwim.ObserveContact(hit);
                return;
            }
            if (wetRockTerrain != null && hit.collider == wetRockTerrain && hit.normal.y > 0f)
                terrainContactThisMove = true;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
            standHeight = controller.height;
            standCenter = controller.center;
        }

        // Input owner calls this only for a fresh, unmodified, unclaimed Z with no movement keys held.
        // Each call is one edge: nothing is queued or retried on a later frame.
        internal void TryToggleCrouch()
        {
            if (!IsCrouched)
            {
                if (CanStartCrouch()) SetCrouchShape(true);
                return;
            }
            if (!controller.enabled || resetFrame == Time.frameCount || !IsGrounded || AirborneSeconds > 0f
                || CurrentSpeed > .15f) return;
            if (!HasStandingHeadroom())
            {
                survival?.ShowHudNotice(HeadBlockedNotice);
                return;
            }
            SetCrouchShape(false);
            // A Shift still held from before (or during) the crouch never turns into a sprint on exit.
            runHeldSinceStand = controls != null && controls.PhysicalRunHeld;
        }

        private bool CrouchShapeSupported =>
            controller != null && Mathf.Abs(standHeight - 2f) < .01f && Mathf.Abs(controller.radius - .5f) < .01f
            && Mathf.Abs(standCenter.x) < .001f && Mathf.Abs(standCenter.y - 1f) < .01f && Mathf.Abs(standCenter.z) < .001f
            && controller.stepOffset < CrouchHeight - 2f * controller.radius
            && (transform.lossyScale - Vector3.one).sqrMagnitude < 1e-6f;

        private bool CanStartCrouch()
        {
            if (!trekkingPhysicsEnabled || crouchWaterAt == null || visual == null || !visual.SupportsCrouchPose
                || survival == null || survival.IsResting || survival.IsFilteringCreekWater || !CrouchShapeSupported
                || !controller.enabled || resetFrame == Time.frameCount || !controller.isGrounded || !IsGrounded
                || AirborneSeconds > 0f || CurrentSpeed > .15f || wetRockFooting.IsSkidding) return false;
            Vector3 p = transform.position;
            if (crouchWaterAt(p.x, p.z)) return false;
            Vector3 sole = p + Vector3.up * (controller.center.y - controller.height * .5f);
            return tarnWading == null || !tarnWading.TrySampleDepth(sole, out _);
        }

        private Vector3 CrouchCenter => standCenter - Vector3.up * ((standHeight - CrouchHeight) * .5f);

        private void SetCrouchShape(bool crouch)
        {
            IsCrouched = crouch;
            controller.height = crouch ? CrouchHeight : standHeight;
            controller.center = crouch ? CrouchCenter : standCenter;
            visual.SetCrouchPose(crouch);
            if (orbitCamera != null) orbitCamera.SetCrouchEye(crouch);
        }

        // Only while the controller is disabled at a known stand point (R spawn, F9 restore). No query, no notice.
        private void ClearCrouchWhileDisabled()
        {
            runHeldSinceStand = false;
            if (!IsCrouched) return;
            IsCrouched = false;
            controller.height = standHeight;
            controller.center = standCenter;
            if (visual != null) visual.SetCrouchPose(false);
            if (orbitCamera != null) orbitCamera.SetCrouchEye(false);
        }

        // The upper extension the standing capsule would add: a sphere of the full radius swept from the crouched top
        // sphere to the standing top sphere plus skin. Every layer this controller collides with counts; the hiker's
        // own colliders and triggers do not. A full buffer is treated as blocked.
        private bool HasStandingHeadroom()
        {
            float r = controller.radius;
            Vector3 p = transform.position;
            Vector3 low = p + CrouchCenter + Vector3.up * (CrouchHeight * .5f - r);
            Vector3 high = p + standCenter + Vector3.up * (standHeight * .5f - r + controller.skinWidth);
            int layer = gameObject.layer, mask = 0;
            for (int i = 0; i < 32; i++)
                if (!Physics.GetIgnoreLayerCollision(layer, i)) mask |= 1 << i;
            int count = Physics.OverlapCapsuleNonAlloc(low, high, r, headroomHits, mask, QueryTriggerInteraction.Ignore);
            if (count >= headroomHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = headroomHits[i];
                if (hit == null || hit.isTrigger || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        private void Update()
        {
            if (resetFrame == Time.frameCount)
            {
                return;
            }
            if (transform.position.y < -12f)
            {
                ResetPosition();
                return;
            }

            Vector2 input = controls != null ? controls.Movement : Vector2.zero;
            bool hasMoveInput = input.sqrMagnitude > 0.001f;
            float deltaTime = Time.deltaTime;

            if (survival != null && survival.IsResting && hasMoveInput)
            {
                survival.StopResting();
            }

            Quaternion heading = orbitCamera != null ? orbitCamera.Heading : Quaternion.identity;
            Vector3 desiredDir = heading * new Vector3(input.x, 0f, input.y);

            if (RunSurfaceSwimMotor(desiredDir, deltaTime)) return;

            float targetSpeed = walkSpeed;
            float surfaceSpeedFactor = 1f;
            float slopeSpeedFactor = 1f;
            float survivalSpeedFactor = survival != null ? survival.MovementSpeedMultiplier : 1f;
            float effectiveGroundStick = groundStickSpeed;
            CurrentWetRockSpeedFactor = 1f;
            float skidSeconds = 0f;
            Vector3 groundNormal = Vector3.up;

            if (trekkingPhysicsEnabled)
            {
                UpdateTerrainAndSurface(desiredDir, hasMoveInput, out slopeSpeedFactor, out surfaceSpeedFactor,
                    out groundNormal, out double rockExposure);
                CurrentSlopeSpeedFactor = slopeSpeedFactor;

                if (runHeldSinceStand && (controls == null || !controls.PhysicalRunHeld)) runHeldSinceStand = false;
                bool runCommand = controls != null && controls.RunHeld && !IsCrouched && !runHeldSinceStand;
                if (survival != null)
                    sprintRearm.Observe(survival.Stamina, deltaTime,
                        hasMoveInput && !survival.IsResting && runCommand && controls.FreshRunPress);

                if (survival != null && survival.IsResting)
                {
                    CurrentPace = MovementPace.Resting;
                    targetSpeed = 0f;
                }
                else if (!hasMoveInput)
                {
                    CurrentPace = MovementPace.Idle;
                    targetSpeed = 0f;
                }
                else if (IsCrouched)
                {
                    // Existing slow pace label for effort/HUD; its own speed. No run, pole plant or Ctrl stacking.
                    CurrentPace = MovementPace.SlowWalk;
                    targetSpeed = CrouchSpeed;
                }
                else if (runCommand && (survival == null || survival.CanRun))
                {
                    CurrentPace = MovementPace.Run;
                    targetSpeed = runSpeed;
                }
                else if (controls != null && controls.SlowWalkHeld)
                {
                    CurrentPace = MovementPace.SlowWalk;
                    targetSpeed = slowWalkSpeed;
                }
                else
                {
                    CurrentPace = MovementPace.Walk;
                    targetSpeed = walkSpeed;
                }

                float finalHorizontalSpeed = targetSpeed * slopeSpeedFactor * surfaceSpeedFactor * survivalSpeedFactor;
                if (CurrentSlopeDegrees > 4f && SignedTravelGrade < 0f)
                {
                    float dropRate = finalHorizontalSpeed * Mathf.Tan(CurrentSlopeDegrees * Mathf.Deg2Rad);
                    effectiveGroundStick = Mathf.Max(groundStickSpeed, dropRate + 1.2f);
                }
                // Reduce only the horizontal input; keep the existing dry estimate for ground snapping.
                targetSpeed = finalHorizontalSpeed * CurrentWetRockSpeedFactor;

                // No stumble on an unseen cue, or as an extra punishment for the safe response (slow/stop/turn).
                bool footingHazard = WetRockFooting.HasHazard(rockExposure, CurrentSlopeDegrees)
                    && !PrototypeHud.NormalHudSuppressed
                    && (survival == null || (!survival.IsResting && survival.CanShowWetRockCue));
                bool runningDownhill = CurrentPace == MovementPace.Run
                    && WetRockFooting.IsDownhill(SignedTravelGrade);
                bool wasSkidding = wetRockFooting.IsSkidding;
                skidSeconds = wetRockFooting.Advance(deltaTime, footingHazard, runningDownhill,
                    controls != null && controls.RunHeld);
                if (!wasSkidding && wetRockFooting.IsSkidding)
                {
                    scrapePending = true;
                    slipFatigue = SlipFatigue.Pending;
                }
            }
            else
            {
                wetRockFooting.DropContact();
                CurrentSlopeDegrees = 0f;
                SignedTravelGrade = 0f;
                CurrentSlopeSpeedFactor = 1f;
                CurrentSurface = "Đường thử";
                IsOffTrail = false;
                CurrentSurfaceExertion = 1f;
                CurrentPace = hasMoveInput ? MovementPace.Walk : MovementPace.Idle;
            }

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -effectiveGroundStick;
            }

            verticalVelocity += Physics.gravity.y * deltaTime;
            ClearTarnSample();
            if (tarnWading != null && hasMoveInput && controller.isGrounded && skidSeconds <= 0f
                && !wetRockFooting.IsSkidding && (survival == null || !survival.IsResting))
            {
                Vector3 sole = transform.position + Vector3.up * (controller.center.y - controller.height * .5f);
                if (tarnWading.TrySampleDepth(sole, out float depth))
                {
                    CurrentTarnDepthMeters = depth;
                    CurrentTarnSpeedFactor = ValleyTarnWading.SpeedFactor(depth);
                    targetSpeed *= CurrentTarnSpeedFactor;
                }
            }
            Vector3 velocity = desiredDir * targetSpeed;
            if (skidSeconds > 0f)
            {
                // The normal's XZ points downhill. Blend only the fraction of this Move spent skidding.
                Vector3 downhill = new Vector3(groundNormal.x, 0f, groundNormal.z).normalized;
                WetRockFooting.HorizontalBlend(velocity.magnitude, skidSeconds / deltaTime,
                    out float inputWeight, out float downhillSpeed);
                velocity = inputWeight * velocity + downhillSpeed * downhill;
            }
            Vector3 intendedFlatVelocity = new(velocity.x, 0f, velocity.z); // the controlled request, before gravity
            velocity.y = verticalVelocity;

            bool groundedBeforeMove = IsGrounded && AirborneSeconds == 0f;
            Vector3 previousPosition = transform.position;
            terrainContactThisMove = false;
            CollisionFlags collisions = controller.Move(velocity * deltaTime);
            bool grounded = (collisions & CollisionFlags.Below) != 0;
            supportedByWetRockTerrain = grounded && terrainContactThisMove;
            bool skiddingThisMove = skidSeconds > 0f || wetRockFooting.IsSkidding;
            if (groundedBeforeMove && grounded && !skiddingThisMove && deltaTime > 0f) stableGroundMoveFrame = Time.frameCount;
            if (skiddingThisMove) footfalls?.Stop(); // cancel the preceding regular step before the skid voice plays
            ConfirmScrapeAfterMove(skidSeconds);
            if (!supportedByWetRockTerrain)
            {
                wetRockFooting.DropContact();
                CurrentWetRockSpeedFactor = 1f;
            }
            if (CurrentWetRockSpeedFactor < 1f) CurrentSurface = RainRockLabel; // The existing C terrain readout.
            IsGrounded = grounded;
            AirborneSeconds = grounded ? 0f : AirborneSeconds + deltaTime;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -effectiveGroundStick;
            }

            Vector3 actualDisplacement = transform.position - previousPosition;
            Vector3 flatDisplacement = new(actualDisplacement.x, 0f, actualDisplacement.z);
            CurrentSpeed = deltaTime > 0.0001f ? flatDisplacement.magnitude / deltaTime : 0f;
            ConfirmSlipFatigueAfterMove(skidSeconds, grounded, flatDisplacement, groundNormal, deltaTime);

            // Trail energy: only this frame's own Move, grounded before and after (no landing/airborne), no skid,
            // not seated. Reset/restore frames return above, so no R/F9/reposition delta ever reaches here.
            if (survival != null && survival.TrailEnergyEnabled && trekkingPhysicsEnabled && hasMoveInput
                && groundedBeforeMove && grounded && !skiddingThisMove && !survival.IsResting)
            {
                float metres = AcceptedTrailMetres(flatDisplacement, intendedFlatVelocity,
                    (collisions & CollisionFlags.Sides) != 0, deltaTime);
                if (metres > 0f)
                {
                    controlledGroundStepFrame = Time.frameCount;
                    controlledGroundStepFrom = previousPosition;
                    controlledGroundStepTo = transform.position;
                    survival.ApplyTrailDistance(metres);
                }
            }

            if (visual != null)
            {
                if (survival != null)
                {
                    visual.SetExertion(survival.Fatigue / 100f, survival.Stamina / 100f, survival.IsResting,
                        survival.CurrentPlaceCue == PrototypeSurvival.PlaceCue.Tent);
                }
                bool poleReady = false;
                if (trekkingPole != null)
                {
                    if (IsCrouched) trekkingPole.ClearUse(); // same as the stock not-live branch of PrepareUse
                    else poleReady = trekkingPole.PrepareUse(flatDisplacement.magnitude, deltaTime);
                }
                visual.SetPoleGripPose(poleReady, deltaTime);
                visual.ApplyMotion(actualDisplacement, grounded, deltaTime, SignedTravelGrade);
                if (footfalls != null && visual.FootfallDue && grounded && hasMoveInput && !skiddingThisMove
                    && (survival == null || !survival.IsResting) && (scrapeVoice == null || !scrapeVoice.IsPlaying))
                {
                    Vector3 sole = transform.position + Vector3.up * (controller.center.y - controller.height * .5f);
                    footfalls.Confirm(sole);
                }
                if (poleReady) trekkingPole.FollowGrip(actualDisplacement, deltaTime);
            }
        }

        private void ConfirmScrapeAfterMove(float skidSeconds)
        {
            if (!scrapePending) return;
            if (!supportedByWetRockTerrain || !wetRockFooting.IsSkidding)
            {
                scrapePending = false; // never delay the sound until some later terrain contact
                return;
            }
            // At the exact threshold the first Advance can have no moving skid remainder. Wait for the first
            // actual skid displacement within this same episode, not for each frame of the existing effect.
            if (skidSeconds <= 0f) return;
            scrapePending = false;
            if (scrapeVoice == null) return;
            if (TrySoleOnAuthoredWetRock(out Vector3 contact)) scrapeVoice.Confirm(contact);
        }

        // The controller hit and Below flag alone cannot distinguish a terrain side touch from a deck.
        // Only the true current floor immediately below the sole counts: the wet-rock TerrainCollider, walkable, authored rock.
        private bool TrySoleOnAuthoredWetRock(out Vector3 contact)
        {
            Vector3 sole = transform.position + Vector3.up * (controller.center.y - controller.height * .5f);
            if (Physics.Raycast(sole + Vector3.up * .40f, Vector3.down, out RaycastHit hit, .70f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider == wetRockTerrain && hit.normal.y >= .7071f && IsAuthoredWetRockAt(hit.point))
            {
                contact = hit.point;
                return true;
            }
            contact = default;
            return false;
        }

        // Same episode and first-moving-frame rule as the scrape, but independent of any audio. Decided once: a frame
        // that fails the physical proof spends the episode's chance, so a later mid-episode frame never charges.
        private void ConfirmSlipFatigueAfterMove(float skidSeconds, bool grounded, Vector3 flatDisplacement,
            Vector3 groundNormal, float dt)
        {
            if (!grounded) { slipFatigue = SlipFatigue.None; return; } // airborne cut
            if (slipFatigue != SlipFatigue.Pending) return;
            if (!supportedByWetRockTerrain || !wetRockFooting.IsSkidding) { slipFatigue = SlipFatigue.None; return; }
            if (skidSeconds <= 0f) return; // exact-threshold onset: wait for this episode's first moving skid frame
            slipFatigue = SlipFatigue.None;
            if (survival == null || IsCrouched || !(dt > 0f) || !float.IsFinite(dt)) return;
            if (!(DownhillTravel(flatDisplacement, groundNormal) >= SideScrapeMinSpeed * dt)) return;
            if (!TrySoleOnAuthoredWetRock(out _)) return;
            slipFatigue = SlipFatigue.Charged;
            survival.ApplyWetRockSlipFatigue();
        }

        // Actual flat displacement along the skid's downhill (the ground normal's XZ). Pure; flat/NaN give 0.
        internal static float DownhillTravel(Vector3 flatDisplacement, Vector3 groundNormal)
        {
            float len = Mathf.Sqrt(groundNormal.x * groundNormal.x + groundNormal.z * groundNormal.z);
            if (!(len > .0001f) || !float.IsFinite(len)) return 0f;
            float along = (flatDisplacement.x * groundNormal.x + flatDisplacement.z * groundNormal.z) / len;
            return float.IsFinite(along) ? along : 0f;
        }

        private void UpdateTerrainAndSurface(
            Vector3 desiredDir,
            bool hasMoveInput,
            out float slopeSpeedFactor,
            out float surfaceSpeedFactor,
            out Vector3 groundNormal,
            out double rockExposure)
        {
            groundNormal = Vector3.up;
            rockExposure = 0d;
            Vector3 origin = transform.position + Vector3.up * 0.65f;
            if (Physics.SphereCast(origin, 0.32f, Vector3.down, out RaycastHit hit, 1.35f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                groundNormal = hit.normal.normalized;
                if (supportedByWetRockTerrain && controller.isGrounded && wetRockTerrain != null
                    && hit.collider == wetRockTerrain && authoredRockAtContact != null && exposedRainIntensity != null)
                {
                    double rain = exposedRainIntensity();
                    if (rain > 0d && rain <= 1d && authoredRockAtContact(hit.point))
                    {
                        rockExposure = rain;
                        CurrentWetRockSpeedFactor = RainRockSpeedFactor(rain);
                    }
                }
            }

            CurrentSlopeDegrees = Vector3.Angle(Vector3.up, groundNormal);
            if (hasMoveInput && desiredDir.sqrMagnitude > 0.0001f)
            {
                Vector3 horizontalDir = new Vector3(desiredDir.x, 0f, desiredDir.z).normalized;
                // Uphill direction points opposite the horizontal projection of the ground normal.
                Vector3 uphillHoriz = new(-groundNormal.x, 0f, -groundNormal.z);
                float uphillMag = uphillHoriz.magnitude;
                if (uphillMag > 0.001f)
                {
                    float alignment = Vector3.Dot(horizontalDir, uphillHoriz / uphillMag);
                    SignedTravelGrade = alignment * Mathf.Sin(CurrentSlopeDegrees * Mathf.Deg2Rad);
                }
                else
                {
                    SignedTravelGrade = 0f;
                }
            }
            else
            {
                SignedTravelGrade = 0f;
            }

            if (SignedTravelGrade > 0.02f)
            {
                // Noticeably slows steep climbs (~22 deg -> ~0.64x) while gentle (~11 deg -> ~0.85x) stays brisk.
                float uphillDegrees = Mathf.Asin(Mathf.Clamp01(SignedTravelGrade)) * Mathf.Rad2Deg;
                slopeSpeedFactor = Mathf.Clamp(1f - uphillDegrees * 0.0165f, 0.45f, 1f);
            }
            else if (SignedTravelGrade < -0.02f)
            {
                float downhillDegrees = Mathf.Asin(Mathf.Clamp01(-SignedTravelGrade)) * Mathf.Rad2Deg;
                slopeSpeedFactor = downhillDegrees > 14f
                    ? Mathf.Clamp(1f - (downhillDegrees - 14f) * 0.012f, 0.82f, 1f)
                    : 1f;
            }
            else
            {
                slopeSpeedFactor = 1f;
            }

            if (surfaceSampler != null)
            {
                SurfaceInfo surface = surfaceSampler(transform.position);
                CurrentSurface = surface.Label;
                surfaceSpeedFactor = surface.SpeedMultiplier;
                CurrentSurfaceExertion = surface.ExertionMultiplier;
                IsOffTrail = surface.IsOffTrail;
            }
            else
            {
                CurrentSurface = "Địa hình";
                surfaceSpeedFactor = 1f;
                CurrentSurfaceExertion = 1f;
                IsOffTrail = false;
            }
        }

        // Below this projected speed a side contact is treated as wall scrape/creep, not travel.
        internal const float SideScrapeMinSpeed = .15f;

        // Actual world displacement projected onto the controlled direction, clamped to intended speed x dt.
        // Pure and allocation-free: backward, sideways-only, NaN and zero-request moves give 0.
        internal static float AcceptedTrailMetres(Vector3 flatDisplacement, Vector3 intendedFlatVelocity,
            bool sideContact, float dt)
        {
            if (!(dt > 0f) || !float.IsFinite(dt)) return 0f;
            float intendedSpeed = Mathf.Sqrt(intendedFlatVelocity.x * intendedFlatVelocity.x
                + intendedFlatVelocity.z * intendedFlatVelocity.z);
            if (!(intendedSpeed > .0001f) || !float.IsFinite(intendedSpeed)) return 0f;
            float along = (flatDisplacement.x * intendedFlatVelocity.x + flatDisplacement.z * intendedFlatVelocity.z)
                / intendedSpeed;
            if (!(along > 0f) || !float.IsFinite(along)) return 0f;
            along = Mathf.Min(along, intendedSpeed * dt);
            if (sideContact && along < SideScrapeMinSpeed * dt)
                return 0f;
            return along;
        }

        // Rain intensity, not how wet the hiker's clothes are. Unknown data has no gameplay effect.
        internal static float RainRockSpeedFactor(double exposedRainIntensity01) =>
            exposedRainIntensity01 > 0d && exposedRainIntensity01 <= 1d
                ? 1f - (1f - PeakRainRockSpeedFactor) * (float)exposedRainIntensity01
                : 1f;

        internal float VisualYaw => (visual != null ? visual.transform : transform).eulerAngles.y;

        // Only called after the restore coordinator has found a clear standing position. Do not raise Respawned.
        private void OnDisable()
        {
            footfalls?.Stop();
            ClearTarnSample();
        }

        internal void ApplyRestoredPose(Vector3 position, float yaw)
        {
            ClearTarnSample();
            footfalls?.Stop();
            // F9 restores the body after moving the walker; seed from that validated stamina on the next real tick.
            sprintRearm.AfterReposition(controls != null && controls.PhysicalRunHeld);
            trekkingPole?.ClearUse(); // kit preference is session-local, never carry a physical tip across a relocation
            ClearWetRockContact();
            resetFrame = Time.frameCount;
            controller.enabled = false;
            ClearCrouchWhileDisabled(); // unreachable while F5/F9 refuse a crouched hiker; kept as a guard
            ResetSurfaceSwim();
            transform.position = position;
            verticalVelocity = 0f;
            CurrentSpeed = 0f;
            CurrentSlopeDegrees = 0f;
            SignedTravelGrade = 0f;
            CurrentPace = MovementPace.Idle;
            IsGrounded = true;
            AirborneSeconds = 0f;
            controller.enabled = true;
            if (visual != null)
            {
                visual.ResetPose();
                visual.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        public void ResetPosition()
        {
            ClearTarnSample();
            footfalls?.Stop();
            sprintRearm.AfterReposition(controls != null && controls.PhysicalRunHeld);
            trekkingPole?.ClearUse(); // kit preference is session-local, never carry a physical tip across a relocation
            ClearWetRockContact();
            resetFrame = Time.frameCount;
            controller.enabled = false;
            ClearCrouchWhileDisabled();
            ResetSurfaceSwim();
            transform.position = spawnPosition;
            verticalVelocity = 0f;
            CurrentSpeed = 0f;
            CurrentSlopeDegrees = 0f;
            SignedTravelGrade = 0f;
            CurrentPace = MovementPace.Idle;
            AirborneSeconds = 0f;
            controller.enabled = true;
            if (visual != null)
            {
                visual.ResetPose();
            }
            if (orbitCamera != null)
            {
                orbitCamera.Recenter();
            }
            Respawned?.Invoke();
        }
    }

    // A transient input latch, not a second stamina model and never part of an expedition save.
    internal struct SprintRearm
    {
        internal const float Stop = 12f;
        internal const float Restart = 25f;
        private bool readRestoredStamina;
        internal bool NeedsFreshCommand { get; private set; }

        internal void AfterReposition(bool physicalShiftHeld)
        {
            readRestoredStamina = true;
            NeedsFreshCommand = physicalShiftHeld;
        }

        internal void Observe(float stamina, float dt, bool freshRunningCommand)
        {
            if (!(dt > 0f) || !float.IsFinite(dt)) return;
            if (readRestoredStamina)
            {
                readRestoredStamina = false;
                if (!(stamina >= Restart)) NeedsFreshCommand = true;
            }

            if (!float.IsFinite(stamina) || stamina <= Stop) NeedsFreshCommand = true;
            else if (NeedsFreshCommand && stamina >= Restart && freshRunningCommand) NeedsFreshCommand = false;
        }
    }

    // Frame-local movement assist only; never part of inventory, body condition or the trip snapshot.
    // Kept free of Unity state so the timing and bounds can be qualified without injecting physics contacts.
    internal struct WetRockFooting
    {
        private const float WarningSeconds = .10f;
        private const float TriggerSeconds = .25f;
        private const float SkidSeconds = .26f;
        private const float RearmSeconds = .60f;
        private const float FeedbackSeconds = .65f;

        private float exposedSeconds, qualifyingSeconds, skidRemaining, safeSeconds, feedbackRemaining;
        private bool latched, needsRunRelease;

        internal bool IsSkidding { get; private set; }
        internal bool ShowWarning => exposedSeconds >= WarningSeconds;
        internal bool ShowFeedback => ShowWarning && feedbackRemaining > 0f;

        internal static bool HasHazard(double exposedRain, float slopeDegrees) =>
            exposedRain >= .65d && exposedRain <= 1d && slopeDegrees >= 12f && slopeDegrees < 90f;
        internal static bool IsDownhill(float signedGrade) => signedGrade >= -1f && signedGrade <= -.10f;

        internal void Reset()
        {
            this = default;
            // On R/F9, do not turn a still-held sprint into a pending skid. Ordinary movement is unchanged.
            needsRunRelease = true;
        }

        internal void DropContact()
        {
            exposedSeconds = qualifyingSeconds = skidRemaining = feedbackRemaining = 0f;
            IsSkidding = false;
        }

        internal float Advance(float dt, bool exposed, bool runningDownhill, bool runHeld)
        {
            IsSkidding = false;
            if (!exposed) DropContact();
            if (needsRunRelease && !runHeld) needsRunRelease = false;

            bool qualifies = exposed && runningDownhill && runHeld;
            if (!qualifies)
            {
                // The player can cancel on the same update, including the first stopped/slow/uphill frame.
                qualifyingSeconds = skidRemaining = 0f;
            }
            if (dt <= 0f || !float.IsFinite(dt)) return 0f;
            if (exposed)
            {
                exposedSeconds = Math.Min(WarningSeconds, exposedSeconds + dt);
                feedbackRemaining = Math.Max(0f, feedbackRemaining - dt);
            }
            if (!qualifies || needsRunRelease)
            {
                // Long enough to distinguish a real recovery from a one-frame contact/angle jitter.
                if (!qualifies && latched)
                {
                    safeSeconds += dt;
                    if (safeSeconds >= RearmSeconds) { latched = false; safeSeconds = 0f; }
                }
                return 0f;
            }

            safeSeconds = 0f;
            if (!latched)
            {
                float waiting = Math.Max(0f, TriggerSeconds - qualifyingSeconds);
                if (dt < waiting)
                {
                    qualifyingSeconds += dt;
                    return 0f;
                }
                dt -= waiting;
                qualifyingSeconds = 0f;
                latched = true;
                skidRemaining = SkidSeconds;
                feedbackRemaining = FeedbackSeconds;
            }

            float duringSkid = Math.Min(dt, skidRemaining);
            skidRemaining -= duringSkid;
            IsSkidding = duringSkid > 0f || skidRemaining > 0f;
            return duringSkid;
        }

        internal static void HorizontalBlend(float intendedSpeed, float fraction,
            out float inputWeight, out float downhillSpeed)
        {
            // At most .90 m/s * .26 s = .234 m requested downhill component; actual collision still wins.
            // The triangle bound (1-.32f*f+.26f*f) never boosts total speed even if input is exactly downhill.
            inputWeight = 1f - .32f * fraction;
            downhillSpeed = Math.Min(.90f, .26f * intendedSpeed) * fraction;
        }
    }
}
