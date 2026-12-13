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
        private Vector3 spawnPosition;
        private float verticalVelocity;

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
            Vector3 velocity = new(input.x * walkSpeed, verticalVelocity, input.y * walkSpeed);
            CollisionFlags collisions = controller.Move(velocity * deltaTime);
            if ((collisions & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
            {
                verticalVelocity = -groundStickSpeed;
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
        }
    }
}
