using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-10)]
    public sealed class PrototypeOrbitCamera : MonoBehaviour
    {
        private const float DefaultPitch = 30f;
        private const float FirstPersonEyeHeight = 1.62f;
        private const float OrbitDistance = 9f;
        private const float LookSensitivity = 0.2f;
        private const float ObstructionRadius = 0.2f;
        private const float ObstructionPadding = 0.05f;

        private Transform target;
        private GameObject hikerVisualRoot;
        private bool smoothTerrainFollow;
        private float yaw;
        private float pitch = DefaultPitch;
        private float smoothedPivotY;
        private float currentDistance = OrbitDistance;
        private bool hasSmoothedState;

        public Quaternion Heading => Quaternion.Euler(0f, yaw, 0f);
        public bool IsFirstPerson { get; private set; }

        public void Initialize(Transform followTarget)
        {
            target = followTarget;
            SnapFollowState();
            FollowTarget(snap: true);
        }

        public void ConfigureValleyCamera(GameObject visualRoot, bool enableSmoothing)
        {
            hikerVisualRoot = visualRoot;
            smoothTerrainFollow = enableSmoothing;
            SnapFollowState();
            ApplyVisualVisibility();
        }

        public void SetFirstPerson(bool firstPerson)
        {
            if (IsFirstPerson == firstPerson)
            {
                return;
            }
            IsFirstPerson = firstPerson;
            pitch = IsFirstPerson ? Mathf.Clamp(pitch - 20f, -55f, 60f) : Mathf.Clamp(DefaultPitch, 10f, 65f);
            ApplyVisualVisibility();
            FollowTarget(snap: true);
        }

        public void TogglePerspective()
        {
            SetFirstPerson(!IsFirstPerson);
        }

        public void Recenter()
        {
            yaw = 0f;
            pitch = IsFirstPerson ? 4f : DefaultPitch;
            SnapFollowState();
            FollowTarget(snap: true);
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * LookSensitivity;
            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            float minPitch = IsFirstPerson ? -60f : 10f;
            float maxPitch = IsFirstPerson ? 65f : 65f;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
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
            currentDistance = OrbitDistance;
        }

        private void ApplyVisualVisibility()
        {
            if (hikerVisualRoot != null)
            {
                hikerVisualRoot.SetActive(!IsFirstPerson);
            }
        }

        private void FollowTarget(bool snap)
        {
            if (target == null)
            {
                return;
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (IsFirstPerson)
            {
                Vector3 eyePosition = target.position + Vector3.up * FirstPersonEyeHeight;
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
            Vector3 backwards = rotation * Vector3.back;
            float targetDistance = OrbitDistance;
            if (Physics.SphereCast(pivot, ObstructionRadius, backwards, out RaycastHit hit,
                    OrbitDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
