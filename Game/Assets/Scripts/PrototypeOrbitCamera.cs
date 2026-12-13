using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-10)]
    public sealed class PrototypeOrbitCamera : MonoBehaviour
    {
        private const float DefaultPitch = 30f;
        private const float OrbitDistance = 9f;
        private const float LookSensitivity = 0.2f;
        private const float ObstructionRadius = 0.2f;
        private const float ObstructionPadding = 0.05f;

        private Transform target;
        private float yaw;
        private float pitch = DefaultPitch;

        public Quaternion Heading => Quaternion.Euler(0f, yaw, 0f);

        public void Initialize(Transform followTarget)
        {
            target = followTarget;
            FollowTarget();
        }

        public void Recenter()
        {
            yaw = 0f;
            pitch = DefaultPitch;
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
            pitch = Mathf.Clamp(pitch - delta.y, 10f, 65f);
        }

        private void LateUpdate()
        {
            FollowTarget();
        }

        private void FollowTarget()
        {
            if (target == null)
            {
                return;
            }

            Vector3 pivot = target.position + Vector3.up * 1.2f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backwards = rotation * Vector3.back;
            float distance = OrbitDistance;
            if (Physics.SphereCast(pivot, ObstructionRadius, backwards, out RaycastHit hit,
                    OrbitDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0f, hit.distance - ObstructionPadding);
            }

            transform.SetPositionAndRotation(pivot + backwards * distance, rotation);
        }
    }
}
