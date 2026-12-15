using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Decorative gravel, stones and sedges. All geometry is built once and culled in short reaches.
    internal sealed class ValleyCreekBanks
    {
        private readonly Terrain terrain;
        private readonly System.Random random = new(467);
        private readonly List<Vector3> vertices = new();
        private readonly List<Color32> colors = new();
        private readonly List<int> indices = new();
        private readonly List<Vector3> leaves = new();
        private readonly List<Color32> leafColors = new();
        private readonly List<int> leafIndices = new();

        public ValleyCreekBanks(Terrain terrain) => this.terrain = terrain;

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public void Populate(Transform creek, Material rock, Material grass, List<Mesh> owned)
        {
            const int reach = 20;
            // Only along the running creek: from the south edge up to where it leaves the tarn.
            float end = Mathf.Min(terrain.transform.position.z + terrain.terrainData.size.z, ValleyTrailLayout.CreekStartZ - 2f);
            for (float z = Mathf.Max(terrain.transform.position.z, ValleyTrailLayout.CreekEndZ); z < end; z += reach)
            {
                float stop = Mathf.Min(z + reach, end);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shore(z, stop, side);
                    for (float p = z + Range(.4f, 2f); p < stop; p += Range(2.2f, 5.6f))
                    {
                        float radius = Range(.42f, .98f);
                        float d = Range(2.35f, 3.29f);
                        Stone(side, d, p, radius);
                        for (int j = 0; j < 6; j++)
                            Stone(side, d + Range(-.58f,.52f), p + Range(-1.6f,1.6f), radius * Range(.13f,.53f));
                        if (Range(0,1) > .20f)
                            Sedges(side, p + Range(-1f,1f));
                    }
                    // Short fans of cobbles and low vegetation at irregular alluvial pockets.
                    for (float p = z + Range(.2f,1f); p < stop; p += Range(1.55f, 3.5f))
                    {
                        float shelf = Range(3.18f, 3.62f);
                        float r = Range(.24f, .62f);
                        Stone(side, shelf, p, r);
                        Stone(side, shelf - .24f, p + r, .48f * r);
                        if (Range(0,1) > .35f)
                            Sedges(side, p + r);
                    }
                    // Isolated stones break the current without forming a line across the channel.
                    if (Range(0,1) < .74f)
                        Stone(side, Range(.7f, 1.85f), z + Range(1f, reach - 1f), Range(.44f, .84f));
                }
                Batch("Streambed", rock, vertices, colors, indices, true);
                Batch("Sedges", grass, leaves, leafColors, leafIndices, false);
            }

            void Batch(string label, Material mat, List<Vector3> points, List<Color32> tint, List<int> faces, bool solid)
            {
                if (points.Count == 0 || mat == null) return;
                var mesh = new Mesh { name = label };
                mesh.SetVertices(points);
                mesh.SetColors(tint);
                mesh.SetTriangles(faces, 0);
                if (solid) mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                var obj = new GameObject(label);
                obj.transform.SetParent(creek, false);
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                points.Clear();
                tint.Clear();
                faces.Clear();
            }
        }

        private Vector3 Ground(int side, float d, float z)
        {
            Vector3 p = new(ValleyTrailCourse.CreekCenterX(z) + side * d, 0, z);
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        // The original 3.1 m half-width ribbon ends above the carved bed. Overlap the lip
        // under water, then bury the outer edge in the terrain without changing its heightmap.
        private void Shore(float start, float end, int side)
        {
            const int columns = 5;
            int rows = Mathf.CeilToInt((end - start) * 2.5f);
            for (int row = 0; row <= rows; row++)
            {
                float z = Mathf.Lerp(start, end, row / (float)rows);
                float level = ValleyTrailCourse.CreekWaterY(z);
                float bar = Mathf.PerlinNoise(side + 9f, z * .47f + 51f);
                float lip = 3.01f - .76f * bar * bar;
                float shoulder = 3.11f + .06f * bar;
                for (int k = 0; k < columns; k++)
                {
                    float d = k switch { 0 => 1.26f, 1 => lip - .51f, 2 => lip, 3 => shoulder, _ => 3.34f };
                    Vector3 p = Ground(side, d, z);
                    p.y = k switch
                    {
                        0 => level - 1.18f,
                        1 => level - .38f + bar * .19f,
                        2 => level - .08f + bar * .16f,
                        3 => level + .025f + bar * .08f,
                        _ => p.y - .13f
                    };
                    int i = vertices.Count;
                    vertices.Add(p);
                    float tint = .38f + .31f * bar;
                    colors.Add(new Color(tint * .65f, tint * .84f, tint, .34f));
                    if (k == 0 || row == 0) continue;
                    int a = i - columns - 1, b = i - 1, c = i - columns;
                    if (side < 0) (b, c) = (c, b);
                    Triangle(a, b, c);
                    Triangle(c, b, i);
                }
            }
        }

        private void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        private void Stone(int side, float d, float z, float radius)
        {
            Vector3 center = Ground(side, d, z);
            float water = ValleyTrailCourse.CreekWaterY(z);
            float bed = Mathf.Lerp(-.39f, .05f, Mathf.InverseLerp(2.2f, 3.02f, d));
            center.y = Mathf.Max(center.y, water + bed) - .09f * radius;
            float height = radius * Range(.56f, 1.07f);
            float stretch = Range(.94f,1.62f);
            float tilt = Range(-.25f,.25f);
            float yaw = Range(0f, 6.28f);
            Color tint = Color.Lerp(new Color(.24f,.38f,.51f), new Color(.78f,.91f,.98f), Range(0f,1f));
            const int sides = 7;
            int first = vertices.Count;
            for (int ring = 0; ring < 3; ring++)
            {
                float width = ring == 0 ? .72f : ring == 1 ? 1f : Range(.42f,.76f);
                float y = ring == 0 ? -1.28f : ring == 1 ? .22f : .84f;
                for (int k = 0; k < sides; k++)
                {
                    float angle = yaw + (k + .12f * ring) * Mathf.PI * 2 / sides;
                    float r = width * radius * Range(.84f, 1.13f);
                    float dx = Mathf.Cos(angle) * r;
                    float dy = height * (y + Range(-.13f,.13f)) + tilt * dx;
                    vertices.Add(center + new Vector3(dx, dy, Mathf.Sin(angle) * r * stretch));
                    Color shade = tint * (ring == 0 ? .27f : ring == 1 ? .70f : 1f);
                    shade.a = 1;
                    colors.Add(shade);
                    if (ring == 0) continue;
                    int a = first + (ring - 1) * sides + k;
                    int b = first + (ring - 1) * sides + (k + 1) % sides;
                    Triangle(a, a + sides, b);
                    Triangle(b, a + sides, b + sides);
                }
            }
            int top = first + 2 * sides;
            for (int k = 1; k < sides - 1; k++) Triangle(top, top + k + 1, top + k);
        }

        private void Sedges(int side, float z)
        {
            for (int clump = 0; clump < 6; clump++)
            {
                float pz = z + Range(-.76f,.76f);
                Vector3 basePoint = Ground(side, Range(3.04f, 3.25f), pz);
                basePoint.y = Mathf.Max(basePoint.y, ValleyTrailCourse.CreekWaterY(pz) + .08f);
                float size = Range(.32f, .88f);
                Color tip = Color.Lerp(new Color(.09f,.31f,.046f), new Color(.42f,.50f,.09f), Range(0f,1f));
                for (int blade = 0; blade < 12; blade++)
                {
                    float a = Range(0f, 2 * Mathf.PI);
                    Vector3 radial = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 root = basePoint + .085f * radial - .19f * Vector3.up;
                    Vector3 width = Vector3.Cross(radial, Vector3.up) * Range(.014f,.034f);
                    Vector3 end = root + size * (radial * Range(.25f,.85f) + Vector3.up * Range(.74f,1.34f));
                    int index = leaves.Count;
                    leaves.Add(root - width);
                    leaves.Add(root + width);
                    leaves.Add(end);
                    leafColors.Add(new Color(.022f,.045f,.008f,0));
                    leafColors.Add(new Color(.022f,.045f,.008f,0));
                    leafColors.Add(tip);
                    leafIndices.Add(index);
                    leafIndices.Add(index + 1);
                    leafIndices.Add(index + 2);
                }
            }
        }
    }
}
