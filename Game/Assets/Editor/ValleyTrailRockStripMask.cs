using System;

namespace TrekkingOnline.Prototype
{
    // Authored VT-ROCK brush in world XZ, anchored at the existing Direct_041 waypoint.
    // Pure math shared by the isolated asset bake, generator and offline checks.
    internal static class ValleyTrailRockStripMask
    {
        internal const int Cells = 512;
        internal const double Origin = -256d;
        internal const double CenterX = -35.25926d;
        internal const double CenterZ = -16.814816d;
        internal const double HalfLength = 2.25d, EndBlend = .65d;
        internal const double HalfWidth = 1.0d, SideBlend = .6d;
        internal const float PeakRock = .88f;
        internal const float AlphaStep = 1f / 255f;

        // Along Direct_040 -> Direct_042. This is only an authoring direction, not new route data.
        private const double Dx = -38.17566d - -32.059418d;
        private const double Dz = -14.040817d - -19.787226d;
        private static readonly double Span = Math.Sqrt(Dx * Dx + Dz * Dz);
        private static readonly double AlongX = Dx / Span, AlongZ = Dz / Span;

        internal static int Cell(double world) => (int)Math.Floor(world - Origin);
        internal static double CenterOf(int texel) => Origin + texel + .5d;

        internal static void Bounds(out int x, out int z, out int width, out int height)
        {
            double a = HalfLength + EndBlend, b = HalfWidth + SideBlend;
            double xReach = Math.Abs(AlongX) * a + Math.Abs(AlongZ) * b;
            double zReach = Math.Abs(AlongZ) * a + Math.Abs(AlongX) * b;
            x = Cell(CenterX - xReach);
            z = Cell(CenterZ - zReach);
            width = Cell(CenterX + xReach) - x + 1;
            height = Cell(CenterZ + zReach) - z + 1;
        }

        internal static float TargetAtCell(int x, int z)
        {
            double dx = CenterOf(x) - CenterX, dz = CenterOf(z) - CenterZ;
            double along = Math.Abs(dx * AlongX + dz * AlongZ);
            double across = Math.Abs(-dx * AlongZ + dz * AlongX);
            return (float)(PeakRock * Taper(along, HalfLength, EndBlend) * Taper(across, HalfWidth, SideBlend));
        }

        private static double Taper(double value, double core, double blend)
        {
            if (value <= core) return 1d;
            if (value >= core + blend) return 0d;
            double t = (value - core) / blend;
            return 1d - t * t * (3d - 2d * t);
        }

        // Raise toward one fixed floor, never blend from the previous bake again. Other layers retain their ratios,
        // and cells below a single representable texture step are not dirtied. The patch is [z,x,layer].
        internal static int Paint(float[,,] patch, int x0, int z0, int rock, int dirt)
        {
            int layers = patch.GetLength(2), changed = 0;
            if ((uint)rock >= (uint)layers || (uint)dirt >= (uint)layers || rock == dirt)
                throw new InvalidOperationException("VT-ROCK needs separate authored rock and direct dirt layers.");
            for (int z = 0; z < patch.GetLength(0); z++)
            for (int x = 0; x < patch.GetLength(1); x++)
            {
                float target = TargetAtCell(x0 + x, z0 + z);
                if (target <= AlphaStep) continue;
                float otherSum = 0f;
                for (int layer = 0; layer < layers; layer++)
                {
                    float w = patch[z, x, layer];
                    if (!(w >= 0f && w <= 1f))
                        throw new InvalidOperationException($"Bad alpha at ({x0 + x},{z0 + z}), layer {layer}.");
                    if (layer != rock) otherSum += w;
                }

                float prior = patch[z, x, rock];
                if (Math.Abs(prior + otherSum - 1f) > .025f || prior + patch[z, x, dirt] < .80f)
                    throw new InvalidOperationException($"VT-ROCK footprint crossed other authored material at ({x0 + x},{z0 + z}).");
                if (target - prior <= AlphaStep) continue;
                if (!(otherSum > 0f)) throw new InvalidOperationException("No valid residual alphamap weights.");
                float scale = (1f - target) / otherSum;
                for (int layer = 0; layer < layers; layer++)
                    patch[z, x, layer] = layer == rock ? target : patch[z, x, layer] * scale;
                changed++;
            }
            return changed;
        }
    }
}
