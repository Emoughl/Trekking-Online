using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    internal static class PrototypeLandscape
    {
        private const int Columns = 84;
        private const int Rows = 100;
        private const float CellSize = 2f;
        private static readonly Vector2 Origin = new(-84f, -56f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color CreekColor = new(0.24f, 0.48f, 0.58f);
        private static readonly Color[] GroundColors =
        {
            new(0.21f, 0.34f, 0.22f), new(0.31f, 0.43f, 0.27f),
            new(0.41f, 0.49f, 0.32f), new(0.43f, 0.43f, 0.40f),
            new(0.66f, 0.71f, 0.69f)
        };

        public static void Build(Transform parent, Material material)
        {
            var landscape = new GameObject("Valley Landscape");
            landscape.transform.SetParent(parent, false);
            BuildGround(landscape.transform, material);
            BuildCreek(landscape.transform, material);
            BuildForest(landscape.transform, material);
        }

        private static void BuildGround(Transform parent, Material material)
        {
            var vertices = new List<Vector3>(Columns * Rows * 6);
            List<int>[] surfaces = CreateSurfaces(GroundColors.Length);
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    float x = Origin.x + column * CellSize;
                    float z = Origin.y + row * CellSize;
                    Vector3 nearLeft = GroundPoint(x, z);
                    Vector3 nearRight = GroundPoint(x + CellSize, z);
                    Vector3 farLeft = GroundPoint(x, z + CellSize);
                    Vector3 farRight = GroundPoint(x + CellSize, z + CellSize);
                    AddGroundFace(nearLeft, farLeft, nearRight, vertices, surfaces);
                    AddGroundFace(nearRight, farLeft, farRight, vertices, surfaces);
                }
            }

            AddMesh("Valley Ground", parent, material, vertices, surfaces, GroundColors);
        }

        private static Vector3 GroundPoint(float x, float z)
        {
            return new Vector3(x, GroundHeight(x, z), z);
        }

        internal static float GroundHeight(float x, float z)
        {
            float distanceFromCourse = Mathf.Max(Mathf.Abs(x) - 13f, Mathf.Abs(z - 1f) - 17f);
            float relief = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceFromCourse / 15f));
            float noise = Mathf.PerlinNoise(x * 0.065f + 20f, z * 0.065f + 20f);
            float hills = Ridge(x, z, -40f, 32f, 21f, 37f, 22f)
                + Ridge(x, z, 45f, 53f, 20f, 46f, 24f)
                + Ridge(x, z, -28f, 88f, 21f, 24f, 30f)
                + Ridge(x, z, 13f, 108f, 24f, 30f, 36f)
                + Ridge(x, z, 54f, 108f, 23f, 25f, 31f);
            float terrain = -3.4f + relief * (hills + 3.4f * (noise - 0.45f));
            float creekDistance = Mathf.Abs(x - CreekX(z));
            float creekBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((creekDistance - 2.6f) / 5.5f));
            return Mathf.Lerp(CreekHeight(z) - 0.95f, terrain, creekBlend);
        }

        private static float Ridge(float x, float z, float centerX, float centerZ, float width, float depth, float height)
        {
            float nx = (x - centerX) / width;
            float nz = (z - centerZ) / depth;
            return height * Mathf.Exp(-(nx * nx + nz * nz));
        }

        internal static float CreekX(float z) => 25f + 4f * Mathf.Sin(z * 0.045f);

        private static float CreekHeight(float z) => -4.15f + 0.016f * z;

        private static void AddGroundFace(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<int>[] surfaces)
        {
            Vector3 mid = (a + b + c) / 3f;
            float up = Vector3.Cross(b - a, c - a).normalized.y;
            float tone = Mathf.PerlinNoise(mid.x * 0.13f + 30f, mid.z * 0.13f + 30f);
            int surface = tone < 0.39f ? 0 : tone < 0.62f ? 1 : 2;
            if (mid.y > 22f)
            {
                surface = 4;
            }
            else if (up < 0.77f || mid.y > 15f)
            {
                surface = 3;
            }
            AddFace(a, b, c, vertices, surfaces[surface]);
        }

        private static void BuildCreek(Transform parent, Material material)
        {
            var vertices = new List<Vector3>();
            List<int>[] surfaces = CreateSurfaces(1);
            for (int segment = 0; segment < Rows; segment++)
            {
                float z = Origin.y + segment * CellSize;
                Vector3 near = new(CreekX(z), CreekHeight(z), z);
                Vector3 far = new(CreekX(z + CellSize), CreekHeight(z + CellSize), z + CellSize);
                Vector3 halfWidth = Vector3.right * 2.2f;
                AddFace(near - halfWidth, far - halfWidth, near + halfWidth, vertices, surfaces[0]);
                AddFace(near + halfWidth, far - halfWidth, far + halfWidth, vertices, surfaces[0]);
            }
            AddMesh("Mountain Creek", parent, material, vertices, surfaces, new[] { CreekColor });
        }

        private static void BuildForest(Transform parent, Material material)
        {
            var vertices = new List<Vector3>();
            List<int>[] surfaces = CreateSurfaces(4);
            var layout = new System.Random(23);
            for (int i = 0; i < 420; i++)
            {
                float x = Mathf.Lerp(-72f, 72f, (float)layout.NextDouble());
                float z = Mathf.Lerp(-34f, 115f, (float)layout.NextDouble());
                Vector3 ground = GroundPoint(x, z);
                if ((Mathf.Abs(x) < 9f && z < 20f) || Mathf.Abs(x - CreekX(z)) < 4.5f || ground.y > 17f)
                {
                    continue;
                }

                float height = Mathf.Lerp(1.8f, 4.5f, (float)layout.NextDouble());
                AddCone(ground, height * 0.55f, height * 0.067f, vertices, surfaces[0]);
                int foliage = 1 + layout.Next(3);
                AddCone(ground + Vector3.up * (height * 0.25f), height * 0.59f, height * 0.25f, vertices, surfaces[foliage]);
                AddCone(ground + Vector3.up * (height * 0.49f), height * 0.53f, height * 0.19f, vertices, surfaces[foliage]);
            }

            Color[] forestColors =
            {
                new(0.27f, 0.19f, 0.13f), new(0.13f, 0.27f, 0.20f),
                new(0.17f, 0.33f, 0.23f), new(0.22f, 0.37f, 0.24f)
            };
            AddMesh("Valley Pines", parent, material, vertices, surfaces, forestColors);
        }

        private static void AddCone(Vector3 center, float height, float radius, List<Vector3> vertices, List<int> indices)
        {
            const int sides = 5;
            for (int side = 0; side < sides; side++)
            {
                float angleA = side * 2f * Mathf.PI / sides;
                float angleB = (side + 1) * 2f * Mathf.PI / sides;
                Vector3 a = center + new Vector3(Mathf.Cos(angleA), 0f, Mathf.Sin(angleA)) * radius;
                Vector3 b = center + new Vector3(Mathf.Cos(angleB), 0f, Mathf.Sin(angleB)) * radius;
                AddFace(a, center + Vector3.up * height, b, vertices, indices);
            }
        }

        private static void AddFace(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<int> indices)
        {
            indices.Add(vertices.Count);
            vertices.Add(a);
            indices.Add(vertices.Count);
            vertices.Add(b);
            indices.Add(vertices.Count);
            vertices.Add(c);
        }

        private static List<int>[] CreateSurfaces(int count)
        {
            var surfaces = new List<int>[count];
            for (int i = 0; i < count; i++)
            {
                surfaces[i] = new List<int>();
            }
            return surfaces;
        }

        private static void AddMesh(string label, Transform parent, Material material, List<Vector3> vertices, List<int>[] surfaces, Color[] colors)
        {
            var scenery = new GameObject(label);
            scenery.transform.SetParent(parent, false);
            var mesh = new Mesh { name = label, subMeshCount = surfaces.Length };
            mesh.SetVertices(vertices);
            var materials = new Material[surfaces.Length];
            for (int i = 0; i < surfaces.Length; i++)
            {
                mesh.SetTriangles(surfaces[i], i, false);
                materials[i] = material;
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            scenery.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = scenery.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < colors.Length; i++)
            {
                var properties = new MaterialPropertyBlock();
                properties.SetColor(BaseColor, colors[i]);
                renderer.SetPropertyBlock(properties, i);
            }
        }
    }
}
