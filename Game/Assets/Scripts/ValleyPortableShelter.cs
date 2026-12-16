using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // One reversible day-hike tarp. The scenery/model and the narrow rain cover use the same local roof planes.
    public sealed class ValleyPortableShelter : MonoBehaviour
    {
        public enum ShelterAction { None, Pitched, Packed, Cleared, NeedsGround, BadFooting, TrailProtected, SpaceBlocked, Occupied, TooFar }
        public const float HalfWidth = 1.22f, HalfLength = 1.45f, EaveHeight = 2.18f, RidgeHeight = 2.65f;
        public const float PitchDistance = 2.65f, PackDistance = 3.15f;
        private const float CoverHalfWidth = .66f, CoverHalfLength = .90f, PoleX = 1.145f, PoleZ = 1.32f;
        private const float RouteMargin = 2.65f;
        private const float LevelNormalY = .9848077f; // cos(10°)
        private static readonly Color Olive = new(.37f, .357f, .185f, 0f);
        private static readonly Color OliveShade = new(.305f, .299f, .155f, 0f);
        private static readonly Color Interior = new(.174f, .177f, .094f, 0f);
        private static readonly Color Seam = new(.47f, .397f, .217f, 0f);
        private static readonly Color Wood = new(.325f, .247f, .159f, 0f);

        private PrototypeWalker walker;
        private PrototypeSurvival survival;
        private CharacterController capsule;
        private TerrainCollider terrain;
        private Material fabric;
        private Func<float, float, bool> wetGround;
        private Func<Vector3, float, bool> closeToTrail;
        private Renderer[] nearbyVisuals;
        private readonly Collider[] overlaps = new Collider[24];
        private readonly float[] poleGround = new float[4];
        private Mesh roofMesh;
        private MeshRenderer roofRenderer;
        private float cueUntil;

        public GameObject ShelterRoot { get; private set; }
        public bool IsPitched => ShelterRoot != null && ShelterRoot.activeInHierarchy;
        public int PitchCount { get; private set; }
        public int PackCount { get; private set; }
        public ShelterAction LastAction { get; private set; }

        internal void Initialize(PrototypeWalker player, PrototypeSurvival body, TerrainCollider floor, Transform scenery,
            Material campMaterial, Func<float, float, bool> isWet, Func<Vector3, float, bool> routeOrLandmark)
        {
            walker = player;
            survival = body;
            capsule = player.GetComponent<CharacterController>();
            terrain = floor;
            fabric = campMaterial;
            wetGround = isWet;
            closeToTrail = routeOrLandmark;
            nearbyVisuals = scenery.GetComponentsInChildren<Renderer>(true);
            survival.ExpeditionRepositioned += Clear;
        }

        private bool Stationary => isActiveAndEnabled && walker != null && survival != null && !survival.IsResting
            && capsule != null && capsule.enabled && capsule.isGrounded && walker.IsGrounded && walker.AirborneSeconds == 0f
            && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f;

        private Vector3 Sole(Vector3 position) => position + Vector3.up * (capsule.center.y - capsule.height * .5f);

        internal void TryToggle(Vector3 forward)
        {
            if (!Stationary || !NearSoleTerrain(Sole(walker.transform.position))) { Note(ShelterAction.NeedsGround); return; }
            Vector3 player = walker.transform.position;
            if (IsPitched)
            {
                Vector3 local = ShelterRoot.transform.InverseTransformPoint(player);
                if (Mathf.Abs(local.x) <= HalfWidth + capsule.radius && Mathf.Abs(local.z) <= HalfLength + capsule.radius)
                { Note(ShelterAction.Occupied); return; }
                if (local.x * local.x + local.z * local.z > PackDistance * PackDistance || Mathf.Abs(local.y) > .55f)
                { Note(ShelterAction.TooFar); return; }

                RemoveTarp();
                PackCount++;
                Note(ShelterAction.Packed);
                return;
            }

            forward.y = 0f;
            if (!(forward.sqrMagnitude > .5f)) return;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 center = player + forward * PitchDistance;
            if (closeToTrail(center, RouteMargin)) { Note(ShelterAction.TrailProtected); return; }

            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
            {
                Vector3 point = center + right * (i * HalfWidth * .5f) + forward * (j * HalfLength * .5f);
                if (!Ground(point, LevelNormalY, out float h)) { Note(ShelterAction.BadFooting); return; }
                bottom = Mathf.Min(bottom, h);
                top = Mathf.Max(top, h);
            }
            if (top - bottom > .12f) { Note(ShelterAction.BadFooting); return; }
            for (int side = -1; side <= 1; side += 2)
            for (int across = -1; across <= 1; across++)
            {
                Vector3 door = center + forward * (side * 2.05f) + right * (across * .57f);
                if (!Ground(door, .94f, out float h) || Mathf.Abs(h - top) > .25f)
                { Note(ShelterAction.BadFooting); return; }
            }
            for (int i = 0; i < poleGround.Length; i++)
            {
                Vector3 foot = center + right * ((i & 1) == 0 ? -PoleX : PoleX)
                    + forward * ((i & 2) == 0 ? -PoleZ : PoleZ);
                if (!Ground(foot, LevelNormalY, out poleGround[i])) { Note(ShelterAction.BadFooting); return; }
            }

            center.y = top + .012f; // the complete standing capsule fits even above the highest accepted sampled ground
            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            if (VolumeBlocked(center + Vector3.up * 1.39f, new Vector3(HalfWidth + .1f, 1.30f, HalfLength + .1f), yaw)
                || VolumeBlocked(center + forward * 1.81f + Vector3.up * 1f, new Vector3(.63f, 1.06f, .62f), yaw)
                || VolumeBlocked(center - forward * 1.81f + Vector3.up * 1f, new Vector3(.63f, 1.06f, .62f), yaw))
            { Note(ShelterAction.SpaceBlocked); return; }

            BuildTarp(center, yaw);
            PitchCount++;
            Note(ShelterAction.Pitched);
        }

        private bool Ground(Vector3 sample, float minNormalY, out float y)
        {
            y = 0f;
            if (wetGround(sample.x, sample.z)
                || !Physics.Raycast(sample + Vector3.up * .66f, Vector3.down, out RaycastHit hit, 1.47f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider != terrain || hit.normal.y < minNormalY || !float.IsFinite(hit.point.y)) return false;
            y = hit.point.y;
            return true;
        }

        private bool NearSoleTerrain(Vector3 sole) =>
            Physics.Raycast(sole + Vector3.up * .35f, Vector3.down, out RaycastHit hit, .71f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider == terrain && hit.normal.y >= .7071f
            && hit.point.y <= sole.y + .12f && hit.point.y >= sole.y - .36f;

        private bool VolumeBlocked(Vector3 center, Vector3 half, Quaternion yaw)
        {
            int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, yaw,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return true; // no trustworthy clearance when the query saturated
            for (int i = 0; i < count; i++)
                if (overlaps[i] != terrain && overlaps[i] != capsule) return true;

            // Small authored props can have a visual mesh without collision. Test conservative world bounds for
            // those single pieces too, but not giant batched forest/grass renderers covering the entire valley.
            Vector3 x = yaw * Vector3.right * half.x, z = yaw * Vector3.forward * half.z;
            Bounds volume = new(center, new Vector3(Mathf.Abs(x.x) + Mathf.Abs(z.x), half.y,
                Mathf.Abs(x.z) + Mathf.Abs(z.z)) * 2f);
            foreach (Renderer prop in nearbyVisuals)
            {
                if (prop == null || !prop.enabled || !prop.gameObject.activeInHierarchy) continue;
                Bounds obstacle = prop.bounds;
                if (obstacle.extents.x <= 4f && obstacle.extents.z <= 4f && obstacle.size.y >= .4f
                    && volume.Intersects(obstacle)) return true;
            }
            return false;
        }

        public bool IsCovered(Vector3 worldPosition)
        {
            if (!IsPitched || roofRenderer == null || !roofRenderer.enabled || !roofRenderer.gameObject.activeInHierarchy
                || capsule == null || !capsule.enabled || !capsule.isGrounded || !walker.IsGrounded
                || (worldPosition - walker.transform.position).sqrMagnitude > .0004f) return false;
            // Bind to the occupied floor, not a camera, a projected shadow or a broad map rectangle.
            Vector3 sole = Sole(worldPosition);
            Vector3 local = ShelterRoot.transform.InverseTransformPoint(sole);
            return FitsRoof(local, capsule.height, capsule.radius) && NearSoleTerrain(sole);
        }

        internal static float RoofHeight(float x) =>
            RidgeHeight - (RidgeHeight - EaveHeight) * (Mathf.Abs(x) / HalfWidth);

        internal static bool FitsRoof(Vector3 localSole, float height, float radius)
        {
            float across = Mathf.Abs(localSole.x);
            // The ridge and the two sloped roof planes are exactly RoofHeight(). Preserve edge splash margin.
            return across <= CoverHalfWidth && Mathf.Abs(localSole.z) <= CoverHalfLength
                && localSole.y >= -.12f && localSole.y <= .24f
                && height > 0f && radius > 0f && across + radius <= HalfWidth
                && localSole.y + height + .05f < RoofHeight(across + radius);
        }

        private void BuildTarp(Vector3 center, Quaternion yaw)
        {
            var root = new GameObject("Portable Trail Shelter");
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(center, yaw);
            var tarp = new GameObject("Raised Tarp");
            tarp.transform.SetParent(root.transform, false);

            var vertices = new List<Vector3>(256);
            var colors = new List<Color>(256);
            var indices = new List<int>(350);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                int k = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int i = 0; i < 4; i++) colors.Add(color);
                indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
                indices.Add(k); indices.Add(k + 2); indices.Add(k + 3);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new(0f, RidgeHeight, -HalfLength), b = new(0f, RidgeHeight, HalfLength);
                Vector3 c = new(side * HalfWidth, EaveHeight, HalfLength), d = new(side * HalfWidth, EaveHeight, -HalfLength);
                if (side < 0) { (a, d) = (d, a); (b, c) = (c, b); }
                Quad(a, b, c, d, side > 0 ? Olive : OliveShade);
                Quad(d, c, b, a, Interior);
            }

            const float seam = .026f, lift = .008f;
            Vector3 s0 = new(-seam, RoofHeight(seam) + lift, -HalfLength);
            Vector3 s1 = new(-seam, RoofHeight(seam) + lift, HalfLength);
            Vector3 s2 = new(seam, RoofHeight(seam) + lift, HalfLength);
            Vector3 s3 = new(seam, RoofHeight(seam) + lift, -HalfLength);
            Quad(s0, s1, s2, s3, Seam);
            for (int i = 0; i < poleGround.Length; i++)
            {
                float x = (i & 1) == 0 ? -PoleX : PoleX, z = (i & 2) == 0 ? -PoleZ : PoleZ;
                float y0 = poleGround[i] - center.y - .014f, y1 = RoofHeight(x) - .005f;
                for (int n = 0; n < 6; n++)
                {
                    float a = n * (Mathf.PI / 3f), b = (n + 1) * (Mathf.PI / 3f);
                    Vector3 u = new(x + .031f * Mathf.Cos(a), y0, z + .031f * Mathf.Sin(a));
                    Vector3 v = new(x + .031f * Mathf.Cos(b), y0, z + .031f * Mathf.Sin(b));
                    Quad(u, u + Vector3.up * (y1 - y0), v + Vector3.up * (y1 - y0), v, Wood);
                }
            }

            roofMesh = new Mesh { name = "Portable Canvas, Stitched Ridge and Four Anchored Poles" };
            roofMesh.SetVertices(vertices);
            roofMesh.SetColors(colors);
            roofMesh.SetTriangles(indices, 0);
            roofMesh.RecalculateNormals();
            roofMesh.RecalculateBounds();
            tarp.AddComponent<MeshFilter>().sharedMesh = roofMesh;
            roofRenderer = tarp.AddComponent<MeshRenderer>();
            roofRenderer.sharedMaterial = fabric;
            roofRenderer.shadowCastingMode = ShadowCastingMode.On;
            ShelterRoot = root;
        }

        private void Note(ShelterAction action)
        {
            LastAction = action;
            cueUntil = Time.unscaledTime + 2f;
        }

        internal string CueText(string key, Vector3 forward)
        {
            if (Time.unscaledTime < cueUntil)
            {
                string note = LastAction switch
                {
                    ShelterAction.Pitched => "Có mái",
                    ShelterAction.Packed => "Đã thu",
                    ShelterAction.BadFooting => "Đất dốc",
                    ShelterAction.SpaceBlocked => "Vướng chỗ",
                    ShelterAction.TrailProtected => "Ra khỏi lối",
                    ShelterAction.Occupied => "Ra ngoài",
                    ShelterAction.NeedsGround => "Đứng yên",
                    _ => null
                };
                if (note != null) return note;
            }
            if (!Stationary || walker == null) return null;
            Vector3 current = walker.transform.position;
            if (IsPitched)
            {
                Vector3 local = ShelterRoot.transform.InverseTransformPoint(current);
                return Mathf.Abs(local.y) <= .55f && local.x * local.x + local.z * local.z <= PackDistance * PackDistance
                    && (Mathf.Abs(local.x) > HalfWidth + capsule.radius || Mathf.Abs(local.z) > HalfLength + capsule.radius)
                    ? key + " · Thu" : null;
            }
            return closeToTrail(current + forward * PitchDistance, RouteMargin) ? null : key + " · Bạt";
        }

        private void RemoveTarp()
        {
            if (ShelterRoot != null)
            {
                ShelterRoot.SetActive(false);
                Destroy(ShelterRoot);
            }
            if (roofMesh != null) Destroy(roofMesh);
            ShelterRoot = null;
            roofMesh = null;
            roofRenderer = null;
        }

        private void Clear()
        {
            if (IsPitched) LastAction = ShelterAction.Cleared;
            cueUntil = 0f;
            RemoveTarp();
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            if (survival != null) survival.ExpeditionRepositioned -= Clear;
            Clear();
        }
    }
}
