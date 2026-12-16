using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // One source for the alpine cirque layout of ValleyTrail (Draft, see Docs/05-WorldDesign/ALPINE_CIRQUE_PROPOSAL.md).
    // The scene builder and the runtime read the same numbers. The layout is an original design for this
    // project: a forested south valley, a switchback step, a moraine lip with the lookout, and a tarn behind it.
    public static class ValleyTrailLayout
    {
        public static readonly Vector3 TerrainOrigin = new(-256f, 0f, -256f);
        public static readonly Vector3 TerrainSize = new(512f, 200f, 512f);

        public static readonly Vector2 Trailhead = new(0f, -200f);
        public static readonly Vector2 Junction = new(0f, -176f);
        public static readonly Vector2 Lookout = new(-4f, 98f);

        // XZ control points from the trailhead to the lookout. Heights come from the valley profile.
        // Direct: west side, short switchbacks up the step (~360 m, about 9-10 deg on average).
        public static readonly Vector2[] DirectControls =
        {
            Trailhead, Junction,
            new(-12f, -152f), new(-22f, -118f), new(-28f, -84f), new(-32f, -56f),
            new(-22f, -40f), new(-20f, -32f), new(-42f, -10f), new(-44f, -2f),
            new(-22f, 22f), new(-20f, 30f), new(-42f, 52f), new(-44f, 60f),
            new(-24f, 82f), new(-14f, 92f), Lookout
        };

        // Gentle: east side along the creek, past the campsite, long switchbacks, then along the lip (~630 m, ~5-6 deg).
        public static readonly Vector2[] GentleControls =
        {
            Trailhead, Junction,
            new(14f, -160f), new(28f, -130f), new(36f, -100f), new(44f, -72f), new(52f, -50f),
            new(62f, -40f), new(64f, -32f), new(16f, -18f), new(10f, -10f), new(64f, 6f), new(68f, 14f),
            new(16f, 30f), new(12f, 38f), new(64f, 54f), new(68f, 62f), new(18f, 76f), new(14f, 84f),
            new(52f, 92f), new(40f, 99f), new(16f, 102f), Lookout
        };

        // Small rest clearing beside the Gentle trail at the foot of the switchbacks.
        public static readonly Vector2 CampSite = new(40f, -44f);

        // Tarn (glacial lake) in the cirque behind the lip. Rotated ellipse, flat water level.
        public static readonly Vector2 TarnCenter = new(40f, 150f);
        public const float TarnRadiusX = 58f;
        public const float TarnRadiusZ = 36f;
        public const float TarnYawDegrees = 18f;
        public const float TarnLevel = 78.8f;

        // Pines grow below this height; meadow grass stops a little higher.
        public const float TreelineY = 74f;
        public const float GrassMaxY = 104f;

        // Creek: the tarn outlet, down the east side of the step and the valley to the south edge.
        // Keys are (x, water y, z), sorted by z. x uses Catmull-Rom, the water level is piecewise linear.
        private static readonly Vector3[] CreekKeys =
        {
            new(60f, 13.8f, -256f), new(58f, 16.5f, -200f), new(62f, 21.5f, -130f), new(70f, 26.5f, -80f),
            new(80f, 31.0f, -40f), new(86f, 44.0f, 0f), new(92f, 58.0f, 40f), new(96f, 72.5f, 80f),
            new(96f, 77.4f, 100f), new(88f, 78.5f, 118f), new(70f, TarnLevel, 140f), new(60f, TarnLevel, 156f)
        };

        public const float CreekEndZ = -256f;
        public const float CreekRibbonHalfWidth = 3.1f; // rendered water ribbon, not the wider F refill reach
        private static float ribbonStartZ = float.NaN;

        // Upstream end of the running creek: where its centre line enters the tarn.
        public static float CreekStartZ
        {
            get
            {
                if (float.IsNaN(ribbonStartZ))
                {
                    ribbonStartZ = CreekKeys[^1].z;
                    for (float z = 100f; z <= CreekKeys[^1].z; z += .25f)
                    {
                        if (TarnRadius01(CreekCenterX(z), z) < .97f)
                        {
                            ribbonStartZ = z;
                            break;
                        }
                    }
                }
                return ribbonStartZ;
            }
        }

        public static bool HasCreek(float z) => z >= CreekEndZ && z <= CreekStartZ;

        public static float CreekCenterX(float z)
        {
            int i = KeyIndex(z);
            Vector3 p1 = CreekKeys[i], p2 = CreekKeys[i + 1];
            Vector3 p0 = CreekKeys[Mathf.Max(0, i - 1)], p3 = CreekKeys[Mathf.Min(CreekKeys.Length - 1, i + 2)];
            float t = Mathf.Clamp01((z - p1.z) / (p2.z - p1.z));
            float t2 = t * t, t3 = t2 * t;
            return .5f * (2f * p1.x + (-p0.x + p2.x) * t + (2f * p0.x - 5f * p1.x + 4f * p2.x - p3.x) * t2
                + (-p0.x + 3f * p1.x - 3f * p2.x + p3.x) * t3);
        }

        public static float CreekWaterY(float z)
        {
            int i = KeyIndex(z);
            Vector3 a = CreekKeys[i], b = CreekKeys[i + 1];
            return Mathf.Lerp(a.y, b.y, Mathf.Clamp01((z - a.z) / (b.z - a.z)));
        }

        internal static bool IsInsideCreekRibbon(float x, float z) =>
            HasCreek(z) && Mathf.Abs(x - CreekCenterX(z)) <= CreekRibbonHalfWidth;

        internal static bool IsSubmergedCreekSupport(Vector3 contact)
        {
            // Small edge allowance for sampled ribbon/terrain height at the waterline, not a wading mechanic.
            // Do not apply this to dry bank rock outside the ribbon or to the higher bridge over it.
            const float waterlineTolerance = .025f;
            return IsInsideCreekRibbon(contact.x, contact.z) && contact.y < CreekWaterY(contact.z) - waterlineTolerance;
        }

        // Only used after a saved point inside the actual ribbon failed its original-pose check.
        // A low collider at the cut bank edge can pass the body fit while the feet still overhang water.
        internal static bool IsBelowCreekRecoveryShelf(Vector3 contact) =>
            HasCreek(contact.z) && contact.y < CreekWaterY(contact.z) + .025f;

        // dx/dz of the centre line, used by the creek shader to bend ripples with the channel.
        public static float CreekSlope(float z) => (CreekCenterX(z + .5f) - CreekCenterX(z - .5f));

        private static int KeyIndex(float z)
        {
            for (int i = 0; i < CreekKeys.Length - 2; i++)
            {
                if (z < CreekKeys[i + 1].z) return i;
            }
            return CreekKeys.Length - 2;
        }

        // 0 at the tarn centre, 1 on the shoreline ellipse.
        public static float TarnRadius01(float x, float z)
        {
            float dx = x - TarnCenter.x, dz = z - TarnCenter.y;
            float r = TarnYawDegrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            float u = (dx * c + dz * s) / TarnRadiusX;
            float v = (-dx * s + dz * c) / TarnRadiusZ;
            return Mathf.Sqrt(u * u + v * v);
        }

        // Smooth valley-floor profile along Z: an easy valley, a steeper glacial step, then the lip and the cirque.
        private static float[] profile;
        private const float ProfileStep = .5f;

        public static float ValleyProfile(float z)
        {
            if (profile == null)
            {
                int count = Mathf.CeilToInt(TerrainSize.z / ProfileStep) + 1;
                profile = new float[count];
                for (int i = 1; i < count; i++)
                {
                    float z0 = TerrainOrigin.z + (i - 1) * ProfileStep, z1 = z0 + ProfileStep;
                    profile[i] = profile[i - 1] + ProfileStep * .5f * (Grade(z0) + Grade(z1));
                }
                float offset = 20f - profile[Mathf.RoundToInt((Trailhead.y - TerrainOrigin.z) / ProfileStep)];
                for (int i = 0; i < count; i++) profile[i] += offset;
            }
            float f = Mathf.Clamp((z - TerrainOrigin.z) / ProfileStep, 0f, profile.Length - 1.001f);
            int k = (int)f;
            return Mathf.Lerp(profile[k], profile[k + 1], f - k);
        }

        private static float Grade(float z)
        {
            const float valley = .0889f, step = .36f;
            float g = valley + (step - valley) * SmoothStep(-56f, -28f, z);
            g += (-.10f - step) * SmoothStep(84f, 102f, z);
            g += .10f * SmoothStep(110f, 124f, z);
            return g;
        }

        public static float SmoothStep(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
