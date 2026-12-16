using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // A small rest clearing beside the Gentle trail at the foot of the switchbacks (ValleyTrailLayout.CampSite).
    // The scene builder stamps a flat pad there and keeps pines away. No collider; the rest area, map marker
    // and hints are wired by ValleyTrailCourse. Geometry is generated once on load.
    internal sealed class ValleyCampsite
    {
        public static readonly Vector2 Site = ValleyTrailLayout.CampSite;
        private const float DoorYaw = 50f;
        private const float MinTrailClearance = 5f;
        private const float MinCreekClearance = 12f;
        private const float ClearingInner = 2.7f;
        private const float ClearingOuter = 3.6f;
        private static readonly Vector2 ClearingCenter = Site + 0.7f * Forward2(DoorYaw);
        private static readonly Vector2 BenchCenter = Site + Rotate(new Vector2(1.05f, 1.95f), DoorYaw);
        // Rest footprint: the ground in front of the bench seat (the sitter faces the tent's right, down the valley).
        public static readonly Vector2 RestCenter = BenchCenter + Rotate(new Vector2(.45f, 0f), DoorYaw);
        public const float RestRadius = 1.3f;
        // Approach hint only within this radius of the rest centre, and only with a clear line of sight.
        public const float HintRadius = 10f;
        private const float TentHalfWidth = .86f;
        private const float TentHalfLength = 1.12f;

        private static readonly Color Fabric = new(.30f, .335f, .17f, 0f);
        private static readonly Color FabricShade = new(.255f, .285f, .145f, 0f);
        private static readonly Color FabricInner = new(.075f, .085f, .05f, 0f);
        private static readonly Color Seam = new(.20f, .22f, .12f, 0f);
        private static readonly Color Groundsheet = new(.11f, .12f, .11f, 0f);
        private static readonly Color Pole = new(.56f, .57f, .55f, 0f);
        private static readonly Color Rope = new(.69f, .63f, .48f, 0f);
        private static readonly Color Bark = new(.48f, .40f, .33f, .5f);
        private static readonly Color CutWood = new(.56f, .43f, .28f, 0f);
        private static readonly Color EndGrain = new(.47f, .35f, .22f, 0f);
        private static readonly Color Ocher = new(.55f, .42f, .19f, 0f);
        private static readonly Color Slate = new(.23f, .26f, .26f, 0f);
        private static readonly Color Rock = new(.55f, .56f, .55f, 1f);

        private readonly Terrain terrain;
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Color> colors = new();
        private readonly List<int> indices = new();
        private Vector3 origin;

        public ValleyCampsite(Terrain terrain) => this.terrain = terrain;

        private static Vector2 Forward2(float yaw)
        {
            float r = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        // Keeps runtime meadow blades out of the tent and bench, thinning towards a soft edge.
        public static bool IsCleared(float x, float z)
        {
            float d = Vector2.Distance(new Vector2(x, z), ClearingCenter);
            if (d >= ClearingOuter) return false;
            if (d <= ClearingInner) return true;
            float keep = Mathf.InverseLerp(ClearingInner, ClearingOuter, d);
            return Mathf.PerlinNoise(x * 1.9f + 31f, z * 1.9f + 7f) > keep;
        }

        public static bool IsInRestArea(Vector3 p)
        {
            Vector2 q = new(p.x, p.z);
            if (Vector2.Distance(q, RestCenter) > RestRadius) return false;
            // Never inside the tent footprint (with a small margin).
            Vector2 f = Forward2(DoorYaw);
            Vector2 local = q - Site;
            float u = Vector2.Dot(local, new Vector2(f.y, -f.x));
            float v = Vector2.Dot(local, f);
            return Mathf.Abs(u) > TentHalfWidth + .2f || Mathf.Abs(v) > TentHalfLength + .2f;
        }

        // A visual pose has a narrower fit than the gameplay trigger. Keep the authored roof, rest and
        // weather unchanged for every legal position, including the low edges where a rig cannot fit.
        internal static bool TryGetTentSitHeading(Vector3 p, Terrain floor, out Quaternion heading)
        {
            heading = Quaternion.identity;
            if (floor == null || floor.terrainData == null) return false;
            Vector2 f = Forward2(DoorYaw), right = new(f.y, -f.x);
            Vector2 pos = new(p.x, p.z);
            Vector2 local = pos - Site;
            float along = Vector2.Dot(local, f);
            if (Mathf.Abs(Vector2.Dot(local, right)) > .12f || along < .04f || along > .17f)
                return false;
            float floorY = floor.SampleHeight(p);
            if (!float.IsFinite(floorY)) return false;
            for (int u = -1; u <= 1; u += 2)
            for (int v = -1; v <= 1; v += 2)
            {
                Vector2 edge = Site + right * (u * TentHalfWidth) + f * (v * TentHalfLength);
                float y = floor.SampleHeight(new Vector3(edge.x, 0f, edge.y));
                if (!(Mathf.Abs(y - floorY) <= .035f)) return false;
            }
            heading = Quaternion.Euler(0f, DoorYaw + 180f, 0f); // face away from the interior flap, along the ridge
            return true;
        }

        // Inside the tent's fabric footprint, kept 0.15 m in from the walls (the hiker's centre, not the capsule edge).
        // Used as rain cover only together with sitting down: the ridge is 1.16 m, so a standing hiker is not covered.
        public static bool IsInsideTent(Vector3 p)
        {
            Vector2 f = Forward2(DoorYaw);
            Vector2 local = new Vector2(p.x, p.z) - Site;
            float u = Vector2.Dot(local, new Vector2(f.y, -f.x));
            float v = Vector2.Dot(local, f);
            return Mathf.Abs(u) <= TentHalfWidth - .15f && Mathf.Abs(v) <= TentHalfLength - .15f;
        }

        public static Vector3 BenchSeatPoint(Terrain terrain)
        {
            float y = terrain.SampleHeight(new Vector3(BenchCenter.x, 0f, BenchCenter.y)) + terrain.transform.position.y;
            return new Vector3(BenchCenter.x, y + .44f, BenchCenter.y);
        }

        // Re-checks the surveyed site against the resolved route and creek data each load.
        public static bool SiteIsClear(Vector3[] gentle, Vector3[] direct)
        {
            // The furthest prop (a guy-line stake) reaches about 2.4 m from the tent centre.
            const float reach = 2.4f;
            return DistanceXZ(Site, gentle) - reach >= MinTrailClearance - 1f
                && DistanceXZ(Site, direct) - reach >= MinTrailClearance
                && Mathf.Abs(Site.x - ValleyTrailCourse.CreekCenterX(Site.y)) - reach >= MinCreekClearance;
        }

        public void Build(Transform parent, Material material, List<Mesh> owned)
        {
            origin = Ground(Site.x, Site.y);
            var root = new GameObject("Trail Campsite").transform;
            root.SetParent(parent, false);
            root.position = origin;

            Tent();
            Emit("Tent", root, material, owned);
            Bench();
            Emit("Bench", root, material, owned);
            Details();
            Emit("Camp Details", root, material, owned);
        }

        private void Emit(string label, Transform root, Material material, List<Mesh> owned)
        {
            var mesh = new Mesh { name = "Campsite " + label };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            owned.Add(mesh);
            var obj = new GameObject(label);
            obj.transform.SetParent(root, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            indices.Clear();
        }

        private float GroundY(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        private Vector3 Ground(float x, float z) => new(x, GroundY(x, z), z);

        // Local campsite frame: u across (right), v along the door direction, metres.
        private static Vector3 Frame(Vector2 center, float yaw, float u, float v)
        {
            Vector2 f = Forward2(yaw);
            Vector2 r = new(f.y, -f.x);
            Vector2 p = center + r * u + f * v;
            return new Vector3(p.x, 0f, p.y);
        }

        private Vector3 OnGround(Vector2 center, float yaw, float u, float v, float lift)
        {
            Vector3 p = Frame(center, yaw, u, v);
            p.y = GroundY(p.x, p.z) + lift;
            return p;
        }

        private Vector3 Local(Vector3 world) => world - origin;

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = vertices.Count;
            vertices.Add(Local(a));
            vertices.Add(Local(b));
            vertices.Add(Local(c));
            for (int k = 0; k < 3; k++)
            {
                normals.Add(n);
                colors.Add(color);
            }
            indices.Add(i);
            indices.Add(i + 1);
            indices.Add(i + 2);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
        }

        // Thin fabric: an outer face plus a darker inner face so the open door has depth.
        private void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color outer)
        {
            Quad(a, b, c, d, outer);
            Quad(a, d, c, b, FabricInner);
        }

        private void Cylinder(Vector3 from, Vector3 to, float radius, int sides, Color side, Color cap, float flatten = 1f)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) < .95f ? Vector3.up : Vector3.right).normalized;
            Vector3 y = Vector3.Cross(x, axis);
            var ringA = new Vector3[sides];
            var ringB = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = (k + .5f) * Mathf.PI * 2f / sides;
                Vector3 o = radius * (Mathf.Cos(a) * x + Mathf.Sin(a) * flatten * y);
                ringA[k] = from + o;
                ringB[k] = to + o;
            }
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                Quad(ringA[k], ringB[k], ringB[n], ringA[n], side);
            }
            for (int k = 1; k < sides - 1; k++)
            {
                Tri(ringA[0], ringA[k], ringA[k + 1], cap);
                Tri(ringB[0], ringB[k + 1], ringB[k], cap);
            }
        }

        private void Line(Vector3 from, Vector3 to, float halfWidth, Color color) => Cylinder(from, to, halfWidth, 4, color, color);

        private void Tent()
        {
            const float halfLength = TentHalfLength;
            const float halfWidth = TentHalfWidth;
            const float ridge = 1.16f;
            const int segments = 4;
            Vector2 c = Site;
            float yaw = DoorYaw;

            float baseY = 0f;
            for (int su = -1; su <= 1; su += 2)
            for (int sv = -1; sv <= 1; sv += 2)
                baseY += GroundY(Frame(c, yaw, su * halfWidth, sv * halfLength).x, Frame(c, yaw, su * halfWidth, sv * halfLength).z) * .25f;
            float top = baseY + ridge;

            Vector3 Skirt(float u, float v) => OnGround(c, yaw, u, v, -.025f);
            Vector3 Ridge(float v, float sag)
            {
                Vector3 p = Frame(c, yaw, 0f, v);
                p.y = top - sag;
                return p;
            }
            // Slight sag between the pole pairs and inward bowing at mid-panel, strongest mid-span.
            Vector3 Mid(int side, float v, float bow)
            {
                Vector3 p = Frame(c, yaw, side * (halfWidth * .5f - bow), v);
                p.y = Mathf.Lerp(GroundY(p.x, p.z), top, .5f) - bow * .4f;
                return p;
            }

            for (int i = 0; i < segments; i++)
            {
                float v0 = Mathf.Lerp(-halfLength, halfLength, i / (float)segments);
                float v1 = Mathf.Lerp(-halfLength, halfLength, (i + 1) / (float)segments);
                float s0 = Mathf.Sin(Mathf.PI * i / segments), s1 = Mathf.Sin(Mathf.PI * (i + 1) / segments);
                Color tone = (i & 1) == 0 ? Fabric : FabricShade;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 b0 = Skirt(side * halfWidth, v0), b1 = Skirt(side * halfWidth, v1);
                    Vector3 m0 = Mid(side, v0, .045f * s0), m1 = Mid(side, v1, .045f * s1);
                    Vector3 r0 = Ridge(v0, .05f * s0), r1 = Ridge(v1, .05f * s1);
                    if (side < 0)
                    {
                        Panel(b0, b1, m1, m0, tone);
                        Panel(m0, m1, r1, r0, tone);
                    }
                    else
                    {
                        Panel(b1, b0, m0, m1, tone);
                        Panel(m1, m0, r0, r1, tone);
                    }
                }
                // Ridge seam tape.
                Vector3 seamA = Ridge(v0, .05f * s0) + Vector3.up * .012f;
                Vector3 seamB = Ridge(v1, .05f * s1) + Vector3.up * .012f;
                Line(seamA, seamB, .018f, Seam);
            }

            // Back wall and groundsheet.
            Vector3 backL = Skirt(-halfWidth, -halfLength), backR = Skirt(halfWidth, -halfLength);
            Vector3 backTop = Ridge(-halfLength, 0f);
            Tri(backR, backL, backTop, FabricShade);
            Tri(backL, backR, backTop, FabricInner);
            Vector3 frontL = Skirt(-halfWidth, halfLength), frontR = Skirt(halfWidth, halfLength);
            Vector3 frontTop = Ridge(halfLength, 0f);
            Quad(backL + Vector3.up * .045f, frontL + Vector3.up * .045f, frontR + Vector3.up * .045f, backR + Vector3.up * .045f, Groundsheet);

            // Door: left flap closed, right flap rolled up to the ridge, interior left in shade.
            Vector3 doorFoot = Skirt(0f, halfLength);
            Tri(frontL, doorFoot, frontTop, Fabric);
            Tri(doorFoot, frontL, frontTop, FabricInner);
            Vector3 inner = Frame(c, yaw, 0f, halfLength - .9f);
            inner.y = GroundY(inner.x, inner.z);
            Tri(inner + Vector3.up * .02f, Skirt(halfWidth * .92f, halfLength - .9f), Ridge(halfLength - .9f, .03f), FabricInner);
            Vector3 rollLow = Vector3.Lerp(frontR, frontTop, .38f) + (frontTop - frontR).normalized * .02f;
            Vector3 rollHigh = Vector3.Lerp(frontR, frontTop, .9f);
            Cylinder(rollLow, rollHigh, .055f, 7, FabricShade, Seam);
            Line(Vector3.Lerp(rollLow, rollHigh, .3f) + Vector3.up * .02f, Vector3.Lerp(frontR, frontTop, .2f), .006f, Rope);
            Line(Vector3.Lerp(doorFoot, frontTop, .02f), Vector3.Lerp(doorFoot, frontTop, .98f), .01f, Seam);

            // Inverted-V aluminium poles at each end, standing just outside the fabric.
            for (int end = -1; end <= 1; end += 2)
            {
                float v = end * (halfLength + .035f);
                Vector3 apex = Frame(c, yaw, 0f, v);
                apex.y = top + .07f;
                for (int side = -1; side <= 1; side += 2)
                    Line(OnGround(c, yaw, side * (halfWidth + .03f), v, -.06f), apex, .016f, Pole);
                Line(apex, apex + Vector3.up * .09f, .02f, Pole);

                // Guy line to a ground stake beyond each end.
                Vector3 stake = OnGround(c, yaw, 0f, end * (halfLength + 1.05f), 0f);
                Line(apex + Vector3.up * .06f, stake + Vector3.up * .1f, .0065f, Rope);
                Stake(stake, end * (halfLength + 1.05f) > 0 ? yaw : yaw + 180f);
            }
            // Mid-panel side guys and skirt stakes.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 loop = Mid(side, 0f, .045f) + Vector3.up * .02f;
                Vector3 stake = OnGround(c, yaw, side * (halfWidth + .72f), 0f, 0f);
                Line(loop, stake + Vector3.up * .1f, .0065f, Rope);
                Stake(stake, yaw + side * 90f);
                for (int end = -1; end <= 1; end += 2)
                    Stake(OnGround(c, yaw, side * (halfWidth + .06f), end * (halfLength - .05f), 0f), yaw + side * 90f);
            }
        }

        private void Stake(Vector3 ground, float yaw)
        {
            Vector2 f = Forward2(yaw);
            Vector3 lean = new Vector3(f.x, 0f, f.y) * .05f;
            Line(ground - Vector3.up * .05f - lean * .3f, ground + Vector3.up * .13f + lean, .01f, Pole);
        }

        // A split-log bench on two stumps, seat at knee height, facing down the valley.
        private void Bench()
        {
            Vector2 c = BenchCenter;
            const float yaw = DoorYaw;
            const float halfLength = .8f;
            const float seat = .44f;
            const float radius = .17f;
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 foot = OnGround(c, yaw, 0f, end * .54f, -.06f);
                float top = Mathf.Max(GroundY(foot.x, foot.z), GroundY(c.x, c.y)) + seat - .14f;
                Cylinder(foot, new Vector3(foot.x, top, foot.z), .115f, 8, Bark, EndGrain);
            }
            float seatY = GroundY(c.x, c.y) + seat;
            Vector3 a = Frame(c, yaw, 0f, -halfLength);
            Vector3 b = Frame(c, yaw, 0f, halfLength);
            a.y = b.y = seatY;
            // Half-cylinder: curved bark underside, planed top and end grain.
            Vector3 axis = (b - a).normalized;
            Vector3 across = Vector3.Cross(Vector3.up, axis).normalized;
            const int sides = 7;
            var ringA = new Vector3[sides + 1];
            var ringB = new Vector3[sides + 1];
            for (int k = 0; k <= sides; k++)
            {
                float t = Mathf.PI * k / sides;
                Vector3 o = radius * (Mathf.Cos(t) * across - Mathf.Sin(t) * Vector3.up * .82f);
                ringA[k] = a + o;
                ringB[k] = b + o;
            }
            for (int k = 0; k < sides; k++)
                Quad(ringA[k], ringB[k], ringB[k + 1], ringA[k + 1], Bark);
            Quad(ringA[sides], ringB[sides], ringB[0], ringA[0], CutWood);
            for (int k = 1; k < sides; k++)
            {
                Tri(ringA[0], ringA[k], ringA[k + 1], EndGrain);
                Tri(ringB[0], ringB[k + 1], ringB[k], EndGrain);
            }
        }

        private void Details()
        {
            // Rolled sleeping mat and a stuff sack set down beside the door.
            Vector3 mat0 = OnGround(Site, DoorYaw, -.95f, 1.35f, .09f);
            Vector3 mat1 = OnGround(Site, DoorYaw, -1.05f, 1.92f, .09f);
            Cylinder(mat0, mat1, .095f, 9, Ocher, new Color(.45f, .34f, .15f, 0f));
            Line(Vector3.Lerp(mat0, mat1, .25f) + Vector3.up * .002f, Vector3.Lerp(mat0, mat1, .26f), .1f, Slate);
            Line(Vector3.Lerp(mat0, mat1, .74f) + Vector3.up * .002f, Vector3.Lerp(mat0, mat1, .75f), .1f, Slate);
            Vector3 sack = OnGround(Site, DoorYaw, -.55f, 1.62f, -.02f);
            Cylinder(sack, sack + new Vector3(.02f, .36f, .01f), .13f, 9, Slate, new Color(.18f, .2f, .2f, 0f), .85f);
            Line(sack + Vector3.up * .36f, sack + new Vector3(.03f, .43f, .0f), .03f, new Color(.18f, .2f, .2f, 0f));

            // Two flat stones as a step at the door and a few loose rocks at the clearing edge.
            Stone(OnGround(Site, DoorYaw, .15f, 1.55f, 0f), .26f, .06f, 11f);
            Stone(OnGround(Site, DoorYaw, .55f, 2.05f, 0f), .2f, .05f, 63f);
            Stone(OnGround(Site, DoorYaw, -2.35f, -.6f, 0f), .17f, .12f, 140f);
            Stone(OnGround(Site, DoorYaw, -2.2f, -.25f, 0f), .11f, .08f, 20f);
            Stone(OnGround(Site, DoorYaw, 2.05f, -1.35f, 0f), .14f, .1f, 75f);
        }

        private void Stone(Vector3 ground, float radius, float height, float yaw)
        {
            const int sides = 7;
            var rim = new Vector3[sides];
            var low = new Vector3[sides];
            Vector3 cap = ground + Vector3.up * height;
            for (int k = 0; k < sides; k++)
            {
                float a = (yaw + k * 360f / sides) * Mathf.Deg2Rad;
                float r = radius * (.82f + .18f * Mathf.Sin(k * 2.3f + yaw));
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a) * 1.25f);
                rim[k] = ground + dir * r + Vector3.up * height * .62f;
                low[k] = ground + dir * r * 1.12f - Vector3.up * .04f;
            }
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                Quad(low[k], rim[k], rim[n], low[n], Rock);
                Tri(rim[n], rim[k], cap, Rock);
            }
        }

        private static Vector2 Rotate(Vector2 local, float yaw)
        {
            Vector2 f = Forward2(yaw);
            Vector2 r = new(f.y, -f.x);
            return r * local.x + f * local.y;
        }

        private static float DistanceXZ(Vector2 p, Vector3[] points)
        {
            if (points == null || points.Length < 2) return float.PositiveInfinity;
            float best = float.PositiveInfinity;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = new(points[i - 1].x, points[i - 1].z), b = new(points[i].x, points[i].z), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
