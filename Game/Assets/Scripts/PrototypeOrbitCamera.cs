using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-10)]
    public sealed class PrototypeOrbitCamera : MonoBehaviour
    {
        private const float DefaultPitch = 30f;
        private const float FirstPersonEyeHeight = 1.62f;
        private const float CrouchedEyeHeight = 1.27f;
        private const float EyeShiftSpeed = 3f; // ~0.12 s for the .35 m change; zero while paused
        private const float SurfaceEyeClearance = .215f;
        private const float SurfaceEyeBlendSpeed = 4.8f;
        private PrototypeWalker surfaceWalker;
        private float surfaceEyeBlend;
        private float recentWaterY;
        private Vector3 recentSwimTarget;
        private float eyeHeight = FirstPersonEyeHeight;
        private float eyeTarget = FirstPersonEyeHeight;
        private float orbitDistance = 9f;
        private float homePitch = DefaultPitch;
        // Right-mouse look gain. The stock 0.2 is the default (100%); GDD §26 p28 adds 70% (0.14) and 140% (0.28), chosen in the
        // U panel. Only this one mouse-delta scalar changes; clamps, FOV, lock and every other camera rule are untouched.
        private const float DefaultLookSensitivity = 0.2f;
        private float lookSensitivity = DefaultLookSensitivity;
        public float LookSensitivity => lookSensitivity;
        internal static float LookSensitivityGain(int percent) => percent == 70 ? .14f : percent == 140 ? .28f : DefaultLookSensitivity;
        internal void SetLookSensitivityPercent(int percent) => lookSensitivity = LookSensitivityGain(percent);
        // "Đảo trục Y": flips only the sign of the right-mouse vertical delta for pitch (1P and 3P alike). Off is the stock
        // sign. Changing it moves nothing by itself; only later mouse movement turns the other way. Yaw is untouched.
        private bool invertLookY;
        public bool InvertLookY => invertLookY;
        internal void SetInvertLookY(bool invert) => invertLookY = invert;

        // ValleyTrail alone configures this camera. Both perspectives (and a photo's exact framing)
        // use the chosen vertical angle; the wrist model has a fixed, calibrated face size at 54°.
        private Camera valleyCamera;
        private int traversalFov = HudPreferencesStore.DefaultFieldOfView;
        internal void SetTraversalFov(int degrees)
        {
            traversalFov = degrees;
            if (valleyCamera != null && !LookLocked) valleyCamera.fieldOfView = degrees;
        }

        internal void SetWristView(bool raised)
        {
            LookLocked = raised;
            if (valleyCamera != null)
                valleyCamera.fieldOfView = raised ? HudPreferencesStore.DefaultFieldOfView : traversalFov;
        }

        private const float ObstructionRadius = 0.2f;
        private const float ObstructionPadding = 0.05f;

        private Transform target;
        private Terrain terrain;
        private GameObject hikerVisualRoot;
        private bool smoothTerrainFollow;
        private float yaw;
        private float pitch = DefaultPitch;
        private float smoothedPivotY;
        private float currentDistance = 9f;
        private bool hasSmoothedState;

        public Quaternion Heading => Quaternion.Euler(0f, yaw, 0f);
        public bool IsFirstPerson { get; private set; }
        public float Yaw => yaw;
        public float Pitch => pitch;

        // While true, right-mouse look is ignored (e.g. the raised wrist GPS holds the view still). Movement is unaffected.
        public bool LookLocked { get; set; }

        // Puts back a view captured earlier (perspective, yaw, pitch) in one snap, as V does for perspective alone.
        public void RestoreView(bool firstPerson, float restoredYaw, float restoredPitch)
        {
            IsFirstPerson = firstPerson;
            yaw = Mathf.Repeat(restoredYaw, 360f);
            pitch = restoredPitch;
            ApplyVisualVisibility();
            SnapFollowState();
            FollowTarget(snap: true);
        }

        public void Initialize(Transform followTarget)
        {
            target = followTarget;
            surfaceWalker = target != null ? target.GetComponent<PrototypeWalker>() : null;
            surfaceEyeBlend = 0f;
            SnapFollowState();
            FollowTarget(snap: true);
        }

        public void ConfigureValleyCamera(GameObject visualRoot, bool enableSmoothing, Terrain ground = null)
        {
            hikerVisualRoot = visualRoot;
            terrain = ground;
            orbitDistance = 4.36f;
            homePitch = pitch = 1.5f;
            valleyCamera = GetComponent<Camera>();
            valleyCamera.fieldOfView = traversalFov;
            valleyCamera.nearClipPlane = 0.07f;
            valleyCamera.clearFlags = CameraClearFlags.Skybox;
            smoothTerrainFollow = enableSmoothing;
            SnapFollowState();
            ApplyVisualVisibility();
            FollowTarget(snap: true);
        }

        public void SetFirstPerson(bool firstPerson)
        {
            if (IsFirstPerson == firstPerson)
            {
                return;
            }
            IsFirstPerson = firstPerson;
            pitch = IsFirstPerson ? EyePitch() : homePitch;
            ApplyVisualVisibility();
            FollowTarget(snap: true);
        }

        // The walker owns the stance. Third person keeps its stock pivot; any snap (V, Recenter, RestoreView) lands at once.
        internal void SetCrouchEye(bool crouched) => eyeTarget = crouched ? CrouchedEyeHeight : FirstPersonEyeHeight;

        public void TogglePerspective()
        {
            SetFirstPerson(!IsFirstPerson);
        }

        public void Recenter()
        {
            yaw = 0f;
            pitch = IsFirstPerson ? EyePitch() : homePitch;
            SnapFollowState();
            FollowTarget(snap: true);
        }

        // Align the initial view with the path. Subsequent mouse input remains unrestricted.
        private float EyePitch()
        {
            if (TrySurfaceWater(out _) || terrain == null || target == null) return 4f;
            const float lookAhead = 3f;
            Vector3 ahead = target.position + Heading * Vector3.forward * lookAhead;
            float rise = terrain.SampleHeight(ahead) - terrain.SampleHeight(target.position);
            float incline = Mathf.Atan2(rise, lookAhead) * Mathf.Rad2Deg;
            return 4f - Mathf.Clamp(incline, -22f, 22f);
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (LookLocked || mouse == null || !mouse.rightButton.isPressed)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            float minPitch = IsFirstPerson ? -60f : (smoothTerrainFollow ? -8f : 10f);
            const float maxPitch = 65f;
            pitch = Mathf.Clamp(invertLookY ? pitch + delta.y : pitch - delta.y, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            FollowTarget(snap: false);
        }

        private void SnapFollowState()
        {
            if (target != null)
            {
                smoothedPivotY = target.position.y + 1.2f;
                hasSmoothedState = true;
            }
            currentDistance = orbitDistance;
        }

        private void ApplyVisualVisibility()
        {
            if (hikerVisualRoot != null)
            {
                hikerVisualRoot.SetActive(!IsFirstPerson);
            }
        }

        private bool TrySurfaceWater(out float waterY)
        {
            waterY = surfaceWalker != null && surfaceWalker.IsSurfaceSwimming
                ? surfaceWalker.SurfaceSwimWaterY : float.NaN;
            return float.IsFinite(waterY);
        }

        private void UpdateSurfaceEyeBlend(bool active, float waterY, bool snap)
        {
            // Only the previously wet camera gets a short exit handoff. Ordinary land, new
            // scenes, explicit snap/restore or any positional jump are exactly stock.
            float dt = Time.deltaTime;
            if (!(dt > 0f) || !float.IsFinite(dt)) dt = 0f;
            if (active)
            {
                recentWaterY = waterY;
                recentSwimTarget = target.position;
                surfaceEyeBlend = snap ? 1f : Mathf.MoveTowards(surfaceEyeBlend, 1f, dt * SurfaceEyeBlendSpeed);
            }
            else if (surfaceEyeBlend > 0f)
            {
                surfaceEyeBlend = snap || (target.position - recentSwimTarget).sqrMagnitude > 1.45f * 1.45f
                    ? 0f : Mathf.MoveTowards(surfaceEyeBlend, 0f, dt * SurfaceEyeBlendSpeed);
                recentSwimTarget = target.position;
            }
        }

        private void FollowTarget(bool snap)
        {
            if (target == null)
            {
                return;
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            bool inSurfaceSwim = TrySurfaceWater(out float waterY);
            UpdateSurfaceEyeBlend(inSurfaceSwim, waterY, snap);
            if (IsFirstPerson)
            {
                if (eyeHeight != eyeTarget)
                    eyeHeight = snap ? eyeTarget : Mathf.MoveTowards(eyeHeight, eyeTarget, EyeShiftSpeed * Time.deltaTime);
                Vector3 eyePosition = target.position + Vector3.up * eyeHeight;
                if (surfaceEyeBlend > 0f)
                    eyePosition.y = Mathf.Lerp(eyePosition.y, recentWaterY + SurfaceEyeClearance,
                        Mathf.SmoothStep(0f, 1f, surfaceEyeBlend));
                if (inSurfaceSwim) eyePosition.y = Mathf.Max(eyePosition.y, waterY + SurfaceEyeClearance);
                transform.SetPositionAndRotation(eyePosition, rotation);
                return;
            }

            float desiredPivotY = target.position.y + 1.2f;
            if (snap || !smoothTerrainFollow || !hasSmoothedState)
            {
                smoothedPivotY = desiredPivotY;
                hasSmoothedState = true;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
                smoothedPivotY = Mathf.Lerp(smoothedPivotY, desiredPivotY, blend);
            }

            Vector3 pivot = new(target.position.x, smoothedPivotY, target.position.z);
            if (smoothTerrainFollow)
            {
                pivot += Heading * Vector3.right * 0.56f + Vector3.up * 0.08f;
            }
            Vector3 backwards = rotation * Vector3.back;
            // A negative third-person look angle can pull a full orbit beneath the lake.
            // Keep the same cast path and collision logic; only lift the water-optical pivot.
            if (inSurfaceSwim)
                pivot.y = Mathf.Max(pivot.y, waterY + .15f - Mathf.Min(0f, backwards.y) * orbitDistance);
            float targetDistance = orbitDistance;
            if (Physics.SphereCast(pivot, ObstructionRadius, backwards, out RaycastHit hit,
                    orbitDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                targetDistance = Mathf.Max(0.4f, hit.distance - ObstructionPadding);
            }

            if (snap || !smoothTerrainFollow || targetDistance < currentDistance)
            {
                currentDistance = targetDistance;
            }
            else
            {
                float recoverBlend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                currentDistance = Mathf.Lerp(currentDistance, targetDistance, recoverBlend);
            }

            transform.SetPositionAndRotation(pivot + backwards * currentDistance, rotation);
        }
    }
}
