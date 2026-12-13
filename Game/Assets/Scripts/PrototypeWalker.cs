using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeWalker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float walkSpeed = 4f;
        [SerializeField, Min(0f)] private float groundStickSpeed = 2f;

        private CharacterController controller;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeHikerVisual visual;
        private Vector3 spawnPosition;
        private float verticalVelocity;

        public event Action Respawned;

        public void SetOrbitCamera(PrototypeOrbitCamera camera)
        {
            orbitCamera = camera;
        }

        public void SetVisual(PrototypeHikerVisual hiker)
        {
            visual = hiker;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || transform.position.y < -12f)
            {
                ResetPosition();
                return;
            }

            Vector2 input = ReadMovement(keyboard);
            float deltaTime = Time.deltaTime;
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -groundStickSpeed;
            }

            verticalVelocity += Physics.gravity.y * deltaTime;
            Quaternion heading = orbitCamera != null ? orbitCamera.Heading : Quaternion.identity;
            Vector3 velocity = heading * new Vector3(input.x, 0f, input.y) * walkSpeed;
            velocity.y = verticalVelocity;
            Vector3 previousPosition = transform.position;
            CollisionFlags collisions = controller.Move(velocity * deltaTime);
            bool grounded = (collisions & CollisionFlags.Below) != 0;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -groundStickSpeed;
            }

            if (visual != null)
            {
                visual.ApplyMotion(transform.position - previousPosition, grounded, deltaTime);
            }
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool forward = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            bool backward = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            Vector2 input = new((right ? 1 : 0) - (left ? 1 : 0), (forward ? 1 : 0) - (backward ? 1 : 0));
            return Vector2.ClampMagnitude(input, 1f);
        }

        private void ResetPosition()
        {
            controller.enabled = false;
            transform.position = spawnPosition;
            verticalVelocity = 0f;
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
