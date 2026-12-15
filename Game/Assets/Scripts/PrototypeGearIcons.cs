using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Original hotbar artwork. Bake the six small illustrations only once, independently of HUD scale.
    internal static class PrototypeGearIcons
    {
        private static readonly Texture2D[] Icons = new Texture2D[PrototypeHud.ActionCount];

        public static void Draw(Rect rect, HudIcon icon)
        {
            if (Event.current.type != EventType.Repaint) return;
            int index = (int)icon;
            if ((uint)index >= Icons.Length) return;
            if (Icons[index] == null) Icons[index] = new Canvas().Bake(icon);
            GUI.DrawTexture(rect, Icons[index], ScaleMode.ScaleToFit);
        }

        // Design coordinates are 48 x 48, origin at top left. Mipmaps soften the edges at smaller sizes.
        private sealed class Canvas
        {
            private const int Size = 96;
            private readonly Color32[] pixels = new Color32[Size * Size];

            public Texture2D Bake(HudIcon icon)
            {
                switch (icon)
                {
                    case HudIcon.Map: Map(); break;
                    case HudIcon.Reset: ResetArrow(); break;
                    case HudIcon.Camera: Camera(); break;
                    case HudIcon.Rest: Tent(); break;
                    case HudIcon.Water: Flask(); break;
                    case HudIcon.Condition: Kit(); break;
                }

                var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
                {
                    name = "HUD " + icon,
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Trilinear,
                    mipMapBias = -.45f,
                    wrapMode = TextureWrapMode.Clamp
                };
                PrototypeHud.SetArtwork(texture, pixels);
                return texture;
            }

            private void Map()
            {
                Path(0x20190f, 2,14, 16,8, 30,13, 45,7, 46,39, 31,45, 17,40, 2,46);
                Path(0xffedbd, 3,13, 16,8, 30,13, 44,7, 45,37, 31,42, 17,37, 3,43);
                Path(0xc1a36c, 16,8, 30,13, 31,42, 17,37);
                Path(0xaac58a, 5,15, 16,11, 17,35, 5,39);
                Path(0x759059, 16,11, 30,16, 31,40, 17,35);
                Path(0xd2da90, 30,16, 42,11, 43,35, 31,40);
                Path(0x6499a3, 5,20, 16,23, 24,31, 31,31, 43,25, 43,28, 31,34, 23,34, 15,26, 5,23);
                Path(0xfff5cc, 15,9, 16,9, 17,36, 16,36);
                for (int i = 0; i < 5; i++) Dot(8 + i * 4, 34 - i * 3, 1.5f, 0x733620);
                Path(0x89251a, 21,11, 37,11, 29,27);
                Path(0xe34427, 21,11, 36,11, 29,24);
                Dot(29, 11, 8, 0xee4929);
                Dot(29, 11, 4, 0x9b241c);
                Dot(29, 12, 3, 0xfff1c7);
                Path(0xffaa79, 22,10, 24,6, 29,4, 25,7);
            }

            private void ResetArrow()
            {
                Dot(25, 26, 19, 0x6a360f);
                Dot(25, 24, 19, 0xffedac);
                Dot(25, 25, 18, 0xf0aa36);
                Dot(25, 26, 12, 0xbc6e18);
                Dot(25, 25, 11, 0);
                Path(0, 1,15, 24,24, 5,38, 1,38);
                Path(0x934414, 2,23, 9,5, 21,26);
                Path(0xffd667, 2,20, 9,3, 21,24);
                Path(0xe98a20, 2,20, 11,15, 21,24);
                Path(0xfff6c7, 2,20, 9,3, 10,6, 4,19);
                Path(0xffc647, 21,7, 31,7, 40,14, 33,12, 24,12);
            }

            private void Camera()
            {
                Box(6, 9, 10, 6, 2, 0xffd28d, 0xb96220);
                Path(0xc2cac8, 14,14, 19,6, 31,6, 37,14);
                Box(2, 12, 44, 29, 5, 0x939c9f, 0x222633);
                Box(3, 15, 42, 24, 3, 0x515862, 0x222737);
                Box(3, 13, 42, 5, 2, 0xf3ede1, 0x919eaa);
                Box(4, 19, 9, 19, 2, 0x373f49, 0x0d141c);
                Box(6, 21, 2, 15, 1, 0x707277, 0x3d4047);
                Box(37, 14, 6, 3, 1, 0xfff8dd, 0xf3be5c);
                Dot(26, 26, 14, 0x141921);
                Dot(26, 25, 13, 0x9daebb);
                Dot(26, 26, 12, 0x485260);
                Dot(26, 26, 10, 0x131d28);
                Dot(26, 26, 8, 0x417996);
                Dot(26, 25, 6, 0x173557);
                Dot(26, 26, 4, 0x080e1c);
                Dot(23, 22, 2.5f, 0xc0f8ff);
                Dot(30, 29, 1.5f, 0x61bee7);
            }

            private void Tent()
            {
                Path(0x201e15, 1,39, 16,7, 32,9, 47,38, 28,43);
                Path(0xffed95, 1,37, 16,6, 32,8, 46,36, 28,41);
                Path(0x9bbc3e, 16,7, 32,9, 46,36, 28,41);
                Path(0x789d30, 17,8, 36,27, 46,36, 28,41);
                Path(0x496c22, 17,9, 28,37, 45,36, 28,41);
                Path(0xb8d552, 19,8, 31,9, 43,32, 35,23);
                Path(0x648427, 3,36, 16,9, 28,40);
                Path(0x18241c, 6,36, 16,13, 24,39);
                Path(0x0e1413, 11,36, 16,13, 24,39);
                Path(0xd1e766, 16,11, 15,29, 5,36);
                Path(0x9db13b, 15,29, 9,28, 5,36);
                Path(0xffc65a, 1,37, 3,35, 5,39, 1,39);
                Path(0xffc65a, 26,40, 29,37, 31,42, 27,42);
            }

            private void Flask()
            {
                Box(15, 4, 21, 13, 6, 0xc2d4e0, 0x616c73);
                Box(18, 6, 15, 9, 4, 0, 0);
                Box(17, 9, 14, 12, 3, 0x263341, 0xbfe6f4);
                Box(12, 13, 24, 33, 7, 0xc1ecf5, 0x153c63);
                Box(13, 15, 22, 29, 6, 0x459cca, 0x123065);
                Box(15, 16, 15, 27, 5, 0x6bd5f5, 0x1865a7);
                Box(17, 18, 3, 22, 1, 0xeafcfa, 0x5db2d5);
                Box(31, 19, 2, 20, 1, 0x3f80b9, 0x173a75);
                Box(12, 24, 24, 10, 2, 0x264669, 0x142852);
                Box(15, 24, 13, 10, 1, 0x497c9c, 0x25609a);
                Path(0xe1f9ff, 24,25, 27,30, 21,30);
                Dot(24, 30, 3, 0xe1f9ff);
                Box(15, 5, 17, 7, 2, 0x878b92, 0x151c28);
                Box(16, 10, 16, 2, 1, 0xffda77, 0xc27431);
                for (int x = 17; x <= 29; x += 3) Box(x, 6, 1, 3, 0, 0xd3e4e8, 0x778d9a);
            }

            private void Kit()
            {
                Box(14, 5, 20, 13, 4, 0xd8d1bb, 0x776456);
                Box(18, 8, 12, 9, 2, 0, 0);
                Box(3, 12, 42, 31, 6, 0xff8a4e, 0x55171c);
                Box(4, 13, 39, 27, 5, 0xffb06c, 0x99211c);
                Box(4, 19, 40, 3, 0, 0xac3927, 0x671e20);
                Box(7, 16, 34, 23, 4, 0xf66d40, 0xaf201a);
                Box(10, 18, 1, 18, 0, 0xff9b70, 0xe9532f);
                Box(37, 18, 1, 18, 0, 0xb73523, 0x9f201e);
                Box(21, 19, 6, 18, 1, 0xfffcdd, 0xe9d2a7);
                Box(15, 25, 18, 6, 1, 0xfffcea, 0xffebc5);
            }

            private static Color32 ColorOf(int rgb) => rgb == 0 ? default :
                new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

            private void Dot(float x, float y, float radius, int rgb) =>
                Box(x - radius, y - radius, radius * 2, radius * 2, radius, rgb, rgb);

            private void Box(float x, float y, float w, float h, float radius, int top, int bottom)
            {
                for (int row = (int)(2 * y); row < 2 * (y + h); row++)
                {
                    float py = row * .5f + .25f;
                    float dy = py - Mathf.Clamp(py, y + radius, y + h - radius);
                    Color32 color = Color32.Lerp(ColorOf(top), ColorOf(bottom), (py - y) / h);
                    for (int col = (int)(2 * x); col < 2 * (x + w); col++)
                    {
                        float px = col * .5f + .25f;
                        float dx = px - Mathf.Clamp(px, x + radius, x + w - radius);
                        if (dx * dx + dy * dy <= radius * radius)
                            pixels[(Size - 1 - row) * Size + col] = color;
                    }
                }
            }

            // Even-odd scan conversion of a closed polygon of x,y pairs.
            private void Path(int rgb, params int[] points)
            {
                Color32 color = ColorOf(rgb);
                for (int row = 0; row < Size; row++)
                {
                    float y = row * .5f + .25f;
                    for (int i = 0, j = points.Length - 2; i < points.Length; j = i, i += 2)
                    {
                        int y0 = points[j + 1], y1 = points[i + 1];
                        if ((y0 > y) == (y1 > y)) continue;
                        float x = points[j] + (y - y0) * (points[i] - points[j]) / (y1 - y0);
                        int first = Mathf.CeilToInt(x * 2 - .5f);
                        for (int col = first; col < Size; col++) inside[col] = !inside[col];
                    }
                    for (int col = 0; col < Size; col++)
                    {
                        if (!inside[col]) continue;
                        pixels[(Size - 1 - row) * Size + col] = color;
                        inside[col] = false;
                    }
                }
            }

            private readonly bool[] inside = new bool[Size];
        }
    }
}
