using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Optional crouch passage under a fallen pine near (-36, -92). ValleyDeadfallArt builds and owns the meshes;
    // this only checks the site and that art, then makes the three visible solid meshes collide. It runs once in
    // the course's Awake and does no per-frame work. Any failed check hides and destroys the whole root.
    internal static class ValleyDeadfallSite
    {
        private const string RootName = ValleyDeadfallArt.RootName;
        private static readonly string[] SolidParts =
            { ValleyDeadfallArt.TrunkName, ValleyDeadfallArt.WestName, ValleyDeadfallArt.EastName };
        private static readonly Vector3 Origin = new(-36f, 29f, -92f);
        private const float Yaw = 351.18f;

        // Root-local metres: x along the trunk (east), z along the passage (north), y from Origin.y.
        private const float ApertureHalf = 1.10f;                    // no support vertex inside; the trunk alone spans it
        private const float DesignUnderside = ValleyDeadfallArt.MinimumTrunkY, UndersideTol = .03f;
        private const float MinClear = 1.63f, MaxClear = 1.90f;      // crouched 1.45 + 2 skins + 2 cm; standing never fits
        private const float LaneHalf = .60f;                         // crouched capsule centres inside the aperture
        private const float ApproachHalf = 3.1f;                     // 6.2 m dry, walkable lanes through and around
        private const float BypassX = -3.75f, BypassGap = .25f;      // west lane; nothing drawn within capsule + gap
        private const float FootprintMargin = .55f;                  // capsule radius + 5 cm, for the protected-site test
        private const float GroundStep = .1f, LaneStep = .25f, FootprintStep = .5f;
        private const float MatchTol = .01f;

        internal static bool TryBuild(Transform scenery, Terrain terrain, TerrainCollider floor, CharacterController hiker,
            Material campMaterial, Func<Vector3, float, bool> isProtected, Func<float, float, bool> isWater)
        {
            if (scenery == null || terrain == null || floor == null || hiker == null || campMaterial == null
                || isProtected == null || isWater == null || terrain.terrainData == null
                || floor.terrainData != terrain.terrainData || scenery.Find(RootName) != null
                || (scenery.lossyScale - Vector3.one).sqrMagnitude > .0001f
                || Quaternion.Angle(scenery.rotation, Quaternion.identity) > .01f
                || (terrain.transform.position - ValleyTrailLayout.TerrainOrigin).sqrMagnitude > .0001f
                || (terrain.terrainData.size - ValleyTrailLayout.TerrainSize).sqrMagnitude > .0001f
                || terrain.terrainData.heightmapResolution != 513
                || !HikerMatches(hiker)) return false;

            Quaternion rotation = Quaternion.Euler(0f, Yaw, 0f);
            // Dry preflight before anything exists: both lanes dry, walkable and free of existing solids.
            if (!LanesClear(floor, hiker, rotation, isWater)) return false;

            if (!ValleyDeadfallArt.TryBuild(scenery, Origin, Yaw, campMaterial, out GameObject root) || root == null)
            {
                Discard(root);
                return false;
            }
            root.SetActive(false); // nothing draws or collides until every check has passed
            float minClear = Mathf.Max(MinClear, PrototypeWalker.CrouchHeight + 2f * hiker.skinWidth + .02f);
            if (!ArtFits(root, scenery, rotation, out MeshFilter[] solids, out Bounds drawn, out float underside,
                    out float zMin, out float zMax)
                || !FootprintClear(root.transform, drawn, isProtected)
                || !ClearanceFits(floor, rotation, Origin.y + underside, zMin, zMax, minClear))
            {
                Discard(root);
                return false;
            }

            var colliders = new MeshCollider[solids.Length];
            for (int i = 0; i < solids.Length; i++)
            {
                GameObject part = solids[i].gameObject;
                part.layer = 0; // Default: seen by the walker's headroom guard and the F9 preflight
                MeshCollider solid = part.AddComponent<MeshCollider>(); // default cooking: welded, cleaned
                solid.convex = false;
                solid.sharedMesh = solids[i].sharedMesh;
                colliders[i] = solid;
            }
            root.SetActive(true);
            // Awake can run before the next physics tick; the immediate checks must observe the final transforms.
            Physics.SyncTransforms();
            if (!CollidersMatch(colliders, solids, Origin.y + underside, (zMin + zMax) * .5f, rotation))
            {
                Discard(root);
                return false;
            }
            return true;
        }

        private static void Discard(GameObject root)
        {
            if (root == null) return;
            root.SetActive(false); // leaves physics and rendering now; destroyed at end of frame with its meshes
            UnityEngine.Object.Destroy(root);
        }

        private static bool HikerMatches(CharacterController c) =>
            Mathf.Abs(c.height - 2f) < .01f && Mathf.Abs(c.radius - .5f) < .01f
            && (c.center - Vector3.up).sqrMagnitude < .0001f && c.skinWidth > 0f && c.skinWidth <= .081f
            && c.stepOffset < PrototypeWalker.CrouchHeight - 2f * c.radius
            && !Physics.GetIgnoreLayerCollision(c.gameObject.layer, 0)
            && c.slopeLimit > 0f && c.slopeLimit < 90f
            && (c.transform.lossyScale - Vector3.one).sqrMagnitude < 1e-6f;

        private static Vector3 World(Quaternion rotation, float x, float z) => Origin + rotation * new Vector3(x, 0f, z);

        private static bool Ground(TerrainCollider floor, Vector3 p, out RaycastHit hit) =>
            floor.Raycast(new Ray(new Vector3(p.x, Origin.y + 60f, p.z), Vector3.down), out hit, 120f);

        private static bool LanesClear(TerrainCollider floor, CharacterController hiker, Quaternion rotation,
            Func<float, float, bool> isWater)
        {
            float walkable = Mathf.Cos(hiker.slopeLimit * Mathf.Deg2Rad);
            float r = hiker.radius, probe = r - hiker.skinWidth - .02f;
            for (float z = -ApproachHalf; z <= ApproachHalf + .001f; z += LaneStep)
            {
                for (int lane = 0; lane < 4; lane++)
                {
                    float x = lane == 3 ? BypassX : (lane - 1) * LaneHalf;
                    Vector3 p = World(rotation, x, z);
                    if (isWater(p.x, p.z) || !Ground(floor, p, out RaycastHit hit) || hit.normal.y < walkable
                        || ValleyTrailLayout.IsSubmergedCreekSupport(hit.point)) return false;
                    // A standing capsule on either lane, against every solid already in the scene (no deadfall yet).
                    Vector3 feet = hit.point + Vector3.up * .10f;
                    if (Physics.CheckCapsule(feet + Vector3.up * r, feet + Vector3.up * (hiker.height - r), probe,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
                }
            }
            return true;
        }

        private static bool ArtFits(GameObject root, Transform scenery, Quaternion rotation, out MeshFilter[] solids,
            out Bounds drawn, out float underside, out float zMin, out float zMax)
        {
            solids = new MeshFilter[SolidParts.Length];
            drawn = default;
            underside = float.PositiveInfinity;
            zMin = float.PositiveInfinity;
            zMax = float.NegativeInfinity;
            Transform t = root.transform;
            if (root.name != RootName || t.parent != scenery || !root.TryGetComponent(out ValleyDeadfallArt _)
                || (t.position - Origin).sqrMagnitude > 1e-6f || Quaternion.Angle(t.rotation, rotation) > .01f
                || (t.lossyScale - Vector3.one).sqrMagnitude > 1e-6f
                || root.GetComponentsInChildren<Collider>(true).Length != 0
                || root.GetComponentsInChildren<Rigidbody>(true).Length != 0) return false;

            for (int i = 0; i < SolidParts.Length; i++)
            {
                Transform part = t.Find(SolidParts[i]);
                if (part == null || part.parent != t || !part.TryGetComponent(out solids[i])
                    || !part.TryGetComponent(out MeshRenderer view) || !view.enabled) return false;
            }

            var vertices = new List<Vector3>();
            bool any = false, trunkSpans = false;
            Matrix4x4 toRoot = t.worldToLocalMatrix;
            // Solid parts first, then every other drawn mesh (the visual-only stubs) for the visible envelope.
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                int solid = Array.IndexOf(solids, filter);
                if (mesh == null || !mesh.isReadable || mesh.vertexCount < 4) return false;
                Vector3 s = filter.transform.lossyScale;
                if (!(s.x > 0f && s.y > 0f && s.z > 0f)) return false;
                if (solid >= 0)
                {
                    long indices = 0;
                    for (int m = 0; m < mesh.subMeshCount; m++)
                    {
                        if (mesh.GetTopology(m) != MeshTopology.Triangles) return false;
                        indices += mesh.GetIndexCount(m);
                    }
                    if (indices < 3) return false;
                }
                mesh.GetVertices(vertices);
                Matrix4x4 m2r = toRoot * filter.transform.localToWorldMatrix;
                float westMost = float.PositiveInfinity, eastMost = float.NegativeInfinity;
                foreach (Vector3 v in vertices)
                {
                    Vector3 p = m2r.MultiplyPoint3x4(v);
                    if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z)) return false;
                    if (!any) { drawn = new Bounds(p, Vector3.zero); any = true; }
                    else drawn.Encapsulate(p);
                    westMost = Mathf.Min(westMost, p.x);
                    eastMost = Mathf.Max(eastMost, p.x);
                    if (solid == 0 && Mathf.Abs(p.x) <= ApertureHalf)
                    {
                        underside = Mathf.Min(underside, p.y);
                        zMin = Mathf.Min(zMin, p.z);
                        zMax = Mathf.Max(zMax, p.z);
                    }
                    if (solid > 0 && Mathf.Abs(p.x) < ApertureHalf) return false; // no support inside the aperture
                }
                if (solid == 0) trunkSpans = westMost < -ApertureHalf && eastMost > ApertureHalf;
                if (solid == 1 && !(eastMost <= -ApertureHalf)) return false;   // west stone stays west
                if (solid == 2 && !(westMost >= ApertureHalf)) return false;    // east stone stays east
            }
            if (!any || !trunkSpans || !(Mathf.Abs(underside - DesignUnderside) <= UndersideTol)) return false;

            // Nothing drawn hangs below the solid underside inside the aperture, or reaches the west lane.
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                filter.sharedMesh.GetVertices(vertices);
                Matrix4x4 m2r = toRoot * filter.transform.localToWorldMatrix;
                foreach (Vector3 v in vertices)
                {
                    Vector3 p = m2r.MultiplyPoint3x4(v);
                    if (Mathf.Abs(p.x) <= ApertureHalf && p.y < underside - .005f) return false;
                }
            }
            return drawn.min.x >= BypassX + .5f + BypassGap;
        }

        // Every point of the drawn footprint, widened by a capsule radius, stays off the route corridors, the creek
        // guidance, the trailhead station, the lookout and the camp (the course's portable-shelter test).
        private static bool FootprintClear(Transform root, Bounds drawn, Func<Vector3, float, bool> isProtected)
        {
            for (float x = drawn.min.x; ; x = Mathf.Min(x + FootprintStep, drawn.max.x))
            {
                for (float z = drawn.min.z; ; z = Mathf.Min(z + FootprintStep, drawn.max.z))
                {
                    if (isProtected(root.TransformPoint(new Vector3(x, 0f, z)), FootprintMargin)) return false;
                    if (z >= drawn.max.z) break;
                }
                if (x >= drawn.max.x) break;
            }
            return true;
        }

        // Real TerrainCollider ground under the trunk's aperture span only: crouched passes with a 2 cm head margin,
        // a standing hiker never fits.
        private static bool ClearanceFits(TerrainCollider floor, Quaternion rotation, float undersideY, float zMin,
            float zMax, float minClear)
        {
            if (!(zMax > zMin)) return false;
            float gMax = float.NegativeInfinity, gMin = float.PositiveInfinity;
            for (float x = -ApertureHalf; x <= ApertureHalf + .001f; x += GroundStep)
            {
                for (float z = zMin; ; z = Mathf.Min(z + GroundStep, zMax))
                {
                    if (!Ground(floor, World(rotation, x, z), out RaycastHit hit)) return false;
                    gMax = Mathf.Max(gMax, hit.point.y);
                    gMin = Mathf.Min(gMin, hit.point.y);
                    if (z >= zMax) break;
                }
            }
            return undersideY - gMax >= minClear && undersideY - gMin <= MaxClear;
        }

        // Joint check on the live colliders: same meshes, and both a downward (F9) and an
        // upward (head) ray at the aperture centre meet the trunk itself, not lower than its drawn underside.
        private static bool CollidersMatch(MeshCollider[] colliders, MeshFilter[] solids, float undersideY, float zMid,
            Quaternion rotation)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                MeshCollider c = colliders[i];
                if (c == null || c.sharedMesh != solids[i].sharedMesh || c.convex || c.isTrigger || !c.enabled
                    || c.attachedRigidbody != null || c.bounds.size.sqrMagnitude < .01f) return false;
            }
            Vector3 centre = World(rotation, 0f, zMid);
            const int mask = Physics.DefaultRaycastLayers;
            if (!Physics.Raycast(new Vector3(centre.x, undersideY + 4f, centre.z), Vector3.down, out RaycastHit top,
                    8f, mask, QueryTriggerInteraction.Ignore)
                || top.collider != colliders[0] || top.collider.GetComponentInParent<ValleyDeadfallArt>() == null)
                return false;
            if (!Physics.Raycast(new Vector3(centre.x, undersideY - 1f, centre.z), Vector3.up, out RaycastHit head,
                    1.5f, mask, QueryTriggerInteraction.Ignore)
                || head.collider != colliders[0] || head.point.y < undersideY - MatchTol) return false;
            return true;
        }
    }
}
