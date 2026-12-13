using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class MovementCourse : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float WalkableSlopeLimit = 45f;
        private static readonly Color DirectTrailColor = new(0.68f, 0.52f, 0.27f);
        private static readonly Color GentleTrailColor = new(0.22f, 0.53f, 0.64f);
        private static readonly Color TrailPostColor = new(0.24f, 0.18f, 0.13f);
        private static readonly Color TrailArrowColor = new(0.99f, 0.96f, 0.85f);
        private static readonly Vector3 Trailhead = new(0f, 0f, -6f);

        [SerializeField] private Material courseMaterial;
        [SerializeField] private GameObject trailheadShelter;
        [SerializeField] private GameObject lookoutPlatform;

        private void Awake()
        {
            PrototypeRoute route = gameObject.AddComponent<PrototypeRoute>();
            PrototypeFieldMap fieldMap = gameObject.AddComponent<PrototypeFieldMap>();
            Vector3 destination = BuildCourse(route, fieldMap);
            PrototypeLandscape.Build(transform, courseMaterial);
            PrototypeWalker player = SpawnPlayer();
            route.Initialize(player, Trailhead, destination);

            var cameraObject = new GameObject("Follow Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            Color haze = new(0.68f, 0.76f, 0.78f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
            camera.farClipPlane = 155f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 145f;
            cameraObject.AddComponent<AudioListener>();
            PrototypeOrbitCamera orbitCamera = cameraObject.AddComponent<PrototypeOrbitCamera>();
            orbitCamera.Initialize(player.transform);
            player.SetOrbitCamera(orbitCamera);
            fieldMap.Initialize(player, orbitCamera, route);
            PrototypeControls controls = gameObject.AddComponent<PrototypeControls>();
            controls.Initialize(player, fieldMap);
            player.SetControls(controls);

            var lightObject = new GameObject("Sun");
            lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        private Vector3 BuildCourse(PrototypeRoute route, PrototypeFieldMap fieldMap)
        {
            CreateBlock("Flat Ground", new Vector3(0f, -0.25f, -4f),
                new Vector3(14f, 0.5f, 12f), Quaternion.identity, new Color(0.27f, 0.45f, 0.32f));
            CreateBlock("White Trailhead Marker", Trailhead + Vector3.up * 0.015f,
                new Vector3(2.4f, 0.02f, 2.4f), Quaternion.identity, TrailArrowColor, solid: false);

            Vector3 directStart = new(0f, 0f, 2f);
            Vector3 gentleStart = new(5.1f, 0f, 2f);
            Vector3 rampEnd = CreateRamp("Direct Trail (22°)", directStart,
                6f, 8f, 22f, DirectTrailColor);
            const float gentleAngle = 16f;
            const float connectorDepth = 1.3f;
            float gentleLength = rampEnd.y / Mathf.Sin(gentleAngle * Mathf.Deg2Rad);
            Vector3 gentleEnd = CreateRamp("Gentle Trail (16°)", gentleStart,
                3.2f, gentleLength, gentleAngle, GentleTrailColor);
            route.SetTrailSections(
                new Bounds(Vector3.Lerp(directStart, rampEnd, 0.5f), new Vector3(6f, 1.6f, 1.6f)),
                new Bounds(Vector3.Lerp(gentleStart, gentleEnd, 0.5f), new Vector3(3.2f, 1.6f, 1.6f)));
            CreateBlock("Gentle Trail Connector", new Vector3(4.8f, rampEnd.y - 0.25f, gentleEnd.z + connectorDepth * 0.5f),
                new Vector3(3.8f, 0.5f, connectorDepth), Quaternion.identity, GentleTrailColor);

            Vector3 junction = new(2.95f, 0f, -0.5f);
            CreateTrailPost("Trail Junction Post", junction);
            CreateArrowBoard("Direct Trail Sign", junction + Vector3.up * 1.77f, Vector3.up, DirectTrailColor);
            CreateArrowBoard("Gentle Trail Sign", junction + Vector3.up * 1.22f, Vector3.right, GentleTrailColor);

            Vector3 turn = gentleEnd + Vector3.forward * (connectorDepth - 0.12f);
            CreateTrailPost("Lookout Turn Post", turn);
            CreateArrowBoard("Lookout Turn Sign", turn + Vector3.up * 1.77f, Vector3.left, GentleTrailColor);

            CreateRamp("Steep Ramp (60°)", new Vector3(-5f, 0f, 2f),
                3f, 5f, 60f, new Color(0.48f, 0.27f, 0.59f));
            CreateBlock("Upper Landing", rampEnd + new Vector3(0f, -0.25f, 3f),
                new Vector3(6f, 0.5f, 6f), Quaternion.identity, new Color(0.32f, 0.47f, 0.59f));
            CreateBlock("Collision Wall", rampEnd + new Vector3(0f, 0.75f, 5.8f),
                new Vector3(6f, 1.5f, 0.4f), Quaternion.identity, new Color(0.65f, 0.26f, 0.20f));
            CreateBlock("Lower Floor", new Vector3(0f, -3.25f, 1f),
                new Vector3(28f, 0.5f, 36f), Quaternion.identity, new Color(0.22f, 0.25f, 0.30f));

            Vector3 destination = rampEnd + Vector3.forward * 3f;
            if (trailheadShelter != null)
            {
                Instantiate(trailheadShelter, Trailhead + new Vector3(-4.5f, 0f, -2.4f), Quaternion.identity, transform);
            }
            if (lookoutPlatform != null)
            {
                Instantiate(lookoutPlatform, destination + new Vector3(-2.05f, 0f, 0.25f), Quaternion.identity, transform);
            }
            Vector3 connectorCenter = gentleEnd + Vector3.forward * (connectorDepth * 0.5f);
            fieldMap.SetTrails(
                new[] { Trailhead, directStart, rampEnd, destination },
                new[] { Trailhead, new Vector3(gentleStart.x, 0f, -0.5f), gentleStart, gentleEnd,
                    connectorCenter, new Vector3(destination.x, destination.y, connectorCenter.z), destination });
            CreateBlock("Golden Lookout Marker", destination + Vector3.up * 0.015f,
                new Vector3(2.4f, 0.02f, 2.4f), Quaternion.identity, new Color(0.97f, 0.75f, 0.19f), solid: false);
            return destination;
        }

        private void CreateTrailPost(string label, Vector3 groundPosition)
        {
            CreateBlock(label, groundPosition + Vector3.up * 0.95f,
                new Vector3(0.12f, 1.9f, 0.12f), Quaternion.identity, TrailPostColor, solid: false);
        }

        private void CreateArrowBoard(string label, Vector3 position, Vector3 direction, Color color)
        {
            CreateBlock(label, position + Vector3.back * 0.08f,
                new Vector3(0.85f, 0.48f, 0.1f), Quaternion.identity, color, solid: false);

            Vector3 center = position + Vector3.back * 0.14f;
            Vector3 tip = center + direction * 0.17f;
            Vector3 wing = Vector3.Cross(direction, Vector3.forward) * 0.105f;
            Vector3 shoulder = tip - direction * 0.105f;
            CreateArrowStroke(label + " Shaft", center - direction * 0.17f, tip);
            CreateArrowStroke(label + " Wing A", shoulder + wing, tip);
            CreateArrowStroke(label + " Wing B", shoulder - wing, tip);
        }

        private void CreateArrowStroke(string label, Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            CreateBlock(label, (start + end) * 0.5f,
                new Vector3(segment.magnitude + 0.035f, 0.045f, 0.025f),
                Quaternion.FromToRotation(Vector3.right, segment), TrailArrowColor, solid: false);
        }

        private Vector3 CreateRamp(string label, Vector3 start, float width, float length, float angle, Color color)
        {
            const float thickness = 0.5f;
            Quaternion slope = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 span = slope * Vector3.forward * length;
            Vector3 center = start + span * 0.5f - slope * Vector3.up * (thickness * 0.5f);
            CreateBlock(label, center, new Vector3(width, thickness, length), slope, color);
            return start + span;
        }

        private PrototypeWalker SpawnPlayer()
        {
            var playerObject = new GameObject("Placeholder Player");
            // Keep the player collider out of the camera's obstruction query.
            playerObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            Transform player = playerObject.transform;
            player.position = Trailhead + Vector3.up * 0.1f;

            CharacterController controller = playerObject.AddComponent<CharacterController>();
            controller.center = Vector3.up;
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.slopeLimit = WalkableSlopeLimit;
            controller.stepOffset = 0.25f;
            controller.minMoveDistance = 0f;

            var hikerObject = new GameObject("Hiker Visual");
            hikerObject.transform.SetParent(player, false);
            hikerObject.transform.localPosition = Vector3.down * 0.1f;
            PrototypeHikerVisual hiker = hikerObject.AddComponent<PrototypeHikerVisual>();
            hiker.Initialize(courseMaterial);

            PrototypeWalker walker = playerObject.AddComponent<PrototypeWalker>();
            walker.SetVisual(hiker);
            return walker;
        }

        private void CreateBlock(string label, Vector3 position, Vector3 scale, Quaternion rotation, Color color, bool solid = true)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = label;
            block.transform.SetParent(transform, false);
            block.transform.SetPositionAndRotation(position, rotation);
            block.transform.localScale = scale;
            if (!solid)
            {
                Collider collider = block.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
            }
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
