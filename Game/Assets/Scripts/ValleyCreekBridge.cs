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
