using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class ValleyTrailCourse : MonoBehaviour
    {
        [SerializeField] private Terrain valleyTerrain;
        [SerializeField] private Material hikerMaterial;
        [SerializeField] private Transform trailheadPoint;
        [SerializeField] private Transform junctionPoint;
        [SerializeField] private Transform lookoutPoint;
        [SerializeField] private Transform[] directWaypoints;
        [SerializeField] private Transform[] gentleWaypoints;
        [SerializeField] private float trailCorridorHalfWidth = 4.6f;
        [SerializeField] private float arrivalHalfExtent = 1.6f;
        [SerializeField] private float arrivalHeight = 1.4f;
        [SerializeField] private float mapPadding = 22f;
        [SerializeField] private float creekHalfWidth = 3.0f;

        public Terrain ValleyTerrain => valleyTerrain;

        public static float CreekCenterX(float z) => 48f + 5.5f * Mathf.Sin((z + 10f) * 0.042f);

        public static float CreekWaterY(float z) => 2.1f + 0.025f * (z + 40f);

        private void Awake()
        {
            if (valleyTerrain == null)
            {
                valleyTerrain = FindFirstObjectByType<Terrain>();
            }

            Vector3 trailhead = SnapToTerrain(trailheadPoint != null ? trailheadPoint.position : new Vector3(0f, 4f, -34f));
            Vector3 junction = SnapToTerrain(junctionPoint != null ? junctionPoint.position : new Vector3(0f, 4.5f, -18f));
            Vector3 lookout = SnapToTerrain(lookoutPoint != null ? lookoutPoint.position : new Vector3(0f, 18f, 32f));

            Vector3[] directTrail = ResolveTrailPoints(directWaypoints, trailhead, lookout);
            Vector3[] gentleTrail = ResolveTrailPoints(gentleWaypoints, trailhead, lookout);

            PrototypeRoute route = gameObject.AddComponent<PrototypeRoute>();
            PrototypeFieldMap fieldMap = gameObject.AddComponent<PrototypeFieldMap>();

            route.SetTrailCorridors(
                ExtractMiddleSection(directTrail),
                ExtractMiddleSection(gentleTrail),
                trailCorridorHalfWidth);

            ConfigureFieldMap(fieldMap, directTrail, gentleTrail, junction);

            PrototypeWalker player = PrototypeRig.SpawnPlayer(trailhead, hikerMaterial);
            route.Initialize(player, trailhead, lookout, arrivalHalfExtent, arrivalHeight);

            PrototypeOrbitCamera orbitCamera = PrototypeRig.CreateFollowCamera(
                player.transform,
                farClipPlane: 280f,
                fogStartDistance: 65f,
                fogEndDistance: 240f);
            player.SetOrbitCamera(orbitCamera);
            fieldMap.Initialize(player, orbitCamera, route);

            PrototypeControls controls = gameObject.AddComponent<PrototypeControls>();
            controls.Initialize(player, fieldMap);
            player.SetControls(controls);

            EnsureSunLight();
        }

        public float SampleGroundHeight(float x, float z)
        {
            if (valleyTerrain == null)
            {
                return 0f;
            }
            return valleyTerrain.SampleHeight(new Vector3(x, 0f, z)) + valleyTerrain.transform.position.y;
        }

        private Vector3 SnapToTerrain(Vector3 position)
        {
            if (valleyTerrain == null)
            {
                return position;
            }
            return new Vector3(position.x, SampleGroundHeight(position.x, position.z), position.z);
        }

        private Vector3[] ResolveTrailPoints(Transform[] waypoints, Vector3 fallbackStart, Vector3 fallbackEnd)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return new[] { fallbackStart, fallbackEnd };
            }

            var points = new Vector3[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++)
            {
                points[i] = waypoints[i] != null ? SnapToTerrain(waypoints[i].position) : fallbackStart;
            }
            return points;
        }

        private static Vector3[] ExtractMiddleSection(Vector3[] trail)
        {
            if (trail.Length <= 3)
            {
                return trail;
            }

            // Exclude shared trailhead (0), junction (1), and lookout summit (last).
            int startIndex = 2;
            int endIndex = trail.Length - 2;
            if (endIndex <= startIndex)
            {
                startIndex = 1;
                endIndex = trail.Length - 1;
            }

            int count = endIndex - startIndex + 1;
            var section = new Vector3[count];
            Array.Copy(trail, startIndex, section, 0, count);
            return section;
        }

        private void ConfigureFieldMap(
            PrototypeFieldMap fieldMap,
            Vector3[] directTrail,
            Vector3[] gentleTrail,
            Vector3 junction)
        {
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minZ = float.PositiveInfinity;
            float maxZ = float.NegativeInfinity;
            ExpandBounds(directTrail, ref minX, ref maxX, ref minZ, ref maxZ);
            ExpandBounds(gentleTrail, ref minX, ref maxX, ref minZ, ref maxZ);

            // Include the creek channel east of the gentle trail so it anchors map orientation.
            maxX = Mathf.Max(maxX, CreekCenterX(minZ) + creekHalfWidth);
            maxX = Mathf.Max(maxX, CreekCenterX(maxZ) + creekHalfWidth);

            minX -= mapPadding;
            maxX += mapPadding;
            minZ -= mapPadding;
            maxZ += mapPadding;

            if (valleyTerrain != null && valleyTerrain.terrainData != null)
            {
                Vector3 origin = valleyTerrain.transform.position;
                Vector3 size = valleyTerrain.terrainData.size;
                minX = Mathf.Max(origin.x, minX);
                maxX = Mathf.Min(origin.x + size.x, maxX);
                minZ = Mathf.Max(origin.z, minZ);
                maxZ = Mathf.Min(origin.z + size.z, maxZ);
            }

            Rect bounds = Rect.MinMaxRect(minX, minZ, maxX, maxZ);
            float minHeight = float.PositiveInfinity;
            float maxHeight = float.NegativeInfinity;
            const int samples = 16;
            for (int iz = 0; iz <= samples; iz++)
            {
                float z = Mathf.Lerp(bounds.yMin, bounds.yMax, iz / (float)samples);
                for (int ix = 0; ix <= samples; ix++)
                {
                    float x = Mathf.Lerp(bounds.xMin, bounds.xMax, ix / (float)samples);
                    float h = SampleGroundHeight(x, z);
                    if (h < minHeight) minHeight = h;
                    if (h > maxHeight) maxHeight = h;
                }
            }

            if (float.IsInfinity(minHeight))
            {
                minHeight = 0f;
                maxHeight = 25f;
            }

            fieldMap.ConfigureMap(
                bounds,
                SampleGroundHeight,
                minHeight,
                maxHeight,
                contourStep: 2.0f,
                sampleWater: IsInCreek,
                sampleDistance: 0.7f);
            fieldMap.SetTrails(directTrail, gentleTrail);
            fieldMap.SetJunction(junction);
        }

        private bool IsInCreek(float x, float z)
        {
            if (Mathf.Abs(x - CreekCenterX(z)) > creekHalfWidth)
            {
                return false;
            }
            return SampleGroundHeight(x, z) <= CreekWaterY(z) + 0.35f;
        }

        private static void ExpandBounds(Vector3[] points, ref float minX, ref float maxX, ref float minZ, ref float maxZ)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
        }

        private static void EnsureSunLight()
        {
            Light existingSun = RenderSettings.sun;
            if (existingSun != null)
            {
                return;
            }

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light light in lights)
            {
                if (light.type == LightType.Directional)
                {
                    RenderSettings.sun = light;
                    return;
                }
            }

            var lightObject = new GameObject("Sun");
            lightObject.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        private void OnDrawGizmos()
        {
            DrawTrailGizmo(directWaypoints, new Color(0.79f, 0.44f, 0.20f));
            DrawTrailGizmo(gentleWaypoints, new Color(0.27f, 0.68f, 0.92f));

            if (trailheadPoint != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(trailheadPoint.position + Vector3.up * 0.25f, arrivalHalfExtent);
            }
            if (lookoutPoint != null)
            {
                Gizmos.color = new Color(1f, 0.79f, 0.25f);
                Gizmos.DrawWireSphere(lookoutPoint.position + Vector3.up * 0.25f, arrivalHalfExtent);
            }
        }

        private static void DrawTrailGizmo(Transform[] points, Color color)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            Gizmos.color = color;
            for (int i = 1; i < points.Length; i++)
            {
                if (points[i - 1] != null && points[i] != null)
                {
                    Gizmos.DrawLine(
                        points[i - 1].position + Vector3.up * 0.3f,
                        points[i].position + Vector3.up * 0.3f);
                }
            }
        }
    }
}
