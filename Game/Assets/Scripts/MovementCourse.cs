using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class MovementCourse : MonoBehaviour
    {
        private static readonly Vector3 CameraOffset = new(0f, 5.5f, -8f);
        private static readonly Quaternion CameraAngle = Quaternion.Euler(30f, 0f, 0f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Material courseMaterial;

        private Transform player;
        private Transform followCamera;

        private void Awake()
        {
            BuildCourse();
            SpawnPlayer();

            var cameraObject = new GameObject("Follow Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            followCamera = cameraObject.transform;
            UpdateCamera();

            var lightObject = new GameObject("Sun");
            lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        private void LateUpdate()
        {
            UpdateCamera();
        }

        private void BuildCourse()
        {
            CreateBlock("Flat Ground", new Vector3(0f, -0.25f, -4f),
                new Vector3(10f, 0.5f, 12f), Quaternion.identity, new Color(0.27f, 0.45f, 0.32f));

            const float rampLength = 8f;
            const float rampThickness = 0.5f;
            Quaternion slope = Quaternion.Euler(-22f, 0f, 0f);
            Vector3 rampStart = new(0f, 0f, 2f);
            Vector3 rampSpan = slope * Vector3.forward * rampLength;
            Vector3 rampCenter = rampStart + rampSpan * 0.5f - slope * Vector3.up * (rampThickness * 0.5f);
            CreateBlock("Ramp", rampCenter, new Vector3(6f, rampThickness, rampLength),
                slope, new Color(0.68f, 0.52f, 0.27f));

            Vector3 rampEnd = rampStart + rampSpan;
            CreateBlock("Upper Landing", rampEnd + new Vector3(0f, -0.25f, 3f),
                new Vector3(6f, 0.5f, 6f), Quaternion.identity, new Color(0.32f, 0.47f, 0.59f));
            CreateBlock("Collision Wall", rampEnd + new Vector3(0f, 0.75f, 5.8f),
                new Vector3(6f, 1.5f, 0.4f), Quaternion.identity, new Color(0.65f, 0.26f, 0.20f));
            CreateBlock("Lower Floor", new Vector3(0f, -3.25f, 1f),
                new Vector3(28f, 0.5f, 36f), Quaternion.identity, new Color(0.22f, 0.25f, 0.30f));
        }

        private void SpawnPlayer()
        {
            var playerObject = new GameObject("Placeholder Player");
            player = playerObject.transform;
            player.position = new Vector3(0f, 0.1f, -6f);

            CharacterController controller = playerObject.AddComponent<CharacterController>();
            controller.center = Vector3.up;
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.25f;
            controller.minMoveDistance = 0f;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Capsule";
            body.transform.SetParent(player, false);
            body.transform.localPosition = controller.center;
            Collider visualCollider = body.GetComponent<Collider>();
            visualCollider.enabled = false;
            Destroy(visualCollider);
            SetColor(body, new Color(0.97f, 0.68f, 0.24f));
            playerObject.AddComponent<PrototypeWalker>();
        }

        private void UpdateCamera()
        {
            followCamera.SetPositionAndRotation(player.position + CameraOffset, CameraAngle);
        }

        private void CreateBlock(string label, Vector3 position, Vector3 scale, Quaternion rotation, Color color)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = label;
            block.transform.SetParent(transform, false);
            block.transform.SetPositionAndRotation(position, rotation);
            block.transform.localScale = scale;
            SetColor(block, color);
        }

        private void SetColor(GameObject target, Color color)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            renderer.sharedMaterial = courseMaterial;
            var properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(properties);
        }
    }
}
