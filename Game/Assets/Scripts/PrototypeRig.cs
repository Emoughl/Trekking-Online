using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public static class PrototypeRig
    {
        private const float WalkableSlopeLimit = 45f;

        public static PrototypeWalker SpawnPlayer(
            Vector3 groundPosition,
            Material hikerMaterial,
            GameObject customHikerModelPrefab = null)
        {
            var playerObject = new GameObject("Placeholder Player");
            // Keep the player collider out of the camera's obstruction query.
            playerObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            Transform player = playerObject.transform;
            player.position = groundPosition + Vector3.up * 0.1f;

            CharacterController controller = playerObject.AddComponent<CharacterController>();
            controller.center = Vector3.up;
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.slopeLimit = WalkableSlopeLimit;
            controller.stepOffset = 0.3f;
            controller.minMoveDistance = 0f;

            var hikerObject = new GameObject("Hiker Visual");
            hikerObject.transform.SetParent(player, false);
            hikerObject.transform.localPosition = Vector3.down * 0.1f;
            PrototypeHikerVisual hiker = hikerObject.AddComponent<PrototypeHikerVisual>();
            hiker.Initialize(hikerMaterial, customHikerModelPrefab);

            PrototypeWalker walker = playerObject.AddComponent<PrototypeWalker>();
            walker.SetVisual(hiker);
            return walker;
        }

        public static PrototypeOrbitCamera CreateFollowCamera(
            Transform target,
            float farClipPlane = 155f,
            float fogStartDistance = 35f,
            float fogEndDistance = 145f)
        {
            var cameraObject = new GameObject("Follow Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            Color haze = new(0.68f, 0.76f, 0.78f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
            camera.farClipPlane = farClipPlane;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;
            cameraObject.AddComponent<AudioListener>();
            PrototypeOrbitCamera orbitCamera = cameraObject.AddComponent<PrototypeOrbitCamera>();
            orbitCamera.Initialize(target);
            return orbitCamera;
        }
    }
}
