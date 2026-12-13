using System;
using UnityEngine;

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
        private PrototypeControls controls;
        private Vector3 spawnPosition;
        private float verticalVelocity;
        private int resetFrame = -1;

        public event Action Respawned;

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

        public void ResetPosition()
        {
            resetFrame = Time.frameCount;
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
