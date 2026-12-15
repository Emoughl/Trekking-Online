using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Locates a position on one trail polyline and measures distance along it.
    // Distances are horizontal metres (XZ only), the same convention as PrototypeRoute.MeasureTrail, so
    // TotalMeters equals the route comparison's OneWayMeters for the same waypoints. Not slope distance, not time.
    // Built once per trail array (cumulative lengths cached); Locate allocates nothing.
    public sealed class TrailPathLocator
    {
        public enum Result
        {
            OnPath,
            OffPath,
            Ambiguous,
            Invalid
        }

        // Consecutive waypoints closer than this (XZ) are treated as one repeated point.
        public const float MinSegmentMeters = 0.01f;

        // Two projections are "the same stretch of trail" when walking between them is at most this much
        // longer than the straight line between them. A larger detour means a different leg (hairpin, loop).
        public const float LocalDetourMeters = 6f;

        private readonly Vector3[] source;
        private readonly int sourceLength;
        private readonly Vector2[] xz;
        private readonly float[] heights;
        private readonly float[] cumulative;
        private readonly int count;

        public TrailPathLocator(Vector3[] points)
        {
            source = points;
            sourceLength = points != null ? points.Length : 0;
            xz = new Vector2[sourceLength];
            heights = new float[sourceLength];
            cumulative = new float[sourceLength];
            for (int i = 0; i < sourceLength; i++)
            {
                Vector3 p = points[i];
                if (!IsFinite(p.x) || !IsFinite(p.y) || !IsFinite(p.z))
                {
                    continue;
                }
                Vector2 flat = new(p.x, p.z);
                if (count > 0)
                {
                    float step = Vector2.Distance(xz[count - 1], flat);
                    if (step < MinSegmentMeters)
                    {
                        continue;
                    }
                    cumulative[count] = cumulative[count - 1] + step;
                }
                xz[count] = flat;
                heights[count] = p.y;
                count++;
            }
        }

        public bool IsValid => count >= 2;
        public int PointCount => count;
        public float TotalMeters => count > 0 ? cumulative[count - 1] : 0f;

        public bool IsBuiltFrom(Vector3[] points)
        {
            return ReferenceEquals(points, source) && points != null && points.Length == sourceLength;
        }

        // Projects onto the nearest trail point within maxLateral (XZ) and maxVertical (Y), then rejects the fix if any
        // other in-range trail point lies on a different stretch of the trail (parallel switchback leg, return loop).
        // Along one segment, (distance along the trail) - (straight distance) only grows moving away from the fix,
        // so each segment is tested exactly at the two ends of its in-range part.
        public Result Locate(Vector3 position, float maxLateral, float maxVertical, out float along, out float lateral)
        {
            along = 0f;
            lateral = float.PositiveInfinity;
            if (!IsValid || !IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z))
            {
                return Result.Invalid;
            }

            Vector2 p = new(position.x, position.z);
            float maxLateralSqr = maxLateral * maxLateral;
            float bestSqr = float.PositiveInfinity;
            Vector2 bestPoint = default;
            for (int i = 1; i < count; i++)
            {
                if (!HeightBand(i, position.y, maxVertical, out float lo, out float hi))
                {
                    continue;
                }
                Vector2 a = xz[i - 1];
                Vector2 ab = xz[i] - a;
                float t = Mathf.Clamp(Vector2.Dot(p - a, ab) / ab.sqrMagnitude, lo, hi);
                Vector2 closest = a + ab * t;
                float distSqr = (p - closest).sqrMagnitude;
                if (distSqr <= maxLateralSqr && distSqr < bestSqr)
                {
                    bestSqr = distSqr;
                    bestPoint = closest;
                    along = Mathf.Lerp(cumulative[i - 1], cumulative[i], t);
                }
            }

            if (float.IsPositiveInfinity(bestSqr))
            {
                return Result.OffPath;
            }
            lateral = Mathf.Sqrt(bestSqr);

            for (int i = 1; i < count; i++)
            {
                if (!HeightBand(i, position.y, maxVertical, out float lo, out float hi))
                {
                    continue;
                }
                // Part of the segment inside the lateral disk: |a + ab t - p|^2 <= r^2.
                Vector2 a = xz[i - 1];
                Vector2 ab = xz[i] - a;
                Vector2 ap = a - p;
                float qa = ab.sqrMagnitude;
                float qb = Vector2.Dot(ab, ap);
                float disc = qb * qb - qa * (ap.sqrMagnitude - maxLateralSqr);
                if (disc < 0f)
                {
                    continue;
                }
                float root = Mathf.Sqrt(disc);
                float t0 = Mathf.Max(lo, (-qb - root) / qa);
                float t1 = Mathf.Min(hi, (-qb + root) / qa);
                if (t0 > t1)
                {
                    continue;
                }
                if (IsOtherStretch(i, t0, along, bestPoint) || IsOtherStretch(i, t1, along, bestPoint))
                {
                    return Result.Ambiguous;
                }
            }
            return Result.OnPath;
        }

        private bool IsOtherStretch(int segment, float t, float along, Vector2 fixPoint)
        {
            Vector2 q = Vector2.Lerp(xz[segment - 1], xz[segment], t);
            float s = Mathf.Lerp(cumulative[segment - 1], cumulative[segment], t);
            return Mathf.Abs(s - along) - Vector2.Distance(q, fixPoint) > LocalDetourMeters;
        }

        // Part of segment (as t in [0,1]) whose trail height is within maxVertical of y.
        private bool HeightBand(int segment, float y, float maxVertical, out float lo, out float hi)
        {
            float ya = heights[segment - 1];
            float dy = heights[segment] - ya;
            lo = 0f;
            hi = 1f;
            if (Mathf.Abs(dy) < 1e-5f)
            {
                return Mathf.Abs(y - ya) <= maxVertical;
            }
            float u0 = (y - maxVertical - ya) / dy;
            float u1 = (y + maxVertical - ya) / dy;
            lo = Mathf.Max(0f, Mathf.Min(u0, u1));
            hi = Mathf.Min(1f, Mathf.Max(u0, u1));
            return lo <= hi;
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
