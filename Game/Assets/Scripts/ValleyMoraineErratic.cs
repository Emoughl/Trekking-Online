using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Two physical, inset glacial erratics on the west moraine shoulder. Reuse two stock meshes
    // and their materials; the original scatter/RNG, scene, TerrainData and trail topology are untouched.
    internal static class ValleyMoraineErratic
    {
        internal const string GroupName = "Moraine Erratic";
        private const float WorldFitTolerance = .055f;

        private readonly struct Stone
        {
            internal readonly string Part, Donor;
            internal readonly Vector2 Xz;
            internal readonly Vector3 Scale, Core;
            internal readonly float Ground, Yaw, Bury, Radius, Height, Extent;

            internal Stone(string part, string donor, Vector2 xz, Vector3 scale, Vector3 core, float ground,
                float yaw, float bury, float radius, float height, float extent)
            {
                Part = part; Donor = donor; Xz = xz; Scale = scale; Core = core; Ground = ground;
                Yaw = yaw; Bury = bury; Radius = radius; Height = height; Extent = extent;
            }
        }

        private static readonly Stone Hero = new("Hero boulder_01", "boulder_01", new(-28.45f, 91.12f),
            new(1.48f, 2.08f, 1.42f), new(-28.37f, 82.83f, 91.04f), 82.233f, 27f, .49f, .775f, 1.93f, 1.62f);
        private static readonly Stone Split = new("Split boulder_02", "boulder_02", new(-26.54f, 90.77f),
            new(1.08f, 1.85f, 1.18f), new(-26.54f, 82.35f, 90.77f), 82.109f, 106f, .335f, .45f, .90f, .91f);

        internal static bool TryBuild(Transform scenery, Terrain terrain, TerrainCollider floor, Vector3[] direct,
            Vector3[] gentle, Vector3[] guidedGentle, Vector3 lookout, float trailHalfWidth)
        {
            if (scenery == null || terrain == null || floor == null || terrain.terrainData == null
                || floor.terrainData != terrain.terrainData || scenery.Find(GroupName) != null
                || (scenery.lossyScale - Vector3.one).sqrMagnitude > .0001f
                || Quaternion.Angle(scenery.rotation, Quaternion.identity) > .01f
                || (terrain.transform.position - ValleyTrailLayout.TerrainOrigin).sqrMagnitude > .0001f
                || (terrain.terrainData.size - ValleyTrailLayout.TerrainSize).sqrMagnitude > .0001f
                || terrain.terrainData.heightmapResolution != 513
                || !(Mathf.Abs(lookout.x + 4f) < .20f && Mathf.Abs(lookout.z - 98f) < .20f)
                || !(trailHalfWidth >= 0f)) return false;

            Transform existing = scenery.Find("Valley Boulders");
            if (existing == null
                || !PassesSite(Hero, terrain, floor, direct, gentle, guidedGentle, lookout, trailHalfWidth, out float heroGround)
                || !PassesSite(Split, terrain, floor, direct, gentle, guidedGentle, lookout, trailHalfWidth, out float splitGround))
                return false;

            // Resolve already-imported author assets under the canonical scenery root. Never instantiate the
            // donor prefab, its listeners, colliders, or material copies. If an alternate scene lacks either, add nothing.
            if (!TryFindStock(existing, Hero.Donor, 1.06f, out Mesh m1, out Material s1)
                || !TryFindStock(existing, Split.Donor, .65f, out Mesh m2, out Material s2)) return false;

            foreach (Transform priorRock in existing)
            {
                Vector2 p = new(priorRock.position.x, priorRock.position.z);
                if ((p - Hero.Xz).sqrMagnitude < 36f || (p - Split.Xz).sqrMagnitude < 36f) return false;
            }
            var group = new GameObject(GroupName);
            group.transform.SetParent(scenery, false);
            Spawn(group.transform, Hero, heroGround, m1, s1, capsule: true);
            Spawn(group.transform, Split, splitGround, m2, s2, capsule: false);
            return true;
        }

        private static bool TryFindStock(Transform group, string name, float height, out Mesh mesh, out Material surface)
        {
            mesh = null; surface = null;
            Transform chosen = group.Find(name);
            if (chosen == null) return false;
            MeshFilter filter = chosen.GetComponentInChildren<MeshFilter>(includeInactive: true);
            if (filter == null || !filter.TryGetComponent(out MeshRenderer renderer)) return false;
            Mesh candidate = filter.sharedMesh;
            if (candidate == null || candidate.vertexCount != 672 || candidate.subMeshCount != 1
                || candidate.GetIndexCount(0) != 672u || Mathf.Abs(candidate.bounds.min.y) > .003f
                || Mathf.Abs(candidate.bounds.size.y - height) > .003f
                || Mathf.Abs(candidate.bounds.size.x - (height > 1f ? 1.6443f : 1.1592f)) > .004f
                || Mathf.Abs(candidate.bounds.size.z - (height > 1f ? 1.2918f : .9301f)) > .004f
                || renderer.sharedMaterial == null)
                return false;
            mesh = candidate;
            surface = renderer.sharedMaterial;
            return true;
        }

        private static bool PassesSite(Stone stone, Terrain terrain, TerrainCollider floor, Vector3[] direct,
            Vector3[] gentle, Vector3[] guidedGentle, Vector3 lookout, float halfWidth, out float ground)
        {
            ground = stone.Ground;
            // The full visual circle and primitive core both stay beyond the actual trail corridor plus capsule radius.
            float separation = Mathf.Max(halfWidth, 4.6f) + stone.Extent + .55f;
            if (!ClearPath(stone.Xz, direct, separation) || !ClearPath(stone.Xz, gentle, separation)
                || (guidedGentle != null && !ClearPath(stone.Xz, guidedGentle, separation))) return false;
            if (Vector2.Distance(new(lookout.x, lookout.z), stone.Xz) <= 12f + stone.Extent
                || ValleyTrailLayout.TarnRadius01(stone.Xz.x, stone.Xz.y) <= 1.20f
                || Mathf.Abs(stone.Xz.x - ValleyTrailLayout.CreekCenterX(stone.Xz.y)) < 10f + stone.Extent)
                return false;

            var position = new Vector3(stone.Xz.x, 0f, stone.Xz.y);
            ground = terrain.SampleHeight(position) + terrain.transform.position.y;
            if (!(Mathf.Abs(ground - stone.Ground) <= WorldFitTolerance)
                || !floor.Raycast(new Ray(position+Vector3.up*130f, Vector3.down), out RaycastHit hit, 100f)
                || Mathf.Abs(hit.point.y - ground) > WorldFitTolerance) return false;
            // Keep the partly buried rock rooted if a later authored terrain/collider change changes the shoulder.
            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * .25f);
                Vector3 p = position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * stone.Extent;
                float y = terrain.SampleHeight(p) + terrain.transform.position.y;
                if (!(Mathf.Abs(y-ground) < stone.Bury+.28f)) return false;
            }
            return true;
        }

        private static bool ClearPath(Vector2 p, Vector3[] path, float min)
        {
            if (path == null || path.Length < 2) return false;
            float minSq = min * min;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = new(path[i-1].x, path[i-1].z), b = new(path[i].x, path[i].z), ab = b-a;
                float t = Mathf.Clamp01(Vector2.Dot(p-a, ab) / Mathf.Max(ab.sqrMagnitude, .00001f));
                if (!((p-a-ab*t).sqrMagnitude > minSq)) return false;
            }
            return true;
        }

        private static void Spawn(Transform group, Stone stone, float ground, Mesh mesh, Material material, bool capsule)
        {
            var rock = new GameObject(stone.Part);
            rock.transform.SetParent(group, false);
            // Keep the primitive in unscaled world-equivalent metres. Its audited entire surface is inset within
            // the actual deformed-by-scale rendered shape: no invisible ledge, and no trigger/nav/route interaction.
            rock.transform.position = new(stone.Core.x, stone.Core.y + ground - stone.Ground, stone.Core.z);
            if (capsule)
            {
                CapsuleCollider solid = rock.AddComponent<CapsuleCollider>();
                solid.direction = 1;
                solid.radius = stone.Radius;
                solid.height = stone.Height;
            }
            else
            {
                SphereCollider solid = rock.AddComponent<SphereCollider>();
                solid.radius = stone.Radius;
            }

            var visible = new GameObject("Weathered Granite");
            visible.transform.SetParent(rock.transform, false);
            visible.transform.SetPositionAndRotation(new(stone.Xz.x, ground - stone.Bury, stone.Xz.y),
                Quaternion.Euler(0f, stone.Yaw, 0f));
            visible.transform.localScale = stone.Scale;
            visible.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer draw = visible.AddComponent<MeshRenderer>();
            draw.sharedMaterial = material;
            draw.shadowCastingMode = ShadowCastingMode.On;
            draw.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }
}
