using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // GDD v0.3 §27/28: world-only trail marks at the three turns of the optional two-bridge arm.
    // Authored approach headings, not dynamic signs or new points on the route. No collision or survey target.
    internal static class ValleyCreekBlazes
    {
        private const float FaceHeight = 1.50f;
        private const float FootprintRadius = .50f; // outward bounds of a .94 x .13 m board, including paint
        private const float ReservedTrailRadius = .85f; // same maximum walking strip the bridge site guard can reserve

        private readonly struct Turn
        {
            internal readonly Vector2 Site, In, Out;

            internal Turn(Vector2 site, Vector2 previous, Vector2 turn, Vector2 next)
            {
                Site = site;
                In = (turn - previous).normalized;
                Out = (next - turn).normalized;
            }

            internal Vector3 Front => new(-In.x, 0f, -In.y);
            internal float GlyphAngle
            {
                get
                {
                    // The camera-facing board's +X is to the hiker's left. Forward along the approach is up on the sign.
                    float left = In.x * Out.y - In.y * Out.x;
                    float ahead = Vector2.Dot(In, Out);
                    return Mathf.Atan2(ahead, left) * Mathf.Rad2Deg;
                }
            }
        }

        private static readonly Turn[] Turns =
        {
            new(new(47.80f, -68.00f), new(45.471436f, -67.332275f), new(46.08934f, -65.37511f), new(60.823f, -70.5f)),
            new(new(85.95f, -70.35f), new(82.323f, -70.5f), new(83.823f, -70.5f), new(87.561f, -58f)),
            new(new(60.20f, -59.65f), new(66.161f, -58f), new(61.961f, -58f), new(54f, -55.75f))
        };

        internal static void Build(Transform scenery, Transform signs, ValleyCreekGuide guide, Vector3[] original,
            Func<float, float, float> ground, Material timber, List<Mesh> owned)
        {
            if (guide == null || scenery == null || signs == null || timber == null) return;
            // Reuse the authored Cube mesh, Gentle blue and the cream of the actual fork arrow.
            Transform blaze = signs.Find("Gentle Creek Signpost/Primary Trail Blaze");
            Transform arrow = signs.Find("Junction Signpost/Gentle Long Sign/Shaft");
            if (blaze == null || arrow == null || !blaze.TryGetComponent(out MeshFilter source)
                || source.sharedMesh == null || !blaze.TryGetComponent(out Renderer paint)
                || paint.sharedMaterial == null || !arrow.TryGetComponent(out Renderer ink) || ink.sharedMaterial == null) return;
            BuildAtSites(scenery, guide, original, ground, timber, source.sharedMesh, paint.sharedMaterial, ink.sharedMaterial, owned);
        }

        private static void BuildAtSites(Transform scenery, ValleyCreekGuide guide, Vector3[] original, Func<float, float, float> ground,
            Material timber, Mesh cube, Material blue, Material cream, List<Mesh> owned)
        {
            Vector3[] anchors = new Vector3[Turns.Length];
            for (int i = 0; i < Turns.Length; i++)
            {
                Vector2 p = Turns[i].Site;
                float y = ground(p.x, p.y);
                // Fail closed as a set: no half-signposted arm if a future edit moves either path or floods one site.
                if (!float.IsFinite(y) || y - ValleyTrailLayout.CreekWaterY(p.y) < 1f
                    || DistanceTo(p, guide.Crossing) < ReservedTrailRadius + FootprintRadius
                    || DistanceTo(p, original) < ReservedTrailRadius + FootprintRadius) return;
                anchors[i] = new Vector3(p.x, y, p.y);
            }

            Mesh glyph = MakeGlyph();
            owned.Add(glyph); // destroyed by the same Course owner as the existing procedural scenery meshes
            var group = new GameObject("Creek Through Trail Blazes");
            group.transform.SetParent(scenery, false);
            for (int i = 0; i < Turns.Length; i++)
            {
                var marker = new GameObject($"Gentle Creek Blaze {i + 1}");
                marker.transform.SetParent(group.transform, false);
                marker.transform.SetPositionAndRotation(anchors[i], Quaternion.LookRotation(Turns[i].Front, Vector3.up));
                Add(marker.transform, "Timber Post", cube, timber, new(0f, .72f, -.033f), new(.12f, 1.56f, .12f));
                Add(marker.transform, "Blank Timber Back", cube, timber, new(0f, FaceHeight, 0f), new(.94f, .74f, .105f));
                Add(marker.transform, "Gentle Blue Face", cube, blue, new(0f, FaceHeight, .056f), new(.89f, .69f, .012f));
                Transform front = Add(marker.transform, "Outbound Arrow Front", glyph, cream, new(0f, FaceHeight, .066f),
                    Vector3.one, ShadowCastingMode.Off);
                front.localRotation = Quaternion.AngleAxis(Turns[i].GlyphAngle, Vector3.forward);
            }
        }

        private static Transform Add(Transform parent, string name, Mesh mesh, Material material, Vector3 center, Vector3 size,
            ShadowCastingMode shadow = ShadowCastingMode.On)
        {
            var part = new GameObject(name);
            Transform t = part.transform;
            t.SetParent(parent, false);
            t.localPosition = center;
            t.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow;
            return t;
        }

        private static Mesh MakeGlyph()
        {
            // One shared, one-sided glyph: shaft and tip face +Z only. The opaque timber hides it from reverse travel.
            var mesh = new Mesh { name = "Creek Blaze Arrow" };
            mesh.vertices = new Vector3[]
            {
                new(-.30f, -.06f), new(.055f, -.06f), new(.055f, -.18f), new(.30f, 0f),
                new(.055f, .18f), new(.055f, .06f), new(-.30f, .06f)
            };
            mesh.triangles = new[] { 0, 1, 5, 0, 5, 6, 2, 3, 4 };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float DistanceTo(Vector2 p, Vector3[] path)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = new(path[i - 1].x, path[i - 1].z);
                Vector2 ab = new Vector2(path[i].x, path[i].z) - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, (p - a - ab * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }
    }
}
