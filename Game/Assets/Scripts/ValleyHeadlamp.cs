using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TrekkingOnline.Prototype
{
    // GDD v0.3 §§13,27 first pass: one real short-range spot light worn at the hiker's head on ValleyTrail.
    // Off at start; Q (owned by PrototypeControls) toggles it; every R new trip or F9 restore turns it off through
    // ExpeditionRepositioned. Session-only: no save, battery, gear slot, HUD or notice. Touches no other light,
    // RenderSettings or pipeline setting.
    // Runs after the walker/hiker visual (0) and the orbit camera's LateUpdate (-10), before the photo shutter (20).
    [DefaultExecutionOrder(10)]
    public sealed class ValleyHeadlamp : MonoBehaviour
    {
        internal const float Range = 12f;
        internal const float OuterAngle = 56f;
        internal const float InnerAngle = 30f;
        // Linear-intensity URP punctual light: about the sun's level at ~2.4 m, a quarter of it by ~5 m, faint at 12 m.
        internal const float Intensity = 8f;
        // Same eye heights the orbit camera uses for the standing and crouched first-person view.
        internal const float StandingEyeHeight = 1.62f;
        internal const float CrouchedEyeHeight = 1.27f;
        private const float EyeShiftSpeed = 3f;
        // Slightly above and ahead of the eyes, so the hiker's own head never sits in front of the light.
        private const float BrowLift = .08f;
        private const float BrowForward = .22f;
        // Third person has no view aim of its own on the hiker: a natural look a little down the trail ahead.
        private const float BodyAimPitch = 14f;

        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbit;
        private PrototypeWristGps wrist;
        private PrototypeSurvival survival;
        private Transform facing;
        private GameObject lampObject;
        private Transform lamp;
        private Light spot;
        private bool subscribed;
        private float eyeHeight = StandingEyeHeight;
        private float aimYaw;
        private float aimPitch = BodyAimPitch;

        internal bool IsOn => spot != null && spot.enabled;
        internal Light Spot => spot;

        // Returns false (and the caller removes the component) when the hiker or its condition owner is missing.
        internal bool Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeWristGps wristGps,
            PrototypeSurvival condition, PrototypeHikerVisual hikerVisual)
        {
            if (player == null || condition == null || lampObject != null) return false;
            walker = player;
            orbit = camera;
            wrist = wristGps;
            survival = condition;
            facing = hikerVisual != null ? hikerVisual.transform : null;

            lampObject = new GameObject("Hiker Headlamp");
            lamp = lampObject.transform;
            lamp.SetParent(transform, false);
            spot = lampObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = Range;
            spot.spotAngle = OuterAngle;
            spot.innerSpotAngle = InnerAngle;
            spot.intensity = Intensity;
            spot.color = new Color(1f, .96f, .89f);
            spot.shadows = LightShadows.Hard;
            spot.shadowStrength = .8f;
            spot.shadowNearPlane = .2f;
            spot.enabled = false;
            // A small slice of the additional-light shadow atlas; pipelines without local shadows simply light it unshadowed.
            spot.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier =
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;

            if (isActiveAndEnabled) Subscribe();
            return true;
        }

        internal void Toggle()
        {
            if (spot == null) return;
            if (spot.enabled)
            {
                spot.enabled = false;
                return;
            }
            eyeHeight = TargetEyeHeight;
            TakeOrdinaryAim();
            PlaceLamp();
            spot.enabled = true;
        }

        // R new trip and F9 restore: always off; the next Q starts from the restored head and view.
        internal void Clear()
        {
            if (spot != null) spot.enabled = false;
        }

        private float TargetEyeHeight => walker.IsCrouched ? CrouchedEyeHeight : StandingEyeHeight;

        private void LateUpdate()
        {
            if (spot == null || !spot.enabled || walker == null) return;
            float target = TargetEyeHeight;
            if (eyeHeight != target) eyeHeight = Mathf.MoveTowards(eyeHeight, target, EyeShiftSpeed * Time.deltaTime);
            // The raised wrist forces its own first-person look; hold the last ordinary aim until it is lowered.
            if (wrist == null || !wrist.IsOpen) TakeOrdinaryAim();
            PlaceLamp();
        }

        private void TakeOrdinaryAim()
        {
            if (orbit != null && orbit.IsFirstPerson)
            {
                aimYaw = orbit.Yaw;
                aimPitch = orbit.Pitch;
                return;
            }
            Vector3 forward = facing != null ? facing.forward : walker.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 1e-6f) aimYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            aimPitch = BodyAimPitch;
        }

        private void PlaceLamp()
        {
            Quaternion heading = Quaternion.Euler(0f, aimYaw, 0f);
            Vector3 position = walker.transform.position + Vector3.up * (eyeHeight + BrowLift) + heading * Vector3.forward * BrowForward;
            lamp.SetPositionAndRotation(position, Quaternion.Euler(aimPitch, aimYaw, 0f));
        }

        private void Subscribe()
        {
            if (subscribed || survival == null) return;
            survival.ExpeditionRepositioned += Clear;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (subscribed && survival != null) survival.ExpeditionRepositioned -= Clear;
            subscribed = false;
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            Unsubscribe();
            Clear();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (lampObject != null) Destroy(lampObject);
            lampObject = null;
            lamp = null;
            spot = null;
        }
    }
}
