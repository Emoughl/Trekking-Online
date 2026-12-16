using UnityEngine;

namespace TrekkingOnline.Prototype
{
    internal enum HudIcon
    {
        Map,
        Reset,
        Camera,
        Rest,
        Water,
        Condition,
        Stamina,
        Fatigue,
        Droplet,
        Mountain,
        Flag
    }

    // Shared dark obsidian-olive visual tokens, procedural icons, and responsive screen-space layout for the PC HUD.
    internal static class PrototypeHud
    {
        public const int ActionCount = 6;

        // Near-black obsidian-olive equipment surfaces calibrated for URP daytime readability.
        // Main panel/card fill. Its alpha follows the player's background-opacity preset; backplates below stay opaque.
        public static Color Background => IsDefaultOpacity ? BackgroundDefault
            : new Color(BackgroundDefault.r, BackgroundDefault.g, BackgroundDefault.b, OpacityPresets[OpacityIndex] / 100f);
        private static readonly Color BackgroundDefault = new(0.006f, 0.009f, 0.006f, 0.945f);

        // Second layer of the same colour drawn under the action tiles below the default opacity. With the dock fill
        // at alpha a1 it adds a2 so that (1 - a1)(1 - a2) = 1 - 0.945: the tiles sit on exactly the original backing.
        public static Color TileBackingTopUp
        {
            get
            {
                float a1 = Background.a;
                float a2 = a1 >= BackgroundDefault.a ? 0f : 1f - (1f - BackgroundDefault.a) / (1f - a1);
                return new Color(BackgroundDefault.r, BackgroundDefault.g, BackgroundDefault.b, a2);
            }
        }
        public static readonly Color BackgroundDeep = new(0.004f, 0.006f, 0.004f, 0.965f);
        public static readonly Color PanelInner = new(0.007f, 0.010f, 0.007f, 0.96f);
        public static readonly Color PanelHeader = new(0.056f, 0.072f, 0.052f, 0.88f);
        public static readonly Color WarmBorder = new(0.42f, 0.395f, 0.236f, 0.63f);
        public static readonly Color WarmBorderStrong = new(0.68f, 0.63f, 0.46f, 0.74f);
        public static readonly Color Divider = new(0.48f, 0.44f, 0.32f, 0.38f);
        public static readonly Color Cream = new(0.95f, 0.92f, 0.84f, 1f);
        public static readonly Color CreamMuted = new(0.72f, 0.71f, 0.63f, 0.92f);
        public static readonly Color Accent = new(1f, 0.62f, 0.08f, 1f);
        public static readonly Color AccentSoft = new(0.94f, 0.68f, 0.22f, 0.19f);
        public static readonly Color OliveMeter = new(0.46f, 0.69f, 0.33f, 1f);
        public static readonly Color OliveBright = new(0.64f, 0.82f, 0.42f, 1f);
        public static readonly Color OliveAreaFill = new(0.44f, 0.62f, 0.28f, 0.34f);
        public static readonly Color FlagRed = new(0.89f, 0.25f, 0.20f, 1f);
        public static readonly Color CompleteGreen = new(0.48f, 0.79f, 0.43f, 1f);
        public static readonly Color TextShadow = new(0.008f, 0.012f, 0.009f, 0.84f);

        // Shared action-button palette (minimap zoom +/− and U-panel "Về mặc định"), derived from the existing PC palette.
        // Enabled actions sit on a slightly raised obsidian-olive fill with WarmBorder and Cream; unavailable actions recede
        // into a flat BackgroundDeep well with a faint WarmBorder hairline and subdued CreamMuted content.
        public static readonly Color ActionFill = new(
            Mathf.Lerp(PanelInner.r, PanelHeader.r, 0.45f),
            Mathf.Lerp(PanelInner.g, PanelHeader.g, 0.45f),
            Mathf.Lerp(PanelInner.b, PanelHeader.b, 0.45f),
            PanelInner.a);
        public static readonly Color ActionDisabledFill = new(BackgroundDeep.r, BackgroundDeep.g, BackgroundDeep.b, 0.94f);
        public static readonly Color ActionDisabledBorder = new(WarmBorder.r, WarmBorder.g, WarmBorder.b, 0.13f);
        public static readonly Color ActionDisabledContent = new(CreamMuted.r * 0.28f, CreamMuted.g * 0.28f, CreamMuted.b * 0.28f, CreamMuted.a);

        public enum ActionButtonState
        {
            Disabled,
            Enabled,
            Hovered
        }

        public readonly struct ActionButtonVisual
        {
            public readonly ActionButtonState State;
            public readonly Color Fill;
            public readonly Color Border;
            public readonly Color Content;
            public readonly float BorderWidth;

            public ActionButtonVisual(ActionButtonState state, Color fill, Color border, Color content, float borderWidth)
            {
                State = state;
                Fill = fill;
                Border = border;
                Content = content;
                BorderWidth = borderWidth;
            }
        }

        // Pure, allocation-free render-state selector shared by unavailable/available HUD action controls.
        // Hovered is ignored while disabled so unavailable controls never react visually to pointer hover.
        public static ActionButtonVisual ResolveActionButtonVisual(bool enabled, bool hovered)
        {
            if (!enabled)
            {
                return new ActionButtonVisual(ActionButtonState.Disabled, ActionDisabledFill, ActionDisabledBorder, ActionDisabledContent, 1f);
            }
            if (hovered)
            {
                return new ActionButtonVisual(ActionButtonState.Hovered, PanelHeader, WarmBorderStrong, Cream, 1.25f);
            }
            return new ActionButtonVisual(ActionButtonState.Enabled, ActionFill, WarmBorder, Cream, 1.15f);
        }

        private static Texture2D horizontalFadeTex;
        private static Texture2D downTriangleTex;
        private static Texture2D discTex;

        // Test harnesses lay the HUD out for another resolution in batch mode, where Screen is fixed. Null means Screen.
        public static Vector2Int? ScreenSizeOverride;
        public static int ScreenWidth => ScreenSizeOverride?.x ?? Screen.width;
        public static int ScreenHeight => ScreenSizeOverride?.y ?? Screen.height;

        // Wrist owns the existing setter. A separate, exclusive photo owner hides the same normal HUD while stationary.
        // Photo dismissal consumes that rendered frame so the same Esc/chord cannot also operate a hidden HUD control.
        private static bool wristHudSuppressed;
        private static PrototypeLookoutPhoto lookoutPhotoOwner;
        private static int lookoutPhotoReleasedFrame = -1;
        internal static bool LookoutPhotoOwnsInput => lookoutPhotoOwner != null || lookoutPhotoReleasedFrame == Time.frameCount;
        public static bool NormalHudSuppressed
        {
            get => wristHudSuppressed || LookoutPhotoOwnsInput;
            internal set => wristHudSuppressed = value;
        }

        internal static bool TryAcquireLookoutPhoto(PrototypeLookoutPhoto owner)
        {
            if (owner == null || NormalHudSuppressed) return false;
            lookoutPhotoOwner = owner;
            return true;
        }

        internal static void ReleaseLookoutPhoto(PrototypeLookoutPhoto owner)
        {
            if (!ReferenceEquals(lookoutPhotoOwner, owner)) return;
            lookoutPhotoOwner = null;
            lookoutPhotoReleasedFrame = Time.frameCount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionState()
        {
            wristHudSuppressed = false;
            lookoutPhotoOwner = null;
            lookoutPhotoReleasedFrame = -1;
        }

        // Constrain both axes so a laptop Game View can fit the cards and the six actions.
        // Two-argument Mathf.Min on purpose: the three-argument form is the params float[] overload and allocated on every read.
        public static float BaseScale => Mathf.Clamp(Mathf.Min(Mathf.Min(ScreenWidth / 1660f,
            (ScreenHeight + 420f) / 1500f), ScreenHeight / 920f), .58f, 1.3f);

        // Player HUD size, remembered between launches by HudPreferencesStore. Presets multiply BaseScale; the default
        // preset is exactly BaseScale. SizeIndex is the nominal choice; Scale fits it to the current resolution.
        public static readonly int[] SizePresets = { 75, 100, 125 };
        public static readonly string[] SizeNames = { "Nhỏ", "Mặc định", "Lớn" };
        public const int DefaultSizeIndex = 1;
        public static int SizeIndex { get; private set; } = DefaultSizeIndex;
        public static bool IsDefaultSize => SizeIndex == DefaultSizeIndex;

        // Explicit fit, measured in ValleyTrail Play Mode: every panel keeps its approved anchor, so a preset
        // may only grow while the tallest right-rail stack (elevation card + re-plan route card with previous
        // trips + C panel) still fits the height (fits at 864 px per unit scale, collides at ~830), and the
        // bottom cluster + right rail still fit side by side. Below 0.76 the C panel text clips, so Small
        // stops there; at 720p (default 0.76) Small therefore equals the default.
        public const float RailWidthBudget = 1400f;
        // +84 per unit scale for the round minimap block (32 inset + 208 circle + 8 + 26 clock row + 12 gap = 286) that now
        // heads the right rail in place of the elevation card (18 + 172 + 12 = 202), which moved to the left column.
        // Computed from the layout constants, not yet re-measured in Play Mode.
        public const float RailHeightBudget = 948f;
        public const float MinReadableScale = .76f;

        public static float FitMaxScale => Mathf.Min(ScreenWidth / RailWidthBudget, ScreenHeight / RailHeightBudget);

        public static float Scale
        {
            get
            {
                float baseScale = BaseScale;
                if (IsDefaultSize) return baseScale;
                float wanted = baseScale * SizePresets[SizeIndex] / 100f;
                return SizeIndex > DefaultSizeIndex
                    ? Mathf.Max(baseScale, Mathf.Min(wanted, FitMaxScale))
                    : Mathf.Min(baseScale, Mathf.Max(wanted, MinReadableScale));
            }
        }

        // Percent actually applied relative to the default layout at this resolution (after fitting).
        public static int EffectiveSizePercent => Mathf.RoundToInt(Scale / BaseScale * 100f);
        public static string SizeName => SizeNames[SizeIndex];

        public static bool StepSize(int delta)
        {
            int next = Mathf.Clamp(SizeIndex + delta, 0, SizePresets.Length - 1);
            if (next == SizeIndex) return false;
            SizeIndex = next;
            return true;
        }

        // Panel background opacity, remembered between launches. Index 0 is the original 94.5% fill. Only Background changes:
        // keycaps, badges, slot tiles, warning banner, meters, map terrain and all text/icons keep their colours.
        // Floor 85%: measured in ValleyTrail Play Mode against the brightest sky/haze behind the panels, the dimmest
        // panel text keeps WCAG AA 4.5:1 at 85% (4.98:1) but drops to 4.1:1 at 80% and 1.4:1 at 20%.
        public static readonly int[] OpacityPresets = { 95, 90, 85 };
        public static readonly string[] OpacityNames = { "Đậm", "Vừa", "Nhẹ" };
        public static int OpacityIndex { get; private set; }
        public static bool IsDefaultOpacity => OpacityIndex == 0;
        public static string OpacityName => OpacityNames[OpacityIndex];

        // Cycles Đậm → Vừa → Nhẹ → Đậm, so the default is always at most two presses away.
        public static void CycleOpacity() => OpacityIndex = (OpacityIndex + 1) % OpacityPresets.Length;

        public static bool ResetSize()
        {
            if (IsDefaultSize) return false;
            SizeIndex = DefaultSizeIndex;
            return true;
        }

        public static bool ResetOpacity()
        {
            if (IsDefaultOpacity) return false;
            OpacityIndex = 0;
            return true;
        }

        // Applies saved presets at startup; -1 (absent or invalid) means that setting's default.
        public static void ApplySavedPresets(int sizeIndex, int opacityIndex)
        {
            SizeIndex = sizeIndex >= 0 && sizeIndex < SizePresets.Length ? sizeIndex : DefaultSizeIndex;
            OpacityIndex = opacityIndex >= 0 && opacityIndex < OpacityPresets.Length ? opacityIndex : 0;
        }

        public static int FontSize(int at1080) => Mathf.Max(10, Mathf.RoundToInt(at1080 * Scale));
        public static float Margin => Mathf.Round(18f * Scale);
        public static float PanelGap => Mathf.Round(12f * Scale);
        public static float CornerRadius => Mathf.Round(10f * Scale);
        public static float RightRailWidth => Mathf.Round(392f * Scale);
        public static float GuideWidth => Mathf.Round(272f * Scale);
        public static float GpsHintHeight => Mathf.Round(42f * Scale);
        public static float CompassWidth => Mathf.Min(Mathf.Round(746f * Scale),
            ScreenWidth - RightRailWidth * 2f - Margin * 4f);

        public static float SlotGap => Mathf.Round(6f * Scale);
        public static float DockPadding => Mathf.Round(6f * Scale);
        public static float SlotHeight => Mathf.Round(78f * Scale);
        public static float DockHeight => SlotHeight + DockPadding * 2f;
        public static float DockTop => ScreenHeight - Margin - DockHeight;
        public static float SurvivalStripWidth => Mathf.Round(398f * Scale);
        public static float SurvivalStripHeight => Mathf.Round(82f * Scale);
        public static float BottomClusterGap => Mathf.Round(30f * Scale);

        public static float SlotWidth(int count) => Mathf.Round((count <= 2 ? 84f : 78f) * Scale);

        public static Rect SurvivalStripRect()
        {
            float combinedW = SurvivalStripWidth + BottomClusterGap + ComputeHotbarWidth(ActionCount);
            // The map is now halfway up the left edge. Reserve the right edge for the condition panel.
            float left = Mathf.Min((ScreenWidth - combinedW) * .5f,
                ScreenWidth - Margin - RightRailWidth - PanelGap - combinedW);
            return new Rect(Mathf.Max(Margin, Mathf.Floor(left)), ScreenHeight - Margin - SurvivalStripHeight,
                SurvivalStripWidth, SurvivalStripHeight);
        }

        public static Rect HotbarDockRect(int count)
        {
            int slots = Mathf.Max(1, count);
            float dockW = ComputeHotbarWidth(slots);
            if (slots <= 2)
            {
                float centeredLeft = Mathf.Round((ScreenWidth - dockW) * 0.5f);
                return new Rect(centeredLeft, DockTop, dockW, DockHeight);
            }

            Rect strip = SurvivalStripRect();
            float left = Mathf.Round(strip.xMax + BottomClusterGap);
            return new Rect(left, DockTop, dockW, DockHeight);
        }

        public static Rect HotbarSlotRect(int index, int count)
        {
            Rect dock = HotbarDockRect(count);
            float slotW = SlotWidth(count);
            float x = dock.x + DockPadding + index * (slotW + SlotGap);
            return new Rect(x, dock.y + DockPadding, slotW, SlotHeight);
        }

        private static float ComputeHotbarWidth(int slots)
        {
            float slotW = SlotWidth(slots);
            return slots * slotW + (slots - 1) * SlotGap + DockPadding * 2f;
        }

        // The watch and elevation profile share the same ground reference, including skin width.
        public static float FootHeight(PrototypeWalker walker, CharacterController controller)
        {
            return walker.transform.position.y - (controller != null ? controller.skinWidth : 0f);
        }

        // Our illustrated textures are authored in sRGB. Compensate for IMGUI's linear color pass.
        public static void SetArtwork(Texture2D texture, Color32[] pixels)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = ((Color)pixels[i]).linear;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
        }

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void DrawRoundedRect(Rect rect, Color fillColor, float radius)
        {
            float r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                fillColor, Vector4.zero, new Vector4(r, r, r, r));
        }

        public static void DrawRoundedBorder(Rect rect, Color borderColor, float radius, float thickness = 1.15f)
        {
            float r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                borderColor, new Vector4(thickness, thickness, thickness, thickness), new Vector4(r, r, r, r));
        }

        public static void DrawRoundedPanel(Rect rect, Color fillColor, Color borderColor, float radius = -1f, float borderWidth = 1.15f)
        {
            float r = radius < 0f ? CornerRadius : radius;
            DrawRoundedRect(rect, fillColor, r);
            DrawRoundedBorder(rect, borderColor, r, borderWidth);
        }

        public static void DrawHorizontalFade(Rect rect, Color tint)
        {
            EnsureProceduralTextures();
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, horizontalFadeTex, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        public static void DrawDownTriangle(Vector2 center, float width, float height, Color color)
        {
            EnsureProceduralTextures();
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height),
                downTriangleTex, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        public static void DrawDisc(Vector2 center, float diameter, Color color)
        {
            EnsureProceduralTextures();
            Color previous = GUI.color;
            GUI.color = color;
            float half = diameter * 0.5f;
            GUI.DrawTexture(new Rect(center.x - half, center.y - half, diameter, diameter),
                discTex, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        public static void DrawDiamond(Vector2 center, float size, Color color)
        {
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, center);
            float half = size * 0.5f;
            Fill(new Rect(center.x - half, center.y - half, size, size), color);
            GUI.matrix = previous;
        }

        public static void DrawLine(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.25f)
            {
                return;
            }
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - width * 0.5f, length, width), color);
            GUI.matrix = previous;
        }

        public static void DrawIcon(HudIcon icon, Rect r, Color primary, Color accent)
        {
            float cx = r.center.x;
            float cy = r.center.y;
            float w = r.width;
            float h = r.height;
            float stroke = Mathf.Max(1.4f, Mathf.Min(w, h) * 0.095f);

            switch (icon)
            {
                case HudIcon.Map:
                {
                    Vector2 p0 = new(r.x + w * 0.10f, r.y + h * 0.24f);
                    Vector2 p1 = new(r.x + w * 0.37f, r.y + h * 0.14f);
                    Vector2 p2 = new(r.x + w * 0.63f, r.y + h * 0.26f);
                    Vector2 p3 = new(r.x + w * 0.90f, r.y + h * 0.16f);
                    Vector2 b0 = new(r.x + w * 0.10f, r.y + h * 0.84f);
                    Vector2 b1 = new(r.x + w * 0.37f, r.y + h * 0.74f);
                    Vector2 b2 = new(r.x + w * 0.63f, r.y + h * 0.86f);
                    Vector2 b3 = new(r.x + w * 0.90f, r.y + h * 0.76f);
                    DrawLine(p0, p1, stroke, primary);
                    DrawLine(p1, p2, stroke, primary);
                    DrawLine(p2, p3, stroke, primary);
                    DrawLine(b0, b1, stroke, primary);
                    DrawLine(b1, b2, stroke, primary);
                    DrawLine(b2, b3, stroke, primary);
                    DrawLine(p0, b0, stroke, primary);
                    DrawLine(p1, b1, stroke * 0.85f, primary);
                    DrawLine(p2, b2, stroke * 0.85f, primary);
                    DrawLine(p3, b3, stroke, primary);
                    DrawDisc(new Vector2(r.x + w * 0.62f, r.y + h * 0.48f), Mathf.Max(4f, w * 0.22f), accent);
                    break;
                }
                case HudIcon.Reset:
                {
                    float rad = Mathf.Min(w, h) * 0.34f;
                    const int segs = 10;
                    Vector2 prev = Vector2.zero;
                    for (int i = 0; i <= segs; i++)
                    {
                        float deg = Mathf.Lerp(-40f, 250f, i / (float)segs) * Mathf.Deg2Rad;
                        Vector2 pt = new(cx + Mathf.Cos(deg) * rad, cy + Mathf.Sin(deg) * rad);
                        if (i > 0) DrawLine(prev, pt, stroke, primary);
                        prev = pt;
                    }
                    // Arrowhead at top-left end of arc.
                    Vector2 tip = new(cx + Mathf.Cos(250f * Mathf.Deg2Rad) * rad, cy + Mathf.Sin(250f * Mathf.Deg2Rad) * rad);
                    DrawLine(tip, tip + new Vector2(-w * 0.16f, -h * 0.06f), stroke, accent);
                    DrawLine(tip, tip + new Vector2(-w * 0.02f, h * 0.18f), stroke, accent);
                    break;
                }
                case HudIcon.Camera:
                {
                    Vector2 l = new(r.x + w * 0.10f, cy);
                    Vector2 t = new(cx, r.y + h * 0.22f);
                    Vector2 rt = new(r.x + w * 0.90f, cy);
                    Vector2 b = new(cx, r.y + h * 0.78f);
                    DrawLine(l, t, stroke, primary);
                    DrawLine(t, rt, stroke, primary);
                    DrawLine(rt, b, stroke, primary);
                    DrawLine(b, l, stroke, primary);
                    DrawDisc(new Vector2(cx, cy), Mathf.Min(w, h) * 0.34f, accent);
                    DrawDisc(new Vector2(cx, cy), Mathf.Min(w, h) * 0.15f, PanelInner);
                    break;
                }
                case HudIcon.Rest:
                {
                    // Crisp A-frame shelter / tent silhouette.
                    Vector2 peak = new(cx, r.y + h * 0.18f);
                    Vector2 bl = new(r.x + w * 0.12f, r.y + h * 0.84f);
                    Vector2 br = new(r.x + w * 0.88f, r.y + h * 0.84f);
                    DrawLine(peak, bl, stroke * 1.1f, primary);
                    DrawLine(peak, br, stroke * 1.1f, primary);
                    DrawLine(bl, br, stroke, primary);
                    Vector2 doorTop = new(cx, r.y + h * 0.48f);
                    DrawLine(doorTop, new Vector2(cx - w * 0.14f, r.y + h * 0.84f), stroke, accent);
                    DrawLine(doorTop, new Vector2(cx + w * 0.14f, r.y + h * 0.84f), stroke, accent);
                    break;
                }
                case HudIcon.Water:
                {
                    // Canteen / trekking water bottle with neck, cap & liquid band.
                    Rect cap = new(cx - w * 0.14f, r.y + h * 0.10f, w * 0.28f, h * 0.13f);
                    DrawRoundedRect(cap, primary, 2f);
                    Rect body = new(cx - w * 0.26f, r.y + h * 0.26f, w * 0.52f, h * 0.64f);
                    DrawRoundedBorder(body, primary, 4f, stroke);
                    Rect liquid = new(body.x + stroke + 1f, body.y + body.height * 0.36f, body.width - (stroke + 1f) * 2f, body.height * 0.52f);
                    DrawRoundedRect(liquid, accent, 2f);
                    break;
                }
                case HudIcon.Condition:
                {
                    // Vitals / trekking telemetry pulse line inside frame.
                    Rect frame = new(r.x + w * 0.10f, r.y + h * 0.16f, w * 0.80f, h * 0.68f);
                    DrawRoundedBorder(frame, primary, 3f, stroke * 0.85f);
                    Vector2 a = new(frame.x + frame.width * 0.10f, cy + h * 0.04f);
                    Vector2 b = new(frame.x + frame.width * 0.32f, cy + h * 0.04f);
                    Vector2 c = new(frame.x + frame.width * 0.45f, frame.y + frame.height * 0.22f);
                    Vector2 d = new(frame.x + frame.width * 0.58f, frame.y + frame.height * 0.78f);
                    Vector2 e = new(frame.x + frame.width * 0.70f, cy + h * 0.04f);
                    Vector2 f = new(frame.x + frame.width * 0.90f, cy + h * 0.04f);
                    DrawLine(a, b, stroke, accent);
                    DrawLine(b, c, stroke, accent);
                    DrawLine(c, d, stroke, accent);
                    DrawLine(d, e, stroke, accent);
                    DrawLine(e, f, stroke, accent);
                    break;
                }
                case HudIcon.Stamina:
                {
                    // Crisp lightning bolt matching reference.
                    Vector2 top = new(cx + w * 0.10f, r.y + h * 0.08f);
                    Vector2 midL = new(cx - w * 0.22f, cy + h * 0.04f);
                    Vector2 midR = new(cx + w * 0.20f, cy - h * 0.04f);
                    Vector2 bot = new(cx - w * 0.10f, r.y + h * 0.92f);
                    DrawLine(top, midL, stroke * 1.35f, primary);
                    DrawLine(midL, midR, stroke * 1.35f, primary);
                    DrawLine(midR, bot, stroke * 1.35f, primary);
                    break;
                }
                case HudIcon.Fatigue:
                {
                    // Twin ridge peak icon for climbing exertion / fatigue.
                    Vector2 l = new(r.x + w * 0.08f, r.y + h * 0.82f);
                    Vector2 p1 = new(r.x + w * 0.38f, r.y + h * 0.22f);
                    Vector2 v = new(r.x + w * 0.56f, r.y + h * 0.54f);
                    Vector2 p2 = new(r.x + w * 0.72f, r.y + h * 0.34f);
                    Vector2 rt = new(r.x + w * 0.92f, r.y + h * 0.82f);
                    DrawLine(l, p1, stroke * 1.15f, primary);
                    DrawLine(p1, v, stroke * 1.15f, primary);
                    DrawLine(v, p2, stroke * 1.15f, accent);
                    DrawLine(p2, rt, stroke * 1.15f, accent);
                    DrawLine(l, rt, stroke * 0.85f, primary);
                    break;
                }
                case HudIcon.Droplet:
                {
                    // Water droplet matching reference.
                    float bulb = Mathf.Min(w, h) * 0.48f;
                    DrawDisc(new Vector2(cx, r.y + h * 0.64f), bulb, primary);
                    Vector2 tip = new(cx, r.y + h * 0.10f);
                    DrawLine(tip, new Vector2(cx - bulb * 0.42f, r.y + h * 0.58f), stroke * 1.2f, primary);
                    DrawLine(tip, new Vector2(cx + bulb * 0.42f, r.y + h * 0.58f), stroke * 1.2f, primary);
                    DrawDisc(new Vector2(cx, r.y + h * 0.46f), bulb * 0.52f, primary);
                    break;
                }
                case HudIcon.Mountain:
                {
                    Vector2 l = new(r.x + w * 0.08f, r.y + h * 0.84f);
                    Vector2 p1 = new(r.x + w * 0.40f, r.y + h * 0.20f);
                    Vector2 mid = new(r.x + w * 0.62f, r.y + h * 0.60f);
                    Vector2 p2 = new(r.x + w * 0.76f, r.y + h * 0.36f);
                    Vector2 rt = new(r.x + w * 0.94f, r.y + h * 0.84f);
                    DrawLine(l, p1, stroke, primary);
                    DrawLine(p1, mid, stroke, primary);
                    DrawLine(mid, p2, stroke, accent);
                    DrawLine(p2, rt, stroke, accent);
                    break;
                }
                case HudIcon.Flag:
                {
                    // High-contrast checkpoint flag with pole and red/amber pennant.
                    Vector2 poleBot = new(r.x + w * 0.28f, r.y + h * 0.92f);
                    Vector2 poleTop = new(r.x + w * 0.28f, r.y + h * 0.10f);
                    DrawLine(poleBot, poleTop, Mathf.Max(1.8f, stroke * 1.15f), Cream);
                    Vector2 tip = new(r.x + w * 0.92f, r.y + h * 0.32f);
                    Vector2 flagBot = new(r.x + w * 0.28f, r.y + h * 0.54f);
                    // Fill pennant cleanly with stepped horizontal bands.
                    const int bands = 6;
                    for (int i = 0; i < bands; i++)
                    {
                        float t = (i + 0.5f) / bands;
                        float y = Mathf.Lerp(poleTop.y + 1f, flagBot.y, t);
                        float reach = t < 0.5f ? (t * 2f) : ((1f - t) * 2f);
                        float len = Mathf.Max(2f, (tip.x - poleTop.x) * (0.28f + 0.72f * reach));
                        Fill(new Rect(poleTop.x + 1f, y - 1f, len, Mathf.Max(2f, (flagBot.y - poleTop.y) / bands + 0.8f)), accent);
                    }
                    DrawLine(poleTop, tip, 1.1f, primary);
                    DrawLine(tip, flagBot, 1.1f, primary);
                    break;
                }
            }
        }

        public static void DrawShadowLabel(Rect rect, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            Color savedText = style.normal.textColor;
            Rect shadowRect = new(rect.x + 1f, rect.y + 1f, rect.width, rect.height);
            style.normal.textColor = TextShadow;
            GUI.Label(shadowRect, text, style);
            style.normal.textColor = savedText;
            GUI.Label(rect, text, style);
        }

        public static bool IsTextClipped(string text, GUIStyle style, float availableWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            return style.CalcSize(new GUIContent(text)).x > availableWidth + 1.5f;
        }

        private static void EnsureProceduralTextures()
        {
            if (horizontalFadeTex == null)
            {
                const int w = 128;
                horizontalFadeTex = new Texture2D(w, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var px = new Color[w];
                for (int i = 0; i < w; i++)
                {
                    float u = i / (float)(w - 1);
                    float edge = Mathf.Min(u, 1f - u);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / 0.22f));
                    px[i] = new Color(1f, 1f, 1f, a);
                }
                horizontalFadeTex.SetPixels(px);
                horizontalFadeTex.Apply(false, true);
            }

            if (downTriangleTex == null)
            {
                const int w = 32;
                const int h = 24;
                downTriangleTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    // y=0 is bottom (tip), y=h-1 is top (wide base).
                    float v = y / (float)(h - 1);
                    float halfW = v * (w * 0.46f);
                    for (int x = 0; x < w; x++)
                    {
                        float dist = Mathf.Abs(x - (w - 1) * 0.5f);
                        float a = Mathf.Clamp01(halfW - dist + 0.75f);
                        px[y * w + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                downTriangleTex.SetPixels(px);
                downTriangleTex.Apply(false, true);
            }

            if (discTex == null)
            {
                const int s = 32;
                discTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var px = new Color[s * s];
                float c = (s - 1) * 0.5f;
                float r = s * 0.44f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        float a = Mathf.Clamp01(r - d + 0.75f);
                        px[y * s + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                discTex.SetPixels(px);
                discTex.Apply(false, true);
            }
        }
    }
}
