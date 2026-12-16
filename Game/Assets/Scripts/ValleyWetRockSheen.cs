using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // GDD v0.3 §04 p6: subtle localized wet sheen on the authored ~5 m Direct_041 ValleyRock strip during rain.
    // Purely visual, reversible, zero per-frame allocation, no collider/physics/HUD/save/clock side effects.
    // Driven directly by ValleyRainModel.Intensity01 (open-sky rain falling on the exposed rock slope, independent
    // of hiker coat wetness or shelter): disabled when dry or after R reset so dry frames render stock terrain.
    public sealed class ValleyWetRockSheen : MonoBehaviour
    {
        internal const string ObjectName = "Direct_041 Wet Rock Sheen";
        internal const string ShaderResourceName = "WetRockSheen";
        internal const string ShaderName = "Trekking/Wet Rock Sheen";

        // Exact authored VT-ROCK Direct_041 footprint constants (matching Editor/ValleyTrailRockStripMask).
        internal const double CenterX = -35.25926d;
        internal const double CenterZ = -16.814816d;
        internal const double HalfLength = 2.25d;
        internal const double EndBlend = .65d;
        internal const double HalfWidth = 1.0d;
        internal const double SideBlend = .6d;
        private const double Dx = -38.17566d - -32.059418d;
        private const double Dz = -14.040817d - -19.787226d;
        private static readonly double Span = Math.Sqrt(Dx * Dx + Dz * Dz);
        private static readonly double AlongX = Dx / Span;
        private static readonly double AlongZ = Dz / Span;

        internal const float GridStep = .25f;
        internal const float NormalLift = .006f;
        internal const float MinRockGate = .18f;
        internal const float FullRockGate = .65f;
        internal const float MinPeakMask = .10f;
        internal const double DryEpsilon = .0005d;
        private const float PublishEpsilon = .0005f;
        private const float WetNormalFactor = .85f;

        private static readonly int RockAlbedoId = Shader.PropertyToID("_RockAlbedo");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int TileScaleOffsetId = Shader.PropertyToID("_TileScaleOffset");
        private static readonly int NormalScaleId = Shader.PropertyToID("_NormalScale");
        private static readonly int WetnessId = Shader.PropertyToID("_Wetness");

        private PrototypeValleyWeather weather;
        private MeshRenderer view;
        private Mesh mesh;
        private Material material;
        private MaterialPropertyBlock block;
        private float lastPublishedWetness;
        private int activeTriangleCount;

        public static Vector2 AuthoredCenterXZ => new((float)CenterX, (float)CenterZ);
        public bool IsSheenVisible => view != null && view.enabled && lastPublishedWetness > 0f;
        public float CurrentWetness01 => lastPublishedWetness;
        public Bounds WorldBounds => view != null ? view.bounds : default;
        public int ActiveVertexCount => mesh != null ? mesh.vertexCount : 0;
        public int ActiveTriangleCount => activeTriangleCount;

        // 0..1 smooth authored footprint weight in world XZ (1 inside core, cubic smoothstep taper to 0 at edge).
        public static float SampleFootprint01(double worldX, double worldZ)
        {
            if (!double.IsFinite(worldX) || !double.IsFinite(worldZ)) return 0f;
            double dx = worldX - CenterX;
            double dz = worldZ - CenterZ;
            double along = Math.Abs(dx * AlongX + dz * AlongZ);
            double across = Math.Abs(-dx * AlongZ + dz * AlongX);
            return (float)(Taper(along, HalfLength, EndBlend) * Taper(across, HalfWidth, SideBlend));
        }

        internal static void FootprintWorldBounds(out float minX, out float maxX, out float minZ, out float maxZ)
        {
            double a = HalfLength + EndBlend;
            double b = HalfWidth + SideBlend;
            double xReach = Math.Abs(AlongX) * a + Math.Abs(AlongZ) * b;
            double zReach = Math.Abs(AlongZ) * a + Math.Abs(AlongX) * b;
            minX = (float)(Math.Floor((CenterX - xReach) / GridStep) * GridStep);
            maxX = (float)(Math.Ceiling((CenterX + xReach) / GridStep) * GridStep);
            minZ = (float)(Math.Floor((CenterZ - zReach) / GridStep) * GridStep);
            maxZ = (float)(Math.Ceiling((CenterZ + zReach) / GridStep) * GridStep);
        }

        internal static float RockGate01(float rockWeight)
        {
            if (!float.IsFinite(rockWeight) || rockWeight <= MinRockGate) return 0f;
            if (rockWeight >= FullRockGate) return 1f;
            float t = (rockWeight - MinRockGate) / (FullRockGate - MinRockGate);
            return t * t * (3f - 2f * t);
        }

        internal static float ResolveWetness01(double rainIntensity01)
        {
            if (!double.IsFinite(rainIntensity01) || rainIntensity01 <= DryEpsilon) return 0f;
            return rainIntensity01 >= 1d ? 1f : (float)rainIntensity01;
        }

        internal static float SampleAlphamapBilinear(float[,,] weights, int layer, float originX, float originZ,
            float sizeX, float sizeZ, float worldX, float worldZ)
        {
            if (weights == null || !(sizeX > 0f && sizeZ > 0f)) return 0f;
            int height = weights.GetLength(0);
            int width = weights.GetLength(1);
            int layers = weights.GetLength(2);
            if (width <= 0 || height <= 0 || (uint)layer >= (uint)layers) return 0f;

            float fx = (worldX - originX) / sizeX * width - .5f;
            float fz = (worldZ - originZ) / sizeZ * height - .5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, width - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, height - 1);
            int x1 = Mathf.Min(x0 + 1, width - 1);
            int z1 = Mathf.Min(z0 + 1, height - 1);
            float tx = Mathf.Clamp01(fx - x0);
            float tz = Mathf.Clamp01(fz - z0);

            float c00 = weights[z0, x0, layer];
            float c10 = weights[z0, x1, layer];
            float c01 = weights[z1, x0, layer];
            float c11 = weights[z1, x1, layer];
            float c0 = c00 + (c10 - c00) * tx;
            float c1 = c01 + (c11 - c01) * tx;
            float val = c0 + (c1 - c0) * tz;
            return float.IsFinite(val) ? Mathf.Clamp01(val) : 0f;
        }

        internal readonly struct PatchGeometry
        {
            internal readonly Vector3[] Vertices;
            internal readonly Vector3[] Normals;
            internal readonly Color[] Colors;
            internal readonly int[] Triangles;
            internal readonly float PeakMask;

            internal PatchGeometry(Vector3[] vertices, Vector3[] normals, Color[] colors, int[] triangles, float peakMask)
            {
                Vertices = vertices;
                Normals = normals;
                Colors = colors;
                Triangles = triangles;
                PeakMask = peakMask;
            }
        }

        internal static PatchGeometry BuildPatchGeometry(float[,,] surfaceWeights, int rockLayer,
            Vector3 terrainOrigin, Vector3 terrainSize,
            Func<float, float, float> sampleHeight, Func<float, float, Vector3> sampleNormal)
        {
            FootprintWorldBounds(out float minX, out float maxX, out float minZ, out float maxZ);
            int cols = Mathf.RoundToInt((maxX - minX) / GridStep) + 1;
            int rows = Mathf.RoundToInt((maxZ - minZ) / GridStep) + 1;
            if (cols < 2 || rows < 2)
                return new PatchGeometry(Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Color>(), Array.Empty<int>(), 0f);

            var gridMask = new float[rows, cols];
            float peak = 0f;
            for (int r = 0; r < rows; r++)
            {
                float wz = minZ + r * GridStep;
                for (int c = 0; c < cols; c++)
                {
                    float wx = minX + c * GridStep;
                    float footprint = SampleFootprint01(wx, wz);
                    if (footprint <= 0f) continue;
                    float rockWeight = SampleAlphamapBilinear(surfaceWeights, rockLayer,
                        terrainOrigin.x, terrainOrigin.z, terrainSize.x, terrainSize.z, wx, wz);
                    float mask = footprint * RockGate01(rockWeight);
                    gridMask[r, c] = mask;
                    if (mask > peak) peak = mask;
                }
            }

            if (peak < MinPeakMask)
                return new PatchGeometry(Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Color>(), Array.Empty<int>(), peak);

            var indexMap = new int[rows, cols];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    indexMap[r, c] = -1;

            var verts = new List<Vector3>(256);
            var norms = new List<Vector3>(256);
            var colsList = new List<Color>(256);
            var tris = new List<int>(512);

            int EmitVertex(int r, int c)
            {
                int existing = indexMap[r, c];
                if (existing >= 0) return existing;
                float wx = minX + c * GridStep;
                float wz = minZ + r * GridStep;
                float wy = sampleHeight(wx, wz);
                Vector3 n = sampleNormal(wx, wz);
                n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.up;
                int id = verts.Count;
                verts.Add(new Vector3(wx, wy, wz) + n * NormalLift);
                norms.Add(n);
                colsList.Add(new Color(1f, 1f, 1f, gridMask[r, c]));
                indexMap[r, c] = id;
                return id;
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    float m00 = gridMask[r, c];
                    float m10 = gridMask[r, c + 1];
                    float m01 = gridMask[r + 1, c];
                    float m11 = gridMask[r + 1, c + 1];
                    if (m00 > 0f || m01 > 0f || m11 > 0f)
                    {
                        tris.Add(EmitVertex(r, c));
                        tris.Add(EmitVertex(r + 1, c));
                        tris.Add(EmitVertex(r + 1, c + 1));
                    }
                    if (m00 > 0f || m11 > 0f || m10 > 0f)
                    {
                        tris.Add(EmitVertex(r, c));
                        tris.Add(EmitVertex(r + 1, c + 1));
                        tris.Add(EmitVertex(r, c + 1));
                    }
                }
            }

            return new PatchGeometry(verts.ToArray(), norms.ToArray(), colsList.ToArray(), tris.ToArray(), peak);
        }

        internal static ValleyWetRockSheen TryCreate(Transform parent, Terrain terrain, float[,,] surfaceWeights,
            int rockLayerIndex, PrototypeValleyWeather weatherSystem)
        {
            if (parent == null || terrain == null || terrain.terrainData == null || surfaceWeights == null
                || weatherSystem == null || parent.Find(ObjectName) != null)
                return null;

            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            if ((origin - ValleyTrailLayout.TerrainOrigin).sqrMagnitude > .0001f
                || (size - ValleyTrailLayout.TerrainSize).sqrMagnitude > .0001f
                || (parent.lossyScale - Vector3.one).sqrMagnitude > .0001f
                || Quaternion.Angle(parent.rotation, Quaternion.identity) > .01f)
                return null;

            TerrainLayer[] layers = data.terrainLayers;
            if (layers == null || (uint)rockLayerIndex >= (uint)layers.Length) return null;
            TerrainLayer rockLayer = layers[rockLayerIndex];
            if (rockLayer == null || !string.Equals(rockLayer.name, "ValleyRock", StringComparison.Ordinal)) return null;

            Shader shader = Resources.Load<Shader>(ShaderResourceName) ?? Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported) return null;

            PatchGeometry geo = BuildPatchGeometry(
                surfaceWeights,
                rockLayerIndex,
                origin,
                size,
                (wx, wz) => terrain.SampleHeight(new Vector3(wx, 0f, wz)) + origin.y,
                (wx, wz) => data.GetInterpolatedNormal((wx - origin.x) / size.x, (wz - origin.z) / size.z));
            if (geo.Vertices.Length == 0 || geo.Triangles.Length == 0) return null;

            var mesh = new Mesh { name = ObjectName, hideFlags = HideFlags.DontSave };
            mesh.vertices = geo.Vertices;
            mesh.normals = geo.Normals;
            mesh.colors = geo.Colors;
            mesh.triangles = geo.Triangles;
            mesh.RecalculateBounds();

            var mat = new Material(shader) { name = ObjectName + " (runtime)", hideFlags = HideFlags.DontSave };
            if (rockLayer.diffuseTexture != null) mat.SetTexture(RockAlbedoId, rockLayer.diffuseTexture);
            if (rockLayer.normalMapTexture != null) mat.SetTexture(BumpMapId, rockLayer.normalMapTexture);
            float tileX = rockLayer.tileSize.x > .01f ? rockLayer.tileSize.x : 6.8f;
            float tileZ = rockLayer.tileSize.y > .01f ? rockLayer.tileSize.y : 6.8f;
            mat.SetVector(TileScaleOffsetId, new Vector4(
                1f / tileX,
                1f / tileZ,
                -origin.x / tileX + rockLayer.tileOffset.x,
                -origin.z / tileZ + rockLayer.tileOffset.y));
            mat.SetFloat(NormalScaleId, rockLayer.normalMapTexture != null ? rockLayer.normalScale * WetNormalFactor : 0f);
            mat.SetFloat(WetnessId, 0f);

            var node = new GameObject(ObjectName) { hideFlags = HideFlags.DontSave };
            node.transform.SetParent(parent, true);
            node.layer = terrain.gameObject.layer;

            MeshFilter filter = node.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.enabled = false; // Dry at start: zero draw call, exact stock terrain.

            ValleyWetRockSheen sheen = node.AddComponent<ValleyWetRockSheen>();
            sheen.weather = weatherSystem;
            sheen.view = renderer;
            sheen.mesh = mesh;
            sheen.material = mat;
            sheen.block = new MaterialPropertyBlock();
            sheen.activeTriangleCount = geo.Triangles.Length / 3;
            sheen.lastPublishedWetness = 0f;
            return sheen;
        }

        private void LateUpdate()
        {
            if (view == null || block == null) return;
            float target = weather != null && weather.isActiveAndEnabled
                ? ResolveWetness01(weather.Model.Intensity01)
                : 0f;
            ApplyWetness(target);
        }

        private void ApplyWetness(float target)
        {
            if (target <= 0f)
            {
                if (view.enabled) view.enabled = false;
                if (lastPublishedWetness != 0f)
                {
                    block.SetFloat(WetnessId, 0f);
                    view.SetPropertyBlock(block);
                    lastPublishedWetness = 0f;
                }
                return;
            }

            if (!view.enabled) view.enabled = true;
            if (Mathf.Abs(target - lastPublishedWetness) > PublishEpsilon || lastPublishedWetness <= 0f)
            {
                block.SetFloat(WetnessId, target);
                view.SetPropertyBlock(block);
                lastPublishedWetness = target;
            }
        }

        private void OnDisable()
        {
            if (view != null) view.enabled = false;
            if (view != null && block != null && lastPublishedWetness != 0f)
            {
                block.SetFloat(WetnessId, 0f);
                view.SetPropertyBlock(block);
            }
            lastPublishedWetness = 0f;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        private static double Taper(double value, double core, double blend)
        {
            if (value <= core) return 1d;
            if (value >= core + blend) return 0d;
            double t = (value - core) / blend;
            return 1d - t * t * (3d - 2d * t);
        }
    }
}
