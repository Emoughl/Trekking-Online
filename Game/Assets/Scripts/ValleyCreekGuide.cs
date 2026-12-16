using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // One startup-only replacement for the short west-bank section of Plan 2. The authored
    // trail stays intact for walking, water access, site checks and an all-or-nothing fallback.
    internal sealed class ValleyCreekGuide
    {
        internal readonly Vector3[] Trail;
        internal readonly Vector3[] Crossing;
        private readonly Bounds first, second;
        private readonly Func<float, float, float> terrain;
        private const float ReturnWest = 66.161f, ReturnEast = 85.161f;

        private ValleyCreekGuide(Vector3[] trail, Vector3[] crossing, Bounds first, Bounds second,
            Func<float, float, float> terrain)
        {
            Trail = trail;
            Crossing = crossing;
            this.first = first;
            this.second = second;
            this.terrain = terrain;
        }

        internal static ValleyCreekGuide FromScene(Transform scenery, Vector3[] original, Func<float, float, float> ground)
        {
            // The second collider has just been built. Use the actual enabled boxes, never the
            // broader player proximity test or a synthetic plane with the expected dimensions.
            Physics.SyncTransforms();
            if (!Deck("Creek Footbridge/Deck Collider", out Bounds a)
                || !Deck("Creek Return Footbridge/Deck Collider", out Bounds b)) return null;
            return Create(original, ground, a, b);

            bool Deck(string path, out Bounds bounds)
            {
                bounds = default;
                Transform t = scenery.Find(path);
                if (t == null || !t.gameObject.activeInHierarchy || t.rotation != Quaternion.identity
                    || !t.TryGetComponent(out BoxCollider box) || !box.enabled || box.isTrigger) return false;
                bounds = box.bounds;
                return true;
            }
        }

        private static bool Matches(Bounds deck, float west, float east, float z, float top) =>
            Mathf.Abs(deck.min.x - west) < .01f && Mathf.Abs(deck.max.x - east) < .01f
            && Mathf.Abs(deck.center.z - z) < .01f && Mathf.Abs(deck.max.y - top) < .01f
            && Mathf.Abs(deck.extents.z - ValleyCreekBridge.HalfWidth) < .01f && deck.size.y > 0f;

        private static Vector2 XZ(Vector3 p) => new(p.x, p.z);

        internal static ValleyCreekGuide Create(Vector3[] original, Func<float, float, float> ground, Bounds a, Bounds b)
        {
            if (original == null || ground == null ||
                !Matches(a, ValleyCreekBridge.SillWestX, ValleyCreekBridge.SillEastX,
                    ValleyCreekBridge.DeckZ, ValleyCreekBridge.DeckTopY) ||
                !Matches(b, 62.961f, 86.561f, -58f, 30.75f)) return null;

            // Enter inside segment 28→29, rejoin exactly at 32 before camp. Reject a moved or
            // re-authored tie rather than drawing an unverified straight line through scenery.
            const int lastBefore = 28, rejoin = 32;
            if (original.Length <= rejoin + 1) return null;
            foreach (Vector3 p in original)
                if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z)) return null;
            if (Vector2.Distance(XZ(original[lastBefore]), new(45.471436f, -67.332275f)) > .01f ||
                Vector2.Distance(XZ(original[lastBefore + 1]), new(46.672455f, -63.528107f)) > .01f ||
                Vector2.Distance(XZ(original[rejoin]), new(51.44507f, -51.034424f)) > .01f) return null;

            Vector2[] controls =
            {
                new(46.08934f, -65.37511f), new(60.823f, a.center.z),
                new(ValleyCreekBridge.DeckWestX, a.center.z), new(ValleyCreekBridge.DeckEastX, a.center.z),
                new(83.823f, a.center.z), new(87.561f, b.center.z),
                new(ReturnEast, b.center.z), new(ReturnWest, b.center.z),
                new(61.961f, b.center.z), new(54f, -55.75f), XZ(original[rejoin])
            };
            var crossing = new List<Vector3>(48);
            float lastY = 0f;
            for (int i = 1; i < controls.Length; i++)
            {
                Vector2 start = controls[i - 1], end = controls[i];
                float length = Vector2.Distance(start, end);
                int steps = Mathf.CeilToInt(length / .18f);
                // Check the seams densely, but keep waypoints far enough apart for the minimap's
                // dotted line. Retain both endpoints of every visible span and all direction changes.
                for (int k = i == 1 ? 0 : 1; k <= steps; k++)
                {
                    Vector2 p = Vector2.Lerp(start, end, k / (float)steps);
                    float terrain = ground(p.x, p.y);
                    float y = Top(a, p.x, p.y, Top(b, p.x, p.y, terrain));
                    if (!float.IsFinite(terrain) || !(y >= ValleyTrailLayout.CreekWaterY(p.y) + .25f)
                        || (k > 0 && Mathf.Abs(y - lastY) > .75f * length / steps + .004f)) return null;
                    lastY = y;
                    if (k == 0 || k == steps || (k % 10 == 0 && steps - k >= 5))
                        crossing.Add(new Vector3(p.x, y, p.y));
                }
            }
            if (Mathf.Abs(lastY - original[rejoin].y) > .01f) return null;
            crossing[^1] = original[rejoin];
            var trail = new List<Vector3>(original.Length + crossing.Count);
            for (int i = 0; i <= lastBefore; i++) trail.Add(original[i]);
            trail.AddRange(crossing);
            for (int i = rejoin + 1; i < original.Length; i++) trail.Add(original[i]);
            return new ValleyCreekGuide(trail.ToArray(), crossing.ToArray(), a, b, ground);
        }

        private static float Top(Bounds deck, float x, float z, float ground) =>
            x >= deck.min.x && x <= deck.max.x && z >= deck.min.z && z <= deck.max.z
                ? Mathf.Max(ground, deck.max.y) : ground;

        internal float WalkingHeight(float x, float z, float ground) =>
            Top(first, x, z, Top(second, x, z, ground));

        // A 3.5 m vertical fix would count a submerged bed as a deck and the normal lateral
        // radius could count a swimmer beside the rails. Restrict only the two crossing bands.
        internal bool CanFollow(Vector3 p, float radius) =>
            Supported(first, ValleyCreekBridge.DeckWestX, ValleyCreekBridge.DeckEastX, p, radius)
            && Supported(second, ReturnWest, ReturnEast, p, radius);

        private bool Supported(Bounds deck, float west, float east, Vector3 p, float radius)
        {
            float lateral = Mathf.Abs(p.z - deck.center.z);
            if (lateral > radius || p.x < deck.min.x || p.x > deck.max.x) return true;
            bool sill = p.x < west || p.x > east;
            if (lateral > deck.extents.z)
                return sill && p.y >= ValleyTrailLayout.CreekWaterY(p.z) + .25f;
            // Buried sills meet higher dry ground. Keep the same half-metre tolerance against
            // that actual support, not against the timber under it, including at lateral offsets.
            float support = sill ? Mathf.Max(deck.max.y, terrain(p.x, p.z)) : deck.max.y;
            return Mathf.Abs(p.y - support) <= .5f;
        }
    }
}
