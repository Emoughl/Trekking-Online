using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Build small, independently culled patches. Paint weights keep the footpaths clear.
    // includePatch (world-space patch rect) limits grass to where it is seen; maxHeight is a world height.
    internal static class ValleyMeadow
    {
        public static void Populate(Terrain terrain, Material material, List<Mesh> meshes,
            System.Func<float, float, bool> cleared = null, System.Func<Rect, bool> includePatch = null,
            float maxHeight = 26f, List<Renderer> tiles = null)
        {
            TerrainData data = terrain.terrainData;
            int width = data.alphamapWidth, height = data.alphamapHeight;
            var weights = data.GetAlphamaps(0, 0, width, height);
            var rng = new System.Random(371);
            float Sample() => (float)rng.NextDouble();
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            Vector3 size = data.size;
            const int patch = 16;
            for (int z = 0; z < size.z; z += patch)
            for (int x = 0; x < size.x; x += patch)
            {
                Vector3 origin = terrain.transform.position;
                if (includePatch != null && !includePatch(new Rect(origin.x + x, origin.z + z, patch, patch))) continue;
                vertices.Clear();
                colors.Clear();
                indices.Clear();
                for (int i = 0; i < 1080; i++)
                {
                    float px = x + Sample() * patch, pz = z + Sample() * patch;
                    float u = px / size.x, v = pz / size.z;
                    if (u >= 1 || v >= 1) continue;
                    float meadow = weights[(int)(v * height), (int)(u * width), 0];
                    float clump = Mathf.PerlinNoise(px * .43f, pz * .43f);
                    if (meadow < .24f || Sample() > meadow * (clump * 1.75f - .36f)) continue;

                    float y = data.GetInterpolatedHeight(u, v);
                    if (y + terrain.transform.position.y > maxHeight) continue;
                    // Skip blades in cleared spots after drawing their random values, so the rest of the meadow is unchanged.
                    bool skip = cleared != null && cleared(px + terrain.transform.position.x, pz + terrain.transform.position.z);
                    float h = (.12f + Sample() * .29f) * meadow * (clump + .55f);
                    Color tip = Color.Lerp(new Color(.105f,.17f,.034f), new Color(.48f,.36f,.103f),
                        Mathf.Clamp01(Mathf.PerlinNoise(px * .22f, pz * .22f) * 1.6f - .48f + Sample() * .2f));
                    Color root = tip * .18f;
                    root.a = 0f;
                    for (int blade = 0; blade < 8; blade++)
                    {
                        float angle = Sample() * Mathf.PI * 2f;
                        Vector3 dir = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        Vector3 side = Vector3.Cross(dir, Vector3.up) * (.012f + Sample() * .022f);
                        Vector3 start = new Vector3(px, y - .055f, pz) + dir * (.1f * Sample());
                        Vector3 end = start + (dir * Sample() * .8f + Vector3.up * (.65f + .65f * Sample())) * h;
                        if (skip) continue;
                        int first = vertices.Count;
                        vertices.Add(start - side);
                        vertices.Add(start + side);
                        vertices.Add(end);
                        colors.Add(root);
                        colors.Add(root);
                        colors.Add(tip);
                        indices.Add(first);
                        indices.Add(first + 1);
                        indices.Add(first + 2);
                    }
                }
                if (vertices.Count == 0) continue;
                var mesh = new Mesh { name = "Alpine grass" };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.UploadMeshData(true);
                meshes.Add(mesh);
                var tile = new GameObject($"Grass {x} {z}");
                tile.transform.SetParent(terrain.transform, false);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = tile.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                tiles?.Add(renderer);
            }
        }
    }
}
