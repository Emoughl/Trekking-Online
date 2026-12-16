using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // A known off-route source, not another trail. Publish its existing map drop only if the matching shore sign and
    // ground route both still exist. Builds no collider and has no input, hydration, refill or quest authority.
    internal static class ValleyCreekBankWayfinding
    {
        internal static readonly Vector2 Bank = new(68.0667f, -63.5281f);
        internal static readonly Vector2 Approach = new(46.672455f, -63.528107f);
        private static readonly Vector2 SharedSplice = new(46.08934f, -65.37511f);
        private static readonly Vector2 Sign = new(46f, -61.25f);
        private const float BoardWidth = .82f;
        private const float FaceHeight = 1.43f;
        private const float TrailSeparation = 1.26f; // .85 m unoccupied walking strip plus half the board
        private const float SafeNormal = .79f; // conservative vs the avatar's real 45-degree limit

        internal static bool TryBuild(Transform scenery, Transform signs, TerrainCollider terrain, Vector3[] oldGentle,
            ValleyCreekGuide bridgeGuide, Func<float, float, float> ground, Func<Vector3, bool> isRefillZone,
            Func<Vector3, bool> dryBank, Material timber, List<Mesh> owned, out Vector3 bankPoint)
        {
            bankPoint = default;
            if (scenery == null || signs == null || terrain == null || timber == null || ground == null
                || isRefillZone == null || dryBank == null || oldGentle == null || oldGentle.Length < 31
                || !Matches(oldGentle[28], new(45.471436f, -67.332275f)) || !Matches(oldGentle[29], Approach)
                || !Matches(oldGentle[27], new(44.249054f, -71.21884f))) return false;

            // Reuse real native cube and cream ink, not the blue-painted through-route boards.
            Transform board = signs.Find("Gentle Creek Signpost/Primary Trail Blaze");
            Transform ink = signs.Find("Junction Signpost/Gentle Long Sign/Shaft");
            if (board == null || ink == null || !board.TryGetComponent(out MeshFilter source)
                || source.sharedMesh == null || !ink.TryGetComponent(out Renderer inkRenderer)
                || inkRenderer.sharedMaterial == null) return false;

            if (DistanceTo(Sign, oldGentle) < TrailSeparation || DistanceToSegment(Sign, Approach, Bank) < TrailSeparation
                || (bridgeGuide != null && DistanceTo(Sign, bridgeGuide.Crossing) < TrailSeparation)) return false;

            // Scene-building happens before the first physics tick. Sample actual collider positions only after both
            // optional bridges were resolved and their transforms have synchronized, including the disabled variant.
            Physics.SyncTransforms();
            var hits = new Collider[16];
            if (!TryDrySupport(Bank, terrain, ground, dryBank, out Vector3 place)
                || !isRefillZone(place) || !isRefillZone(place + Vector3.up * .12f)
                || !ClearWalk(SharedSplice, Approach, terrain, ground, dryBank, hits)
                || !ClearWalk(Approach, Bank, terrain, ground, dryBank, hits)
                || !TryDrySupport(Sign, terrain, ground, dryBank, out Vector3 signPoint)) return false;

            Vector3 view = oldGentle[27] - signPoint;
            view.y = 0f;
            if (!float.IsFinite(view.sqrMagnitude) || view.sqrMagnitude < 1f) return false;
            Quaternion yaw = Quaternion.LookRotation(view, Vector3.up);
            int count = Physics.OverlapBoxNonAlloc(signPoint + Vector3.up * .85f, new(.43f, .86f, .18f), hits,
                yaw, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!OnlyTerrain(hits, count, terrain)) return false;

            var sign = new GameObject("Creek Water Spur Sign").transform;
            sign.SetParent(scenery, false);
            sign.SetPositionAndRotation(signPoint, yaw);
            Add(sign, "Grounded Timber Post", source.sharedMesh, timber, new(0f, .68f, -.015f), new(.10f, 1.44f, .10f));
            Add(sign, "Unpainted Timber Face and Blank Back", source.sharedMesh, timber, new(0f, FaceHeight, 0f),
                new(BoardWidth, .51f, .105f));
            Mesh glyphs = MakeGlyphs();
            owned.Add(glyphs);
            Add(sign, "Water Drop and Spur Arrow Front", glyphs, inkRenderer.sharedMaterial, new(0f, FaceHeight, .059f),
                Vector3.one, ShadowCastingMode.Off);

            bankPoint = place; // same actual dry support the hiker can stand on, not centerline/water plane
            return true;
        }

        private static bool Matches(Vector3 p, Vector2 expected) =>
            float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z)
            && Vector2.Distance(new(p.x, p.z), expected) <= .012f;

        private static bool TryDrySupport(Vector2 xz, TerrainCollider terrain, Func<float, float, float> ground,
            Func<Vector3, bool> dryBank, out Vector3 point)
        {
            point = default;
            float h = ground(xz.x, xz.y);
            if (!float.IsFinite(h) || !Physics.Raycast(new Vector3(xz.x, h + .65f, xz.y), Vector3.down,
                    out RaycastHit hit, 1.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider != terrain || hit.normal.y < SafeNormal || Mathf.Abs(hit.point.y - h) > .055f
                || !dryBank(hit.point)) return false;
            point = hit.point;
            return true;
        }

        private static bool ClearWalk(Vector2 start, Vector2 end, TerrainCollider terrain, Func<float, float, float> ground,
            Func<Vector3, bool> dry, Collider[] hits)
        {
            Vector2 along = end - start;
            int steps = Mathf.CeilToInt(along.magnitude / .43f);
            Vector2 side = new(-along.y, along.x);
            side.Normalize();
            for (int i = 0; i <= steps; i++)
            {
                Vector2 xz = Vector2.Lerp(start, end, i / (float)steps);
                if (!TryDrySupport(xz - side * .55f, terrain, ground, dry, out _)
                    || !TryDrySupport(xz + side * .55f, terrain, ground, dry, out _)
                    || !TryDrySupport(xz, terrain, ground, dry, out Vector3 foot)) return false;
                int count = Physics.OverlapCapsuleNonAlloc(foot + Vector3.up * .55f, foot + Vector3.up * 1.52f,
                    .50f, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!OnlyTerrain(hits, count, terrain)) return false;
            }
            return true;
        }

        private static bool OnlyTerrain(Collider[] hits, int count, TerrainCollider terrain)
        {
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (hits[i] != terrain) return false;
            return true;
        }

        private static void Add(Transform owner, string name, Mesh shape, Material material, Vector3 location, Vector3 size,
            ShadowCastingMode shadow = ShadowCastingMode.On)
        {
            var item = new GameObject(name);
            item.transform.SetParent(owner, false);
            item.transform.localPosition = location;
            item.transform.localScale = size;
            item.AddComponent<MeshFilter>().sharedMesh = shape;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow;
        }

        private static Mesh MakeGlyphs()
        {
            // One-sided front glyphs, cream on undecorated timber. +X on the board is the approach hiker's left;
            // the narrow arrow on the right points toward the optional eastbound bank, not along the main trail.
            var mesh = new Mesh { name = "Water Spur Droplet and Right Arrow" };
            Vector3[] vertices =
            {
                new(.173f, .167f), new(.063f, -.007f), new(.079f, -.095f), new(.128f, -.137f),
                new(.218f, -.137f), new(.267f, -.095f), new(.283f, -.007f),
                new(-.035f, -.024f), new(-.215f, -.024f), new(-.215f, .024f), new(-.035f, .024f),
                new(-.215f, -.081f), new(-.328f, .0f), new(-.215f, .081f)
            };
            mesh.vertices = vertices;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6, 7, 9, 8, 7, 10, 9, 11, 13, 12 };
            var normals = new Vector3[vertices.Length];
            Array.Fill(normals, Vector3.forward);
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float DistanceTo(Vector2 p, Vector3[] lane)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < lane.Length; i++)
                best = Mathf.Min(best, DistanceToSegment(p, new(lane[i - 1].x, lane[i - 1].z), new(lane[i].x, lane[i].z)));
            return best;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
            return (p - a - ab * t).magnitude;
        }
    }
}
