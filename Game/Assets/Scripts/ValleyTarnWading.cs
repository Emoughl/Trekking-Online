using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Horizontal resistance only where the existing, rendered tarn covers the hiker's actual nearby terrain floor.
    // The baked water mesh is a flat radial disc, with its final 72 vertices tracing the rendered rim in order.
    internal sealed class ValleyTarnWading
    {
        internal const float NeutralDepth = .03f;
        internal const float FullDepth = .20f;
        internal const float MinSpeedFactor = .72f;
        private const int RimCount = 72;
        private const int TarnVertexCount = 1 + 14 * RimCount;

        private readonly TerrainCollider floor;
        private readonly MeshFilter meshFilter;
        private readonly MeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly Matrix4x4 meshToWorld;
        private readonly Vector2[] rim;
        private readonly Bounds waterBounds;

        private ValleyTarnWading(TerrainCollider floor, MeshFilter filter, MeshRenderer renderer, Mesh mesh,
            Matrix4x4 meshToWorld, Vector2[] rim, Bounds bounds)
        {
            this.floor = floor;
            meshFilter = filter;
            this.renderer = renderer;
            this.mesh = mesh;
            this.meshToWorld = meshToWorld;
            this.rim = rim;
            waterBounds = bounds;
        }

        internal static ValleyTarnWading FromScene(TerrainCollider floor, Transform tarn)
        {
            if (floor == null || tarn == null || floor.gameObject.scene != tarn.gameObject.scene
                || !tarn.TryGetComponent(out MeshFilter filter) || !tarn.TryGetComponent(out MeshRenderer view))
                return null;
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || mesh.name != "ValleyTarn" || !mesh.isReadable || mesh.vertexCount != TarnVertexCount)
                return null;

            Vector3[] vertices = mesh.vertices; // one startup read of the already-baked 1009-vertex mesh, not a new mesh
            Matrix4x4 matrix = tarn.localToWorldMatrix;
            Vector3 center = matrix.MultiplyPoint3x4(vertices[0]);
            Vector3 authoredCenter = new(ValleyTrailLayout.TarnCenter.x, ValleyTrailLayout.TarnLevel, ValleyTrailLayout.TarnCenter.y);
            if (!((center - authoredCenter).sqrMagnitude < .0004f)) return null; // moved/unrecognized water is not a tarn

            var bounds = new Bounds(center, Vector3.zero);
            var rim = new Vector2[RimCount];
            for (int i = 0; i < RimCount; i++)
            {
                Vector3 point = matrix.MultiplyPoint3x4(vertices[TarnVertexCount - RimCount + i]);
                if (!float.IsFinite(point.x) || !float.IsFinite(point.z) || !(Mathf.Abs(point.y - center.y) < .002f))
                    return null;
                rim[i] = new Vector2(point.x, point.z);
                bounds.Encapsulate(point);
            }
            // The real mesh must have one convex flat rim. Fail closed if replaced or reflected instead of using a box.
            for (int i = 0; i < RimCount; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % RimCount];
                if (!(Side(a, b, center.x, center.z) > 0f)) return null;
                for (int j = 0; j < RimCount; j++)
                    if (j != i && j != (i + 1) % RimCount && Side(a, b, rim[j].x, rim[j].y) <= 0f) return null;
            }
            return new ValleyTarnWading(floor, filter, view, mesh, matrix, rim, bounds);
        }

        internal TerrainCollider PhysicalFloor => floor;
        internal float AuthoredWaterY => waterBounds.center.y;
        internal bool HasExactLakeMaterial
        {
            get
            {
                Material material = renderer != null ? renderer.sharedMaterial : null;
                return material != null && material.shader != null && material.shader.isSupported && material.shader.name == "Trekking/Creek"
                    && material.HasProperty("_Lake") && material.GetFloat("_Lake") >= .99f;
            }
        }

        private bool InRimBounds(float x, float z)
        {
            Vector3 lo = waterBounds.min, hi = waterBounds.max;
            return x >= lo.x && x <= hi.x && z >= lo.z && z <= hi.z;
        }

        // The pinned original rim can protect historical standing snapshots even if its render is temporarily hidden.
        internal bool ContainsAuthoredFootprint(float x, float z) => InRimBounds(x, z) && Contains(rim, x, z);

        internal bool TryGetRenderedSurface(float x, float z, out float waterY)
        {
            waterY = float.NaN;
            if (!InRimBounds(x, z)
                || renderer == null || !renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy
                || meshFilter == null || meshFilter.sharedMesh != mesh || !meshFilter.transform.localToWorldMatrix.Equals(meshToWorld)
                || floor == null || !floor.enabled || !Contains(rim, x, z)) return false;
            waterY = AuthoredWaterY;
            return true;
        }

        internal bool TrySampleDepth(Vector3 sole, out float depth)
        {
            depth = 0f;
            // Leave dry trails and other courses at their stock cost; no extra physics query outside the tarn.
            if (!(sole.y < AuthoredWaterY + .36f) || !TryGetRenderedSurface(sole.x, sole.z, out float waterY))
                return false;

            // Current groundedness is required by the caller. This short downward ray additionally rejects another
            // nearer floor/deck, a steep wall and distant ground while the hiker is above/overhanging the tarn.
            if (!Physics.Raycast(sole + Vector3.up * .35f, Vector3.down, out RaycastHit hit, .71f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider != floor
                || !AcceptNearSupport(sole.y, hit.point.y, hit.normal.y)) return false;
            float waterDepth = waterY - hit.point.y;
            if (!(waterDepth > 0f)) return false;
            depth = waterDepth;
            return true;
        }

        internal static bool AcceptNearSupport(float sole, float ground, float normalY) =>
            float.IsFinite(sole) && float.IsFinite(ground) && normalY >= .7071f && normalY <= 1.001f
            && ground <= sole + .12f && ground >= sole - .36f;

        internal static float SpeedFactor(float depth)
        {
            if (!float.IsFinite(depth) || depth <= NeutralDepth) return 1f;
            if (depth >= FullDepth) return MinSpeedFactor;
            float t = (depth - NeutralDepth) / (FullDepth - NeutralDepth);
            return 1f - (1f - MinSpeedFactor) * (t * t * (3f - 2f * t));
        }

        internal static bool Contains(Vector2[] rim, float x, float z)
        {
            for (int i = 0; i < rim.Length; i++)
                if (!(Side(rim[i], rim[(i + 1) % rim.Length], x, z) >= 0f)) return false;
            return true;
        }

        private static float Side(Vector2 a, Vector2 b, float x, float z) =>
            (b.x - a.x) * (z - a.y) - (b.y - a.y) * (x - a.x);
    }
}
