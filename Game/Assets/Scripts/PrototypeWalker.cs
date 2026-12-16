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
            Run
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

        private Vector3 spawnPosition;
        private float verticalVelocity;
        private int resetFrame = -1;

        public event Action Respawned;

        public float CurrentSlopeDegrees { get; private set; }
        public float SignedTravelGrade { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float CurrentSlopeSpeedFactor { get; private set; } = 1f;
        public float CurrentWetRockSpeedFactor { get; private set; } = 1f;
        public string CurrentSurface { get; private set; } = "Đường mòn";
        public bool IsOffTrail { get; private set; }
        public float CurrentSurfaceExertion { get; private set; } = 1f;
        public MovementPace CurrentPace { get; private set; } = MovementPace.Idle;
        public bool IsGrounded { get; private set; }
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
            Func<double> sampleExposedRainIntensity)
        {
            wetRockTerrain = terrain;
            authoredRockAtContact = sampleAuthoredRock;
            exposedRainIntensity = sampleExposedRainIntensity;
            ClearWetRockContact();
        }

        private void ClearWetRockContact()
        {
            terrainContactThisMove = false;
            supportedByWetRockTerrain = false;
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
            if (wetRockTerrain != null && hit.collider == wetRockTerrain && hit.normal.y > 0f)
                terrainContactThisMove = true;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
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

            float targetSpeed = walkSpeed;
            float surfaceSpeedFactor = 1f;
            float slopeSpeedFactor = 1f;
            float survivalSpeedFactor = survival != null ? survival.MovementSpeedMultiplier : 1f;
            float effectiveGroundStick = groundStickSpeed;
            CurrentWetRockSpeedFactor = 1f;

            if (trekkingPhysicsEnabled)
            {
                UpdateTerrainAndSurface(desiredDir, hasMoveInput, out slopeSpeedFactor, out surfaceSpeedFactor);
                CurrentSlopeSpeedFactor = slopeSpeedFactor;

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
                else if (controls != null && controls.RunHeld && (survival == null || survival.CanRun))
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
            }
            else
            {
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
            Vector3 velocity = desiredDir * targetSpeed;
            velocity.y = verticalVelocity;

            Vector3 previousPosition = transform.position;
            terrainContactThisMove = false;
            CollisionFlags collisions = controller.Move(velocity * deltaTime);
            bool grounded = (collisions & CollisionFlags.Below) != 0;
            supportedByWetRockTerrain = grounded && terrainContactThisMove;
            if (!supportedByWetRockTerrain) CurrentWetRockSpeedFactor = 1f;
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

            if (visual != null)
            {
                if (survival != null)
                {
                    visual.SetExertion(survival.Fatigue / 100f, survival.Stamina / 100f, survival.IsResting);
                }
                visual.ApplyMotion(actualDisplacement, grounded, deltaTime, SignedTravelGrade);
            }
        }

        private void UpdateTerrainAndSurface(
            Vector3 desiredDir,
            bool hasMoveInput,
            out float slopeSpeedFactor,
            out float surfaceSpeedFactor)
        {
            Vector3 groundNormal = Vector3.up;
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
                        CurrentWetRockSpeedFactor = RainRockSpeedFactor(rain);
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

        // Rain intensity, not how wet the hiker's clothes are. Unknown data has no gameplay effect.
        internal static float RainRockSpeedFactor(double exposedRainIntensity01) =>
            exposedRainIntensity01 > 0d && exposedRainIntensity01 <= 1d
                ? 1f - (1f - PeakRainRockSpeedFactor) * (float)exposedRainIntensity01
                : 1f;

        internal float VisualYaw => (visual != null ? visual.transform : transform).eulerAngles.y;

        // Only called after the restore coordinator has found a clear standing position. Do not raise Respawned.
        internal void ApplyRestoredPose(Vector3 position, float yaw)
        {
            ClearWetRockContact();
            resetFrame = Time.frameCount;
            controller.enabled = false;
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
            ClearWetRockContact();
            resetFrame = Time.frameCount;
            controller.enabled = false;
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
}
