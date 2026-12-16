using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Optional timber footbridge over the game creek, west of camp, as a short out-and-back side path off the Gentle
    // trail (GDD v0.3 §27 VT-WATER). Game landmark only: no structural or real-world construction claim. Built at runtime
    // from Timber.mat and box geometry; terrain, creek, routes, checkpoints and the existing bank refill stay unchanged.
    //
    // Axis is world +X at z = DeckZ. Visible deck x 62.323 to 82.323, top 29.65 (water 27.57). The timber runs on, flat,
    // into both banks as sills until the ground rises over it (west from x ~61.85, east from ~82.85), so the walker
    // leaves the deck straight onto the rising terrain (22-31 deg) and never meets an exposed lip. One continuous deck
    // collider (plank top to beam underside) and one collider per rail; the rails stop short of the deck ends, so both
    // ends stay fully open.
    internal static class ValleyCreekBridge
    {
        public const float DeckZ = -70.5f;
        public const float DeckWestX = 62.323f;
        public const float DeckEastX = 82.323f;
        public const float DeckTopY = 29.65f;
        public const float HalfWidth = 1.2f;
        public const float SillWestX = 61.35f;
        public const float SillEastX = 83.30f;
        private const float PlankBottomY = 29.55f;
        private const float BeamBottomY = 29.27f;
        private const float BeamZ = .85f;
        private const float RailZ = 1.13f;
        private const float RailWestX = 62.55f;
        private const float RailEastX = 82.10f;
        private const float RailTopY = DeckTopY + 1.05f;
        private static readonly float[] BentX = { 64.0f, 80.6f }; // dry shoulders above water, outside the bank dressing

        // Expected site (6733bb4 terrain and ValleyTrailLayout creek). If either moves, the bridge is not built.
        private const float ExpectedCreekX = 72.323f;
        private const float ExpectedWaterY = 27.569f;

        // Standing on the deck or a sill: inside the timber footprint (plus a capsule radius) and at deck height. A hiker
        // below the deck (in the channel, on the banks) is not matched.
        public static bool IsOnDeck(Vector3 p) =>
            p.x >= SillWestX - .5f && p.x <= SillEastX + .5f && Mathf.Abs(p.z - DeckZ) <= HalfWidth + .5f
            && p.y >= DeckTopY - .6f && p.y <= DeckTopY + 1.5f;

        // Site check against the real terrain: creek where expected, no ground through the deck, open headroom under
        // the span between the bents, and both banks rising over the deck before the sill ends (sills buried, never proud).
        public static bool SiteIsClear(Terrain terrain)
        {
            if (terrain == null || terrain.terrainData == null || !ValleyTrailLayout.HasCreek(DeckZ)) return false;
            if (Mathf.Abs(ValleyTrailLayout.CreekCenterX(DeckZ) - ExpectedCreekX) > .05f
                || Mathf.Abs(ValleyTrailLayout.CreekWaterY(DeckZ) - ExpectedWaterY) > .05f) return false;
            for (float z = DeckZ - HalfWidth; z <= DeckZ + HalfWidth + .001f; z += .2f)
            {
                if (Ground(terrain, SillWestX, z) < DeckTopY + .05f || Ground(terrain, SillEastX, z) < DeckTopY + .05f) return false;
                // No ground through the walking surface anywhere on the deck (the beam ends may bear on the banks).
                for (float x = DeckWestX; x <= DeckEastX + .001f; x += .25f)
                {
                    if (Ground(terrain, x, z) > DeckTopY - .02f) return false;
                }
                // Open headroom under the span between the trestle bents.
                for (float x = BentX[0]; x <= BentX[1] + .001f; x += .25f)
                {
                    if (Ground(terrain, x, z) > BeamBottomY - .3f) return false;
                }
            }
            return true;
        }

        public static void Build(Transform parent, Material timber, Terrain terrain, List<Mesh> owned)
        {
            var root = new GameObject("Creek Footbridge");
            root.transform.SetParent(parent, false);
            var mesh = new BoxMesh();

            // Planks across the deck with thin gaps; sills are solid timber blocks into each bank.
            const float plank = .26f, gap = .025f;
            for (float x = DeckWestX; x < DeckEastX - .01f; x += plank + gap)
                mesh.Box(x, Mathf.Min(x + plank, DeckEastX), PlankBottomY, DeckTopY, DeckZ - HalfWidth, DeckZ + HalfWidth);
            mesh.Box(SillWestX, DeckWestX, BeamBottomY, DeckTopY, DeckZ - HalfWidth, DeckZ + HalfWidth);
            mesh.Box(DeckEastX, SillEastX, BeamBottomY, DeckTopY, DeckZ - HalfWidth, DeckZ + HalfWidth);
            foreach (float side in new[] { -1f, 1f })
            {
                float bz = DeckZ + side * BeamZ, rz = DeckZ + side * RailZ;
                mesh.Box(DeckWestX - .5f, DeckEastX + .5f, BeamBottomY, PlankBottomY, bz - .11f, bz + .11f); // beam
                int posts = 9;
                for (int i = 0; i < posts; i++)
                {
                    float px = Mathf.Lerp(RailWestX, RailEastX, i / (posts - 1f));
                    mesh.Box(px - .05f, px + .05f, DeckTopY, RailTopY - .02f, rz - .05f, rz + .05f);
                }
                mesh.Box(RailWestX - .05f, RailEastX + .05f, RailTopY - .09f, RailTopY, rz - .045f, rz + .045f); // top rail
                mesh.Box(RailWestX, RailEastX, DeckTopY + .47f, DeckTopY + .53f, rz - .035f, rz + .035f); // mid rail
                foreach (float x in BentX)
                {
                    float foot = Ground(terrain, x, bz) - .25f; // bedded into the dry shoulder
                    mesh.Box(x - .09f, x + .09f, foot, BeamBottomY - .2f, bz - .09f, bz + .09f);
                }
            }
            foreach (float x in BentX) mesh.Box(x - .11f, x + .11f, BeamBottomY - .2f, BeamBottomY, DeckZ - 1.05f, DeckZ + 1.05f); // cap

            Mesh built = mesh.ToMesh("CreekFootbridge");
            owned.Add(built);
            var visual = new GameObject("Footbridge Timber");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = built;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = timber;
            renderer.shadowCastingMode = ShadowCastingMode.On;

            // Physics matches the walked timber: plank top exactly at DeckTopY, continuous over sills and beams.
            Collider(root.transform, "Deck Collider", new Vector3((SillWestX + SillEastX) * .5f, (BeamBottomY + DeckTopY) * .5f, DeckZ),
                new Vector3(SillEastX - SillWestX, DeckTopY - BeamBottomY, HalfWidth * 2f));
            foreach (float side in new[] { -1f, 1f })
            {
                Collider(root.transform, side < 0 ? "South Rail Collider" : "North Rail Collider",
                    new Vector3((RailWestX + RailEastX) * .5f, (DeckTopY + RailTopY) * .5f, DeckZ + side * RailZ),
                    new Vector3(RailEastX - RailWestX + .1f, RailTopY - DeckTopY, .12f));
            }
        }

        // Separate optional geometry for the surveyed return crossing. The original site, mesh and collider code above
        // are deliberately unchanged. These are game-space dimensions, not a walkway construction design.
        private const float ReturnZ = -58f;
        private const float ReturnWest = 66.161f;
        private const float ReturnEast = 85.161f;
        private const float ReturnTop = 30.75f;
        private const float ReturnSillWest = 62.961f;
        private const float ReturnSillEast = 86.561f;
        private const float ReturnBeamY = ReturnTop - .38f;
        private const float ReturnBentWest = 69.861f;
        private const float ReturnBentEast = 81.461f;
        private static readonly Vector2[] ReturnWestWalk =
        {
            new(ReturnWest + .8f, ReturnZ), new(61.961f, ReturnZ), new(54f, -55.75f), new(51.44507f, -51.034424f)
        };
        private static readonly Vector2[] ReturnEastWalk =
        {
            new(ReturnEast - .8f, ReturnZ), new(87.561f, ReturnZ), new(83.823f, DeckZ)
        };

        internal static bool IsOnReturnDeck(Vector3 p) =>
            p.x >= ReturnSillWest - .5f && p.x <= ReturnSillEast + .5f && Mathf.Abs(p.z - ReturnZ) <= HalfWidth + .5f
            && p.y >= ReturnTop - .6f && p.y <= ReturnTop + 1.5f;

        internal static bool ReturnSiteIsClear(Terrain terrain, CharacterController hiker, Vector3[] originalGentle)
        {
            if (terrain == null || terrain.terrainData == null || hiker == null ||
                !terrain.TryGetComponent(out TerrainCollider ground) || !ground.enabled || ground.terrainData != terrain.terrainData ||
                !ValleyTrailLayout.HasCreek(ReturnZ) ||
                Mathf.Abs(ValleyTrailLayout.CreekCenterX(ReturnZ) - 75.661f) > .05f ||
                Mathf.Abs(ValleyTrailLayout.CreekWaterY(ReturnZ) - 28.975f) > .05f)
                return false;
            Vector3 scale = hiker.transform.lossyScale;
            float radius = hiker.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float height = hiker.height * Mathf.Abs(scale.y);
            float corridor = radius + .20f;
            // Meet the current capsule and retain a safety margin against its real slope and step limits.
            float slope = Mathf.Min(37f, hiker.slopeLimit - 5f);
            float step = Mathf.Min(.15f, hiker.stepOffset * .5f);
            if (!(radius >= .30f && corridor <= .85f && height >= 2f * radius && height <= 2.5f &&
                slope >= 25f && step >= .08f)) return false;
            bool existingTie = false;
            if (originalGentle != null)
            {
                Vector2 tie = ReturnWestWalk[ReturnWestWalk.Length - 1];
                foreach (Vector3 oldPoint in originalGentle)
                    if ((new Vector2(oldPoint.x, oldPoint.z) - tie).sqrMagnitude < .25f)
                    {
                        existingTie = true;
                        break;
                    }
            }
            if (!existingTie) return false;
            // A visible plank must stay clear, sills bury at both ends, and the middle must stay above creek/bed.
            for (float z = ReturnZ - HalfWidth; z <= ReturnZ + HalfWidth + .001f; z += .2f)
            {
                if (Ground(terrain, ReturnSillWest, z) < ReturnTop + .05f ||
                    Ground(terrain, ReturnSillEast, z) < ReturnTop + .05f ||
                    ReturnTop - ValleyTrailLayout.CreekWaterY(z) < 1.5f)
                    return false;
                for (int i = 0; i <= 76; i++)
                    if (Ground(terrain, Mathf.Lerp(ReturnWest, ReturnEast, i / 76f), z) > ReturnTop - .02f)
                        return false;
                for (int i = 0; i <= 48; i++)
                    if (Ground(terrain, Mathf.Lerp(ReturnBentWest, ReturnBentEast, i / 48f), z) > ReturnBeamY - .3f)
                        return false;
            }

            // One spawn-time scene query. Procedural dressing has already been added; only collision-capable obstacles count.
            Physics.SyncTransforms();
            Collider[] hits = new Collider[12];
            return ReturnWalkIsClear(terrain, ground, hiker, ReturnWestWalk, radius, height, corridor, slope, step, hits)
                && ReturnWalkIsClear(terrain, ground, hiker, ReturnEastWalk, radius, height, corridor, slope, step, hits);
        }

        private static bool ReturnWalkIsClear(Terrain terrain, TerrainCollider ground, CharacterController hiker,
            Vector2[] path, float radius, float height, float halfWidth, float slope, float maxStep, Collider[] hits)
        {
            float maxRisePerMeter = Mathf.Tan(slope * Mathf.Deg2Rad);
            float minNormalY = Mathf.Cos(slope * Mathf.Deg2Rad);
            for (int leg = 1; leg < path.Length; leg++)
            {
                Vector2 a = path[leg - 1], b = path[leg], delta = b - a;
                float span = delta.magnitude;
                if (span <= .001f) return false;
                Vector2 normal = new Vector2(-delta.y, delta.x) * (halfWidth / span);
                int steps = Mathf.CeilToInt(span / .18f);
                float permittedRise = Mathf.Min(maxStep, maxRisePerMeter * span / steps);
                for (int lane = -3; lane <= 3; lane++)
                {
                    float previous = 0f;
                    for (int i = 0; i <= steps; i++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, i / (float)steps) + normal * (lane / 3f);
                        float y = Ground(terrain, p.x, p.y);
                        bool deck = p.x >= ReturnSillWest && p.x <= ReturnSillEast && Mathf.Abs(p.y - ReturnZ) <= HalfWidth
                            && y <= ReturnTop;
                        if (deck) y = ReturnTop;
                        else if (!TerrainNormalIsWalkable(terrain, p, minNormalY)) return false;
                        if (!(y >= ValleyTrailLayout.CreekWaterY(p.y) + .25f) ||
                            (i > 0 && Mathf.Abs(y - previous) > permittedRise + .004f)) return false;
                        previous = y;
                        if (lane != 0) continue;
                        // Reserve the hiker's real centerline hull, plus clearance. The surveyed terrain is checked above.
                        Vector3 sole = new Vector3(p.x, y + .08f, p.y);
                        int found = Physics.OverlapCapsuleNonAlloc(sole + Vector3.up * radius,
                            sole + Vector3.up * (height - radius), radius + .04f, hits,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        if (found == hits.Length) return false; // Saturation cannot prove clearance.
                        for (int hit = 0; hit < found; hit++)
                            if (hits[hit] != null && hits[hit] != ground && hits[hit] != hiker)
                                return false;
                    }
                }
            }
            return true;
        }

        private static bool TerrainNormalIsWalkable(Terrain terrain, Vector2 point, float minNormalY)
        {
            Vector3 origin = terrain.transform.position, size = terrain.terrainData.size;
            float u = (point.x - origin.x) / size.x, v = (point.y - origin.z) / size.z;
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f
                && terrain.terrainData.GetInterpolatedNormal(u, v).y >= minNormalY;
        }

        internal static void BuildReturnLink(Transform parent, Material timber, Terrain terrain, List<Mesh> owned)
        {
            var root = new GameObject("Creek Return Footbridge");
            root.transform.SetParent(parent, false);
            var mesh = new BoxMesh();
            const float plank = .26f, gap = .025f, plankBase = ReturnTop - .10f, railTop = ReturnTop + 1.05f;
            for (float x = ReturnWest; x < ReturnEast - .01f; x += plank + gap)
                mesh.Box(x, Mathf.Min(x + plank, ReturnEast), plankBase, ReturnTop, ReturnZ - HalfWidth, ReturnZ + HalfWidth);
            mesh.Box(ReturnSillWest, ReturnWest, ReturnBeamY, ReturnTop, ReturnZ - HalfWidth, ReturnZ + HalfWidth);
            mesh.Box(ReturnEast, ReturnSillEast, ReturnBeamY, ReturnTop, ReturnZ - HalfWidth, ReturnZ + HalfWidth);
            float railWest = ReturnWest + .225f, railEast = ReturnEast - .225f;
            foreach (float side in new[] { -1f, 1f })
            {
                float bz = ReturnZ + side * BeamZ, rz = ReturnZ + side * RailZ;
                mesh.Box(ReturnWest - .5f, ReturnEast + .5f, ReturnBeamY, plankBase, bz - .11f, bz + .11f);
                for (int i = 0; i < 9; i++)
                {
                    float x = Mathf.Lerp(railWest, railEast, i / 8f);
                    mesh.Box(x - .05f, x + .05f, ReturnTop, railTop - .02f, rz - .05f, rz + .05f);
                }
                mesh.Box(railWest - .05f, railEast + .05f, railTop - .09f, railTop, rz - .045f, rz + .045f);
                mesh.Box(railWest, railEast, ReturnTop + .47f, ReturnTop + .53f, rz - .035f, rz + .035f);
                foreach (float x in new[] { ReturnBentWest, ReturnBentEast })
                    mesh.Box(x - .09f, x + .09f, Ground(terrain, x, bz) - .25f, ReturnBeamY - .2f, bz - .09f, bz + .09f);
                Collider(root.transform, side < 0 ? "South Rail Collider" : "North Rail Collider",
                    new Vector3((railWest + railEast) * .5f, (ReturnTop + railTop) * .5f, rz),
                    new Vector3(railEast - railWest + .1f, railTop - ReturnTop, .12f));
            }
            foreach (float x in new[] { ReturnBentWest, ReturnBentEast })
                mesh.Box(x - .11f, x + .11f, ReturnBeamY - .2f, ReturnBeamY, ReturnZ - 1.05f, ReturnZ + 1.05f);
            Mesh built = mesh.ToMesh("CreekReturnFootbridge");
            owned.Add(built);
            var visual = new GameObject("Footbridge Timber");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = built;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = timber;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            Collider(root.transform, "Deck Collider", new Vector3((ReturnSillWest + ReturnSillEast) * .5f,
                (ReturnBeamY + ReturnTop) * .5f, ReturnZ),
                new Vector3(ReturnSillEast - ReturnSillWest, ReturnTop - ReturnBeamY, HalfWidth * 2f));
        }


        private static void Collider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = center;
            obj.AddComponent<BoxCollider>().size = size;
        }

        private static float Ground(Terrain terrain, float x, float z) =>
            terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

        // Axis-aligned timber boxes in world space (the parent sits at the origin), flat-shaded, one submesh.
        private sealed class BoxMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector3> normals = new();
            private readonly List<int> triangles = new();

            public void Box(float x0, float x1, float y0, float y1, float z0, float z1)
            {
                Face(new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0), Vector3.up);
                Face(new(x0, y0, z1), new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), Vector3.down);
                Face(new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), new(x1, y0, z0), Vector3.back);
                Face(new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1), new(x0, y0, z1), Vector3.forward);
                Face(new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0), new(x0, y0, z0), Vector3.left);
                Face(new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), new(x1, y0, z1), Vector3.right);
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int k = 0; k < 4; k++) normals.Add(normal);
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count]));
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
