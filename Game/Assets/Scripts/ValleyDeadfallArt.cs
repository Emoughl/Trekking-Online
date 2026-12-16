using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Original woodland deadfall. The caller approves the surveyed site and chooses collision;
    // this helper builds only readable, closed local visual meshes, once.
    internal sealed class ValleyDeadfallArt : MonoBehaviour
    {
        internal const string RootName = "ValleyTrail Deadfall";
        internal const string TrunkName = "Fallen pine trunk";
        internal const string WestName = "West support stone";
        internal const string EastName = "East support stone";
        internal const string DetailsName = "Deadfall surface details";
        internal const float MinimumTrunkY = 1.672f;
        private const int BarkSides = 16;
        private const int StoneSides = 9;
        private static readonly Color BarkDark = new(.25f, .195f, .147f, .5f);
        private static readonly Color BarkSun = new(.40f, .320f, .248f, .5f);
        private static readonly Color WoodOld = new(.54f, .441f, .306f, 0f);
        private static readonly Color WoodPale = new(.64f, .530f, .375f, 0f);
        private static readonly Color GraniteDark = new(.235f, .279f, .301f, 1f);
        private static readonly Color GraniteLight = new(.398f, .433f, .444f, 1f);

        // Coordinates: local +X follows the log east, local +Z is the walk-through.
        // x, lowest y, z, vertical radius and width radius, in metres.
        private static readonly Section[] Trunk =
        {
            new(-2.33f, 1.740f, -.176f, .320f, .354f),
            new(-1.84f, MinimumTrunkY, -.105f, .365f, .362f),
            ApertureSection(-1.19f),
            ApertureSection(.10f),
            ApertureSection(1.19f),
            new(1.76f, 1.679f, .116f, .282f, .276f),
            new(2.30f, 1.735f, .147f, .239f, .229f),
        };

        // Same path-facing silhouette across the opening on both sides of the log,
        // so straight walking contact doesn't steer the hiker sideways. Ends still taper.
        private static Section ApertureSection(float x) => new(x, MinimumTrunkY, .018f, .327f, .342f);

        // x / z drift, y, half-width, half-depth. The log is lodged in two
        // asymmetric, buried outcrops: a long north-flared western slab and
        // a low southern ledge with a smaller high fracture on the east.
        private static readonly Section[] West =
        {
            new(-2.125f, -.207f, .370f, .848f, 1.573f),
            new(-2.120f, .210f, .354f, .837f, 1.563f),
            new(-2.137f, .652f, .214f, .777f, 1.387f),
            new(-2.103f, 1.186f, .035f, .606f, 1.036f),
            new(-1.958f, 1.733f, -.117f, .364f, .456f),
        };
        private static readonly Section[] East =
        {
            new(1.808f, -.197f, -.394f, .515f, 1.321f),
            new(1.810f, .250f, -.371f, .527f, 1.294f),
            new(1.844f, .587f, -.314f, .496f, 1.162f),
            new(1.824f, 1.029f, -.153f, .417f, .826f),
            new(1.768f, 1.752f, .109f, .295f, .334f),
        };
        private static readonly float[] WestFractures = { .045f, .095f, .063f, -.077f, -.108f, -.021f, .082f, .041f, -.031f };
        private static readonly float[] EastFractures = { -.070f, -.026f, .092f, .069f, .008f, -.089f, -.049f, .078f, .035f };
        private static readonly float[] WestStrata = { .28f, .42f, .33f, .58f, .64f };
        private static readonly float[] EastStrata = { .25f, .31f, .53f, .40f, .63f };
        private static readonly float[] BarkTooth = { 0f, .012f, -.010f, .017f, -.008f, .010f, -.009f, .014f,
                                                       -.004f, .011f, -.014f, .006f, .012f, -.012f, .010f, -.005f };
        private static readonly float[] BrokenEdge = { .031f, -.039f, .065f, -.020f, .049f, -.028f, .009f, -.069f,
                                                         .025f, -.007f, .057f, -.051f, .014f, .055f, -.033f, .006f };
        private static readonly float[] StoneCut = { 1f, .86f, 1.015f, .91f, .98f, .913f, 1.011f, .84f, .965f };

        internal static bool TryBuild(Transform parent, Vector3 origin, float yawDegrees,
                                      Material campMaterial, out GameObject root)
        {
            root = null;
            if (parent == null || parent.Find(RootName) != null || !Finite(origin) || !float.IsFinite(yawDegrees)
                || (parent.lossyScale - Vector3.one).sqrMagnitude > .000001f
                || campMaterial == null || campMaterial.shader == null
                || campMaterial.shader.name != "Trekking/Camp Prop" || !campMaterial.shader.isSupported)
                return false;

            GameObject candidate = null;
            ValleyDeadfallArt owned = null;
            try
            {
                candidate = new GameObject(RootName);
                candidate.SetActive(false);
                candidate.transform.SetParent(parent, false);
                candidate.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, yawDegrees, 0f));
                owned = candidate.AddComponent<ValleyDeadfallArt>();
                var trunk = BuildTrunk();
                var west = BuildStone(West, false);
                var east = BuildStone(East, true);
                var details = new Geometry();
                AddBranchStub(details, new Vector3(-.94f, 2.215f, -.139f),
                    new Vector3(-1.093f, 2.518f, -.363f), .104f, .049f);
                AddBranchStub(details, new Vector3(.868f, 2.188f, .263f),
                    new Vector3(.696f, 2.391f, .443f), .081f, .034f);

                Emit(TrunkName, candidate.transform, campMaterial, owned, trunk, false);
                Emit(WestName, candidate.transform, campMaterial, owned, west, true);
                Emit(EastName, candidate.transform, campMaterial, owned, east, true);
                Emit(DetailsName, candidate.transform, campMaterial, owned, details, false);
                candidate.SetActive(true);
                root = candidate;
                return true;
            }
            catch (Exception ex)
            {
                if (owned != null) owned.Release();
                if (candidate != null) ValleyDeadfallArt.DestroyOwned(candidate);
                Debug.LogWarning("ValleyTrail deadfall art was not installed: " + ex.Message);
                return false;
            }
        }

        private static Geometry BuildTrunk()
        {
            var g = new Geometry();
            for (int row = 0; row < Trunk.Length; row++)
            {
                Section p = Trunk[row];
                int toothPhase = row >= 2 && row <= 4 ? 1 : row / 2;
                for (int j = 0; j < BarkSides; j++)
                {
                    float a = j * (2f * Mathf.PI / BarkSides);
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float tooth = BarkTooth[(j + toothPhase) % BarkSides];
                    float broken = row == 0 ? -.72f * BrokenEdge[j] : row == Trunk.Length - 1 ? BrokenEdge[j] : 0f;
                    float low = p.B + (p.R + tooth) * (1f - c);
                    float width = (p.S + tooth) * s;
                    g.Add(new Vector3(p.A + broken, Mathf.Max(MinimumTrunkY, low), p.C + width),
                        Color.Lerp(BarkDark, BarkSun, .42f + .24f * (1f - c) + 6.4f * tooth));
                }
                if (row > 0) g.Join((row - 1) * BarkSides, row * BarkSides, BarkSides);
            }
            BrokenCap(g, 0, false);
            BrokenCap(g, (Trunk.Length - 1) * BarkSides, true);
            return g;
        }

        private static void BrokenCap(Geometry g, int edge, bool east)
        {
            Vector3 center = Vector3.zero;
            for (int j = 0; j < BarkSides; j++) center += g.Vertices[edge + j];
            center /= BarkSides;
            center.y -= .033f;
            center.z += east ? -.024f : .027f;
            int from = edge;
            for (int loop = 0; loop < 3; loop++)
            {
                int to = g.Vertices.Count;
                float radius = loop == 0 ? .86f : loop == 1 ? .61f : .31f;
                for (int j = 0; j < BarkSides; j++)
                {
                    Vector3 outer = g.Vertices[edge + j];
                    Vector3 point = Vector3.Lerp(center, outer, radius);
                    point.x += (east ? 1f : -1f) * (loop == 0 ? -.011f : loop == 1 ? .005f : -.019f)
                        + BrokenEdge[(j + 2) % BarkSides] * (1f - radius) * .54f;
                    g.Add(point, Color.Lerp(WoodOld, WoodPale,
                        (loop == 1 ? .24f : .70f) + 3.6f * BrokenEdge[(j + 3) % BarkSides]));
                }
                if (east) g.Join(from, to, BarkSides);
                else g.Join(to, from, BarkSides);
                from = to;
            }
            int middle = g.Add(center + (east ? -.021f : .026f) * Vector3.right, WoodOld);
            g.Cap(from, BarkSides, middle, east);
        }

        private static Geometry BuildStone(Section[] sections, bool east)
        {
            var g = new Geometry();
            for (int row = 0; row < sections.Length; row++)
            {
                Section s = sections[row];
                for (int j = 0; j < StoneSides; j++)
                {
                    int cut = (j + row + (east ? 4 : 0)) % StoneSides;
                    float a = (j + (east ? -.11f : .17f)) * (2f * Mathf.PI / StoneSides);
                    float c = Mathf.Cos(a), z = Mathf.Sin(a), r = StoneCut[cut];
                    float fracture = (east ? EastFractures : WestFractures)[(j + (row == 3 ? 1 : 0)) % StoneSides];
                    float tilt = (east ? -.031f : .034f) * c + (east ? .048f : -.064f) * z;
                    float scale = row == 0 ? .20f : row == 4 ? .46f : 1f;
                    float step = scale * (tilt + fracture);
                    Vector3 point = new(s.A + c * s.R * r, s.B + step, s.C + z * s.S * r);
                    float shade = (east ? EastStrata : WestStrata)[row] + 2.1f * (r - .94f) + .55f * fracture;
                    g.Add(point, Color.Lerp(GraniteDark, GraniteLight, shade));
                }
                if (row > 0) g.Join((row - 1) * StoneSides, row * StoneSides, StoneSides);
            }
            Section bottom = sections[0], top = sections[sections.Length - 1];
            g.Cap(0, StoneSides, g.Add(new Vector3(bottom.A, bottom.B - .012f, bottom.C), GraniteDark), false);
            g.Cap((sections.Length - 1) * StoneSides, StoneSides,
                g.Add(new Vector3(top.A, top.B + .026f, top.C), GraniteLight), true);
            return g;
        }

        // The two small weathered broken branch bases angle up, never into the aperture.
        private static void AddBranchStub(Geometry g, Vector3 from, Vector3 to, float baseRadius, float tipRadius)
        {
            int start = g.Vertices.Count;
            const int sides = 8;
            Vector3 axis = (to - from).normalized;
            Vector3 side = Vector3.Cross(Vector3.right, axis).normalized;
            Vector3 radial = Vector3.Cross(axis, side);
            for (int row = 0; row < 3; row++)
            {
                for (int j = 0; j < sides; j++)
                {
                    float a = (j + .12f) * (2f * Mathf.PI / sides);
                    float bark = BrokenEdge[(j * 2 + 1) % BarkSides];
                    Vector3 circle = radial * Mathf.Cos(a) + side * Mathf.Sin(a);
                    Vector3 p = (row == 0 ? from : row == 1 ? to : to + axis * (.014f + bark * .37f))
                        + circle * ((row == 0 ? baseRadius : tipRadius * (row == 1 ? 1f : .67f)) + bark * .18f);
                    g.Add(p, row < 2 ? Color.Lerp(BarkDark, BarkSun, .62f + bark * 2f) : WoodPale);
                }
                if (row > 0) g.Join(start + (row - 1) * sides, start + row * sides, sides);
            }
            g.Cap(start, sides, g.Add(from - axis * .015f, BarkDark), false);
            g.Cap(start + 2 * sides, sides, g.Add(to + axis * .017f, WoodOld), true);
        }

        private static void Emit(string name, Transform root, Material material, ValleyDeadfallArt owned,
                                 Geometry geometry, bool faceted)
        {
            if (faceted) geometry = geometry.SplitFaces();
            var mesh = new Mesh { name = name + " (original local mesh)" };
            owned.Own(mesh);
            mesh.SetVertices(geometry.Vertices);
            mesh.SetColors(geometry.Colors);
            mesh.SetTriangles(geometry.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            // Readable mesh is intentional: an approved static collider can share this exact surface.
            var node = new GameObject(name);
            node.transform.SetParent(root, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private static bool Finite(Vector3 p)
            => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);

        private readonly struct Section
        {
            public readonly float A, B, C, R, S;
            public Section(float a, float b, float c, float r, float s) => (A, B, C, R, S) = (a, b, c, r, s);
        }

        private sealed class Geometry
        {
            public readonly List<Vector3> Vertices = new();
            public readonly List<Color> Colors = new();
            public readonly List<int> Triangles = new();

            public int Add(Vector3 vertex, Color tint)
            {
                int n = Vertices.Count;
                Vertices.Add(vertex);
                Colors.Add(tint);
                return n;
            }

            private void Triangle(int a, int b, int c)
            {
                Triangles.Add(a);
                Triangles.Add(b);
                Triangles.Add(c);
            }

            // Triples consistently outward for X-axial pine / Y-axial stones and stubs.
            public void Join(int from, int to, int sides)
            {
                for (int j = 0; j < sides; j++)
                {
                    int k = (j + 1) % sides;
                    Triangle(from + j, to + j, to + k);
                    Triangle(from + j, to + k, from + k);
                }
            }

            public void Cap(int edge, int sides, int center, bool reverse)
            {
                for (int j = 0; j < sides; j++)
                {
                    int k = (j + 1) % sides;
                    if (reverse) Triangle(center, edge + k, edge + j);
                    else Triangle(center, edge + j, edge + k);
                }
            }

            public Geometry SplitFaces()
            {
                var split = new Geometry();
                for (int i = 0; i < Triangles.Count; i++)
                {
                    int src = Triangles[i];
                    split.Triangles.Add(split.Add(Vertices[src], Colors[src]));
                }
                return split;
            }
        }
        // The borrowed site material/texture is never touched. Only this root's generated meshes are owned.
        private readonly List<Mesh> meshes = new(4);
        private void Own(Mesh mesh) => meshes.Add(mesh);

        private void Release()
        {
            foreach (Mesh mesh in meshes) if (mesh != null) DestroyOwned(mesh);
            meshes.Clear();
        }

        private static void DestroyOwned(UnityEngine.Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void OnDestroy() => Release();
    }
}
