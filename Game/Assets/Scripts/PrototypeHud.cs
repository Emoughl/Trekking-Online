using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Shared screen-space geometry for IMGUI drawing and Input System hit testing.
    internal static class PrototypeHud
    {
        public const float Margin = 12f;
        public const float Gap = 6f;
        public const float ButtonHeight = 32f;
        public const float StatusWidth = 288f;
        public const float ButtonWidth = 104f;
        public const int ActionCount = 6;

        public static readonly Color Background = new(0.012f, 0.026f, 0.023f, 0.92f);
        public static readonly Color Accent = new(1f, 0.67f, 0.23f);
        public static float ButtonTop => Screen.height - Margin - ButtonHeight;
        public static float ActionWidth => Mathf.Min(ButtonWidth,
            Mathf.Floor((Screen.width - 2 * Margin - (ActionCount - 1) * Gap) / ActionCount));

        public static float StatusBottom(bool mapOpen)
        {
            float rowEnd = Margin + ActionCount * (ActionWidth + Gap) - Gap;
            float statusLeft = Screen.width - Margin - StatusWidth;
            return mapOpen || statusLeft < rowEnd + Margin ? ButtonTop - Margin : Screen.height - Margin;
        }

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
