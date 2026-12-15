using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeFieldMap : MonoBehaviour
    {
        private const float TargetMinimapAspect = 1.70f;
        private static readonly Rect DefaultMapBounds = new(-18f, -17f, 52f, 48f);
        private static readonly Color MutedPoi = new(0.84f, 0.80f, 0.68f, 0.56f);
        private static readonly Color MarkerHalo = new(0.015f, 0.022f, 0.017f, 0.96f);
        private static readonly Color MutedBranch = new(0.64f, 0.68f, 0.56f, 0.42f);
        private static readonly Color BrownTrail = new(0.88f, 0.54f, 0.24f, 0.95f);
        private static readonly Color BlueTrail = new(0.36f, 0.72f, 0.88f, 0.95f);
        private static readonly Color WalkedTrail = new(0.96f, 0.93f, 0.80f, 0.82f);
        private static readonly Color LookoutColor = new(0.95f, 0.72f, 0.24f, 1f);
        private static readonly Color JunctionColor = new(0.90f, 0.86f, 0.72f, 1f);
        private static readonly Color PlayerArrowFill = new(0.95f, 0.93f, 0.82f, 1f);
        private static readonly Color TrailGold = new(1f, 0.50f, 0.015f);
        private static readonly Color TrailShadow = new(0.012f, 0.009f, 0.002f, 0.65f);
        // Deep teal square badge: distinct in hue and shape from the round checkpoint dots and both trail colours.
        private static readonly Color RestBadgeFill = new(0.07f, 0.27f, 0.29f, 0.96f);
        private const string RestLegendText = "Chỗ nghỉ · E khi đến gần";
        // Light water-blue teardrop with a dark halo: no box (unlike the rest badge), not round (unlike checkpoints).
        private static readonly Color WaterFill = new(0.52f, 0.86f, 1f, 1f);
        private static readonly Color WaterHighlight = new(0.95f, 0.99f, 1f, 0.95f);
        private const string WaterLegendText = "Lấy nước · F khi đến gần";
        private static readonly Vector2[] CalloutDirections =
        {
            new(-1f, 0f), new(-0.71f, 0.71f), new(-0.71f, -0.71f), new(0f, 1f), new(1f, 0f), new(0.71f, 0.71f)
        };
        private const int MaxTracePoints = 2048;

        private readonly Queue<Vector2> trace = new();
        private Rect mapBounds = DefaultMapBounds;
        private Func<float, float, float> heightSampler = PrototypeLandscape.GroundHeight;
        private Func<float, float, bool> waterSampler = DefaultWaterSampler;
        private float reliefMinHeight = -4f;
        private float reliefMaxHeight = 10f;
        private float contourInterval = 1.5f;
        private float traceSampleDistance = 0.45f;
        private bool applyHillshade;
        private Vector3[] directTrail;
        private Vector3[] gentleTrail;
        private Vector3? junctionPoint;
        private Vector3? restSpot;
        private readonly List<Vector3> waterPoints = new();
        private readonly List<Rect> waterMarkerRects = new();
        private readonly List<Vector2> waterAnchorScreen = new();
        private readonly List<bool> waterCallouts = new();
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeRoute route;
        private Vector2 lastTracePoint;
        private Texture2D reliefMap;
        private GUIStyle titleStyle;
        private GUIStyle miniNorthStyle;
        private GUIStyle miniFooterStyle;
        private GUIStyle miniMetricStyle;
        private GUIStyle miniHintStyle;
        private GUIStyle fullCloseStyle;
        private GUIStyle fullFooterStyle;
        private int cachedScaleKey;

        public bool IsOpen { get; private set; }
        public bool IsMinimapVisible { get; private set; }
        // Player's choice (N), remembered by PrototypeControls in the HUD settings file. The full map still hides the minimap
        // while open without changing it.
        public bool MinimapEnabled { get; private set; } = true;
        public Rect FullMapPanelRect { get; private set; }
        public Rect FullMapCanvasRect { get; private set; }
        public Rect MinimapPanelRect { get; private set; }
        public Rect MinimapCanvasRect { get; private set; }
        public Rect MinimapViewBounds { get; private set; }
        public float MinimapCanvasAspect => MinimapCanvasRect.height > 1f ? MinimapCanvasRect.width / MinimapCanvasRect.height : 0f;
        public float MinimapScaleUniformityError { get; private set; }

        // Minimap zoom: mouse-only +/− rail right of the canvas. Session-local (never saved); a new scene starts at level 0,
        // which is exactly the original minimap range. Higher levels narrow the same north-up, isotropic window around the player.
        public const int MinimapZoomLevelCount = 3;
        private static readonly float[] ZoomFactors = { 1f, 1.5f, 2.25f };
        public static float MinimapZoomFactor(int level) => ZoomFactors[Mathf.Clamp(level, 0, MinimapZoomLevelCount - 1)];
        public int MinimapZoomLevel { get; private set; }
        public bool CanZoomMinimapIn => MinimapZoomLevel < MinimapZoomLevelCount - 1;
        public bool CanZoomMinimapOut => MinimapZoomLevel > 0;
        // Rects of the last repaint (Rect.zero while the minimap is hidden), for tests and layout checks.
        public Rect MinimapZoomInRect { get; private set; }
        public Rect MinimapZoomOutRect { get; private set; }

        public readonly struct MinimapLayout
        {
            public readonly Rect Panel, Canvas, ZoomIn, ZoomOut, View;
            public readonly float ButtonRadius;

            public MinimapLayout(Rect panel, Rect canvas, Rect zoomIn, Rect zoomOut, Rect view, float buttonRadius)
            {
                Panel = panel;
                Canvas = canvas;
                ZoomIn = zoomIn;
                ZoomOut = zoomOut;
                View = view;
                ButtonRadius = buttonRadius;
            }
        }
        public Vector2 MinimapPlayerScreenPos { get; private set; }
        public Vector2 MinimapPlayerHeading2D { get; private set; }
        public Vector2? MinimapObjectiveScreenPos { get; private set; }
        public int ReliefTextureBuildCount { get; private set; }
        public bool LastMinimapTextClipped { get; private set; }
        public int TracePointCount => trace.Count;
        public Rect MapBounds => mapBounds;
        public Vector3[] DirectTrail => directTrail;
        public Vector3[] GentleTrail => gentleTrail;
        public Vector3? RestSpot => restSpot;
        public Vector2? FullMapRestMarkerScreenPos { get; private set; }
        public Rect FullMapRestMarkerRect { get; private set; }
        public Rect FullMapRestLegendRect { get; private set; }
        public bool LastFullMapTextClipped { get; private set; }
        public IReadOnlyList<Vector3> WaterPoints => waterPoints;
        // Screen-space marker rects, exact anchors and callout flags of the last full-map repaint (test/layout aid).
        public IReadOnlyList<Rect> FullMapWaterMarkerRects => waterMarkerRects;
        public IReadOnlyList<Vector2> FullMapWaterAnchorScreenPos => waterAnchorScreen;
        public IReadOnlyList<bool> FullMapWaterCallouts => waterCallouts;
        public Rect FullMapWaterLegendRect { get; private set; }

        public float SampleTerrainHeight(float x, float z)
        {
            return heightSampler != null ? heightSampler(x, z) : 0f;
        }

        public bool IsGentleRouteActive
        {
            get
            {
                if (gentleTrail == null || gentleTrail.Length == 0) return false;
                if (directTrail == null || directTrail.Length == 0) return true;
                if (route != null)
                {
                    if (route.PlannedTrail == PrototypeRoute.Trail.Gentle) return true;
                    if (route.PlannedTrail == PrototypeRoute.Trail.Direct) return false;
                    if (route.OutboundTrail == PrototypeRoute.Trail.Gentle) return true;
                    if (route.OutboundTrail == PrototypeRoute.Trail.Direct) return false;
                }
                return false;
            }
        }

        public Vector3[] ActiveTrailPoints => IsGentleRouteActive ? gentleTrail : directTrail;
        public string ActiveTrailName => IsGentleRouteActive ? "Lối thoải" : "Lối dốc";

        public Vector3? ActiveObjectivePoint
        {
            get
            {
                if (route == null || route.ReturnedToTrailhead || directTrail == null || directTrail.Length == 0)
                {
                    return null;
                }
                if (route.HasJunctionCheckpoint && !route.ReachedJunction && junctionPoint.HasValue)
                {
                    return junctionPoint.Value;
                }
                return route.ReachedDestination ? directTrail[0] : directTrail[^1];
            }
        }

        public string MinimapObjectiveLabel
        {
            get
            {
                if (route == null) return "Valley Trail";
                if (route.ReturnedToTrailhead) return "Hoàn thành";
                if (route.HasJunctionCheckpoint && !route.ReachedJunction) return "Ngã rẽ";
                return route.ReachedDestination ? "Về trạm nghỉ" : "Đài ngắm cảnh";
            }
        }

        public void ConfigureMap(
            Rect bounds,
            Func<float, float, float> sampleHeight,
            float minHeight,
            float maxHeight,
            float contourStep,
            Func<float, float, bool> sampleWater = null,
            float sampleDistance = 0.45f)
        {
            mapBounds = bounds;
            heightSampler = sampleHeight ?? PrototypeLandscape.GroundHeight;
            waterSampler = sampleWater;
            reliefMinHeight = minHeight;
            reliefMaxHeight = Mathf.Max(minHeight + 1f, maxHeight);
            contourInterval = Mathf.Max(0.25f, contourStep);
            traceSampleDistance = Mathf.Max(0.15f, sampleDistance);
            applyHillshade = sampleHeight != null;
            if (reliefMap != null)
            {
                Destroy(reliefMap);
                reliefMap = null;
            }
        }

        public void SetJunction(Vector3 worldPoint)
        {
            junctionPoint = worldPoint;
        }

        // Optional usable rest spot shown only on the full map (M), never on the minimap.
        public void SetRestSpot(Vector3 worldPoint)
        {
            restSpot = worldPoint;
        }

        // Optional usable water refill anchor (a point inside a real F refill zone), shown only on the full map.
        public void AddWaterPoint(Vector3 worldPoint)
        {
            waterPoints.Add(worldPoint);
        }

        public void SetTrails(Vector3[] direct, Vector3[] gentle)
        {
            directTrail = direct;
            gentleTrail = gentle;
        }

        public void Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeRoute journey)
        {
            walker = player;
            orbitCamera = camera;
            route = journey;
            walker.Respawned += ResetTrace;
            ResetTrace();
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
        }

        public void ToggleMinimap()
        {
            MinimapEnabled = !MinimapEnabled;
        }

        // Applies the remembered N choice at startup.
        public void SetMinimapEnabled(bool enabled)
        {
            MinimapEnabled = enabled;
        }

        // Moves one zoom level in or out; false (nothing changes) at either end.
        public bool StepMinimapZoom(int delta)
        {
            int next = Mathf.Clamp(MinimapZoomLevel + delta, 0, MinimapZoomLevelCount - 1);
            if (next == MinimapZoomLevel) return false;
            MinimapZoomLevel = next;
            return true;
        }

        // Left click in GUI space (top-left origin). True when it landed on the visible minimap panel: the click is used there
        // and goes no further. Only the drawn (rounded) shape of an enabled button changes the zoom; a disabled end, the gap
        // or the map itself does nothing. Lays out only when called, so idle frames cost nothing.
        public bool HandleMinimapClick(Vector2 point)
        {
            if (!TryGetMinimapLayout(out MinimapLayout layout) || !layout.Panel.Contains(point))
            {
                return false;
            }
            if (RoundedContains(layout.ZoomIn, layout.ButtonRadius, point))
            {
                StepMinimapZoom(1);
            }
            else if (RoundedContains(layout.ZoomOut, layout.ButtonRadius, point))
            {
                StepMinimapZoom(-1);
            }
            return true;
        }

        // Same geometry and world window the minimap is drawn with. False while it is hidden (N off, full map open, no trails,
        // screen too small). Allocation-free.
        public bool TryGetMinimapLayout(out MinimapLayout layout)
        {
            layout = default;
            if (IsOpen || !MinimapEnabled || walker == null || route == null || directTrail == null || directTrail.Length == 0
                || gentleTrail == null || gentleTrail.Length == 0
                || !ComputeMinimapFrame(out Rect panel, out Rect canvas, out Rect zoomIn, out Rect zoomOut, out float radius))
            {
                return false;
            }
            layout = new MinimapLayout(panel, canvas, zoomIn, zoomOut, ComputeMinimapView(canvas), radius);
            return true;
        }

        // The canvas, panel height and footer keep their original geometry; the zoom rail only widens the panel to the right,
        // so it never covers map data.
        private static bool ComputeMinimapFrame(out Rect panel, out Rect canvas, out Rect zoomIn, out Rect zoomOut, out float radius)
        {
            panel = canvas = zoomIn = zoomOut = Rect.zero;
            radius = 0f;
            float scale = PrototypeHud.Scale;
            float margin = PrototypeHud.Margin;
            float pad = Mathf.Round(5f * scale);
            float footerH = Mathf.Round(32f * scale);
            float canvasW = Mathf.Min(Mathf.Round(360f * scale), Mathf.Floor(PrototypeHud.ScreenWidth * .30f)) - pad * 2f;
            float canvasH = Mathf.Floor(canvasW / TargetMinimapAspect);
            if (canvasW < 150f || canvasH < 88f)
            {
                return false;
            }

            float button = Mathf.Max(20f, Mathf.Round(26f * scale));
            float panelWidth = canvasW + pad * 2f + button + pad;
            float panelHeight = pad + canvasH + footerH + Mathf.Round(4f * scale);
            float centerY = Mathf.Min(PrototypeHud.ScreenHeight * .57f, PrototypeHud.DockTop - margin - panelHeight * .5f);
            panel = new Rect(margin, Mathf.Round(centerY - panelHeight * .5f), panelWidth, panelHeight);
            canvas = new Rect(panel.x + pad, panel.y + pad, canvasW, canvasH);

            // + on top, − below, level pips between them; the group is centred on the canvas height.
            float gap = Mathf.Round(4f * scale);
            float group = button * 2f + gap * 2f + PipColumnHeight(scale);
            float top = Mathf.Round(canvas.y + (canvasH - group) * .5f);
            zoomIn = new Rect(canvas.xMax + pad, top, button, button);
            zoomOut = new Rect(zoomIn.x, top + group - button, button, button);
            radius = Mathf.Round(5f * scale);
            return true;
        }

        private static float PipSize(float scale) => Mathf.Max(4f, Mathf.Round(6f * scale));
        private static float PipColumnHeight(float scale) => PipSize(scale) * MinimapZoomLevelCount + Mathf.Round(4f * scale) * (MinimapZoomLevelCount - 1);

        // Strictly uniform-scale north-up world window inside mapBounds (zero geometry distortion). Level 0 is the original
        // framing (player plus a lean toward the next checkpoint); closer levels keep the player at the centre. Both clamp to mapBounds.
        private Rect ComputeMinimapView(Rect canvas)
        {
            float actualAspect = canvas.width / canvas.height;
            float viewW = Mathf.Min(mapBounds.width, mapBounds.height * actualAspect) / MinimapZoomFactor(MinimapZoomLevel);
            float viewH = viewW / actualAspect;

            Vector2 playerXZ = ToGroundPoint(walker.transform.position);
            float targetX = playerXZ.x;
            float targetZ = playerXZ.y;
            Vector3? activeObj = ActiveObjectivePoint;
            if (MinimapZoomLevel == 0 && activeObj.HasValue)
            {
                targetX = Mathf.Lerp(playerXZ.x, activeObj.Value.x, 0.30f);
                // Leave room for the pennant above the next checkpoint without pushing the player off the map.
                float playerInset = viewH * .12f;
                float desiredZ = Mathf.Lerp(playerXZ.y, activeObj.Value.z, .50f) + viewH * .05f;
                targetZ = Mathf.Clamp(desiredZ, playerXZ.y - viewH * .5f + playerInset,
                    playerXZ.y + viewH * .5f - playerInset);
            }

            float minCX = mapBounds.xMin + viewW * 0.5f;
            float maxCX = mapBounds.xMax - viewW * 0.5f;
            float minCZ = mapBounds.yMin + viewH * 0.5f;
            float maxCZ = mapBounds.yMax - viewH * 0.5f;
            float centerX = minCX <= maxCX ? Mathf.Clamp(targetX, minCX, maxCX) : mapBounds.center.x;
            float centerZ = minCZ <= maxCZ ? Mathf.Clamp(targetZ, minCZ, maxCZ) : mapBounds.center.y;
            return new Rect(centerX - viewW * 0.5f, centerZ - viewH * 0.5f, viewW, viewH);
        }

        // Point inside the rounded rect exactly as DrawRoundedRect draws it (corner cut-outs excluded).
        public static bool RoundedContains(Rect r, float radius, Vector2 p)
        {
            if (!r.Contains(p)) return false;
            float rad = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            float dx = Mathf.Max(Mathf.Max(r.xMin + rad - p.x, p.x - (r.xMax - rad)), 0f);
            float dy = Mathf.Max(Mathf.Max(r.yMin + rad - p.y, p.y - (r.yMax - rad)), 0f);
            return dx * dx + dy * dy <= rad * rad;
        }

        private void LateUpdate()
        {
            if (walker == null)
            {
                return;
            }

            Vector2 current = ToGroundPoint(walker.transform.position);
            if ((current - lastTracePoint).sqrMagnitude < traceSampleDistance * traceSampleDistance)
            {
                return;
            }

            lastTracePoint = current;
            trace.Enqueue(current);
            if (trace.Count > MaxTracePoints)
            {
                trace.Dequeue();
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || walker == null || route == null)
            {
                return;
            }

            if (reliefMap == null)
            {
                reliefMap = CreateReliefMap();
                ReliefTextureBuildCount++;
            }

            FullMapRestMarkerScreenPos = null;
            FullMapRestMarkerRect = Rect.zero;
            FullMapRestLegendRect = Rect.zero;
            FullMapCanvasRect = Rect.zero;
            FullMapWaterLegendRect = Rect.zero;
            waterMarkerRects.Clear();
            waterAnchorScreen.Clear();
            waterCallouts.Clear();
            if (!IsOpen)
            {
                FullMapPanelRect = Rect.zero;
                DrawMinimap();
                return;
            }

            IsMinimapVisible = false;
            MinimapPanelRect = Rect.zero;
            MinimapCanvasRect = Rect.zero;
            MinimapZoomInRect = MinimapZoomOutRect = Rect.zero;
            MinimapObjectiveScreenPos = null;
            EnsureMinimapStyles();

            float scale = PrototypeHud.Scale;
            float gutter = PrototypeHud.Margin;
            float aspect = mapBounds.height / Mathf.Max(1f, mapBounds.width);
            float pad = Mathf.Round(10f * scale);
            float headerH = Mathf.Round(28f * scale);
            int legendRows = (restSpot.HasValue ? 1 : 0) + (waterPoints.Count > 0 ? 1 : 0);
            float footerH = Mathf.Round((44f + 20f * legendRows) * scale);
            float maxHeight = PrototypeHud.DockTop - gutter * 2f - headerH - footerH - pad * 2f;
            float compassLeft = (Screen.width - PrototypeHud.CompassWidth) * 0.5f;
            float maxWidth = Mathf.Min(
                Screen.width - PrototypeHud.RightRailWidth - gutter * 3f - pad * 2f,
                compassLeft - gutter * 2f - pad * 2f);
            float width = Mathf.Min(Mathf.Round(420f * scale), maxWidth, maxHeight / Mathf.Max(0.25f, aspect));
            if (width < 140f)
            {
                FullMapPanelRect = Rect.zero;
                return;
            }
            width = Mathf.Floor(width);
            float height = Mathf.Floor(width * aspect);
            float panelWidth = Mathf.Max(220f, width + pad * 2f);
            float panelHeight = headerH + height + footerH + pad * 2f;
            Rect panel = new(gutter, gutter, panelWidth, panelHeight);
            FullMapPanelRect = panel;

            int previousDepth = GUI.depth;
            GUI.depth = -10;
            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.Background, PrototypeHud.WarmBorderStrong);

            Rect hdrRect = new(panel.x + pad, panel.y + pad, panelWidth - pad * 2f - 84f, headerH);
            Rect closeRect = new(panel.xMax - pad - 84f, panel.y + pad, 84f, headerH);
            PrototypeHud.DrawShadowLabel(hdrRect, "Bản đồ địa hình", titleStyle);
            GUI.Label(closeRect, "[M] Đóng", fullCloseStyle);

            Rect map = new(panel.x + (panelWidth - width) * 0.5f, panel.y + pad + headerH, width, height);
            FullMapCanvasRect = map;
            GUI.DrawTexture(map, reliefMap);
            PrototypeHud.DrawRoundedBorder(map, PrototypeHud.WarmBorder, Mathf.Round(4f * scale), 1.15f);
            GUI.BeginGroup(map);
            Rect localMap = new(0f, 0f, width, height);
            DrawFullMapContents(localMap);
            GUI.EndGroup();
            if (FullMapRestMarkerScreenPos.HasValue)
            {
                FullMapRestMarkerScreenPos = map.position + FullMapRestMarkerScreenPos.Value;
                Rect local = FullMapRestMarkerRect;
                FullMapRestMarkerRect = new Rect(local.position + map.position, local.size);
            }
            for (int i = 0; i < waterMarkerRects.Count; i++)
            {
                waterMarkerRects[i] = new Rect(waterMarkerRects[i].position + map.position, waterMarkerRects[i].size);
                waterAnchorScreen[i] += map.position;
            }

            float footer = map.yMax + Mathf.Round(6f * scale);
            DrawLegend(panel.x + pad, footer, BrownTrail, "Lối dốc");
            DrawLegend(panel.x + pad + Mathf.Round(82f * scale), footer, BlueTrail, "Lối thoải");
            DrawLegend(panel.x + pad + Mathf.Round(170f * scale), footer, WalkedTrail, "Đã đi");
            float row = Mathf.Round(20f * scale);
            bool clipped = false;
            if (restSpot.HasValue)
            {
                float badge = Mathf.Round(14f * scale);
                DrawRestBadge(new Rect(panel.x + pad, footer + row + Mathf.Round(2f * scale), badge, badge));
                Rect legend = new(panel.x + pad + badge + Mathf.Round(5f * scale), footer + row, panelWidth - pad * 2f - badge - Mathf.Round(5f * scale), Mathf.Round(18f * scale));
                GUI.Label(legend, RestLegendText, fullFooterStyle);
                FullMapRestLegendRect = new Rect(panel.x + pad, legend.y, legend.xMax - panel.x - pad, legend.height);
                clipped = PrototypeHud.IsTextClipped(RestLegendText, fullFooterStyle, legend.width);
                footer += row;
            }
            if (waterPoints.Count > 0)
            {
                float icon = Mathf.Round(14f * scale);
                DrawWaterDrop(new Vector2(panel.x + pad + icon * 0.5f, footer + row + Mathf.Round(2f * scale) + icon * 0.62f), icon);
                Rect legend = new(panel.x + pad + icon + Mathf.Round(5f * scale), footer + row, panelWidth - pad * 2f - icon - Mathf.Round(5f * scale), Mathf.Round(18f * scale));
                GUI.Label(legend, WaterLegendText, fullFooterStyle);
                FullMapWaterLegendRect = new Rect(panel.x + pad, legend.y, legend.xMax - panel.x - pad, legend.height);
                clipped |= PrototypeHud.IsTextClipped(WaterLegendText, fullFooterStyle, legend.width);
                footer += row;
            }
            string goal = route.HasJunctionCheckpoint
                ? $"Mốc {route.CompletedCheckpoints}/{route.TotalCheckpoints} · {route.CurrentObjective}"
                : (route.ReturnedToTrailhead ? "Đã về trạm" : route.ReachedDestination ? "Về trạm nghỉ" : "Đến đài ngắm cảnh");
            GUI.Label(new Rect(panel.x + pad, footer + row, panelWidth - pad * 2f, Mathf.Round(20f * scale)), goal, fullFooterStyle);
            LastFullMapTextClipped = clipped || PrototypeHud.IsTextClipped(goal, fullFooterStyle, panelWidth - pad * 2f);
            GUI.depth = previousDepth;
        }

        private void DrawMinimap()
        {
            if (!MinimapEnabled)
            {
                IsMinimapVisible = false;
                MinimapPanelRect = Rect.zero;
                MinimapCanvasRect = Rect.zero;
                MinimapZoomInRect = MinimapZoomOutRect = Rect.zero;
                MinimapObjectiveScreenPos = null;
                return;
            }

            if (directTrail == null || directTrail.Length == 0 || gentleTrail == null || gentleTrail.Length == 0)
            {
                IsMinimapVisible = false;
                MinimapZoomInRect = MinimapZoomOutRect = Rect.zero;
                return;
            }

            EnsureMinimapStyles();

            float scale = PrototypeHud.Scale;
            float pad = Mathf.Round(5f * scale);
            float footerH = Mathf.Round(32f * scale);
            if (!TryGetMinimapLayout(out MinimapLayout layout))
            {
                IsMinimapVisible = false;
                MinimapPanelRect = Rect.zero;
                MinimapCanvasRect = Rect.zero;
                MinimapZoomInRect = MinimapZoomOutRect = Rect.zero;
                return;
            }

            Rect panel = layout.Panel;
            Rect canvas = layout.Canvas;
            Vector3? activeObj = ActiveObjectivePoint;
            Rect viewBounds = layout.View;
            MinimapViewBounds = viewBounds;
            MinimapScaleUniformityError = Mathf.Abs((canvas.width / viewBounds.width) - (canvas.height / viewBounds.height));

            IsMinimapVisible = true;
            MinimapPanelRect = panel;
            MinimapCanvasRect = canvas;

            int previousDepth = GUI.depth;
            GUI.depth = -5;

            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorderStrong, PrototypeHud.CornerRadius, 1.4f);

            // Sample sub-UV of the single cached relief texture with zero per-frame allocation.
            Rect uvRect = new(
                (viewBounds.xMin - mapBounds.xMin) / mapBounds.width,
                (viewBounds.yMin - mapBounds.yMin) / mapBounds.height,
                viewBounds.width / mapBounds.width,
                viewBounds.height / mapBounds.height);
            GUI.DrawTextureWithTexCoords(canvas, reliefMap, uvRect, false);
            PrototypeHud.DrawRoundedBorder(canvas, PrototypeHud.WarmBorderStrong, Mathf.Round(4f * scale), 1f);

            GUI.BeginGroup(canvas);
            Rect localMap = new(0f, 0f, canvas.width, canvas.height);
            DrawMinimapContents(localMap, canvas.position, viewBounds);
            GUI.EndGroup();

            DrawMinimapZoomRail(layout);

            // Sleek lower telemetry strip: active next checkpoint, real straight-line distance, and [M] hint.
            // Spans the canvas width only, exactly as before the zoom rail widened the panel.
            float footerY = canvas.yMax + Mathf.Round(2f * scale);
            PrototypeHud.Fill(new Rect(panel.x + pad, footerY, canvas.width, 1f), PrototypeHud.Divider);
            float stripY = footerY + Mathf.Round(2f * scale);

            string objectiveText = MinimapObjectiveLabel;
            string metricText = BuildMinimapMetricText(activeObj);
            const string hintText = "[M]";

            float hintW = Mathf.Round(30f * scale);
            float metricW = Mathf.Round(66f * scale);
            float iconSize = Mathf.Round(18f * scale);
            float textLeft = panel.x + pad + iconSize + Mathf.Round(5f * scale);

            Rect iconRect = new(panel.x + pad, stripY + (footerH - iconSize) * 0.5f, iconSize, iconSize);
            if (activeObj.HasValue)
            {
                PrototypeHud.DrawIcon(HudIcon.Flag, iconRect, PrototypeHud.Cream, PrototypeHud.FlagRed);
            }
            else
            {
                PrototypeHud.DrawDiamond(iconRect.center, 7f * scale, PrototypeHud.CompleteGreen);
            }

            float footerRight = canvas.xMax;
            Rect objRect = new(textLeft, stripY, footerRight - hintW - metricW - textLeft - 4f, footerH);
            Rect metricRect = new(footerRight - hintW - metricW, stripY, metricW, footerH);
            Rect hintRect = new(footerRight - hintW, stripY, hintW, footerH);

            PrototypeHud.DrawShadowLabel(objRect, objectiveText, miniFooterStyle);
            GUI.Label(metricRect, metricText, miniMetricStyle);
            GUI.Label(hintRect, hintText, miniHintStyle);

            LastMinimapTextClipped =
                PrototypeHud.IsTextClipped(objectiveText, miniFooterStyle, objRect.width)
                || PrototypeHud.IsTextClipped(metricText, miniMetricStyle, metricRect.width)
                || PrototypeHud.IsTextClipped(hintText, miniHintStyle, hintRect.width);

            GUI.depth = previousDepth;
        }

        // Compact +/− rail with one pip per level (lit up to the current one). Hover follows the IMGUI mouse like the other HUD
        // buttons; a disabled end is dimmed and has no hover. Glyphs are drawn lines: no strings or GUIContent per frame.
        private void DrawMinimapZoomRail(MinimapLayout layout)
        {
            float scale = PrototypeHud.Scale;
            Vector2 mouse = Event.current.mousePosition;
            MinimapZoomInRect = layout.ZoomIn;
            MinimapZoomOutRect = layout.ZoomOut;
            DrawZoomButton(layout.ZoomIn, layout.ButtonRadius, CanZoomMinimapIn, true, mouse, scale);
            DrawZoomButton(layout.ZoomOut, layout.ButtonRadius, CanZoomMinimapOut, false, mouse, scale);

            float pip = PipSize(scale);
            float step = pip + Mathf.Round(4f * scale);
            float gap = Mathf.Round(4f * scale);
            float x = layout.ZoomIn.center.x;
            // Top pip = closest level, next to +; bottom pip = the original range, next to −.
            float y = layout.ZoomIn.yMax + gap + pip * .5f;
            for (int i = MinimapZoomLevelCount - 1; i >= 0; i--)
            {
                bool lit = i <= MinimapZoomLevel;
                PrototypeHud.DrawDisc(new Vector2(x, y), pip + 2f, MarkerHalo);
                PrototypeHud.DrawDisc(new Vector2(x, y), pip, lit ? PrototypeHud.Accent : PrototypeHud.WarmBorder);
                y += step;
            }
        }

        private static void DrawZoomButton(Rect r, float radius, bool enabled, bool plus, Vector2 mouse, float scale)
        {
            bool hover = enabled && RoundedContains(r, radius, mouse);
            Color fill = !enabled ? PrototypeHud.BackgroundDeep : hover ? PrototypeHud.PanelHeader : PrototypeHud.PanelInner;
            Color border = !enabled ? PrototypeHud.Divider : hover ? PrototypeHud.WarmBorderStrong : PrototypeHud.WarmBorder;
            PrototypeHud.DrawRoundedPanel(r, fill, border, radius, 1f);
            Color glyph = enabled ? PrototypeHud.Cream : new Color(PrototypeHud.CreamMuted.r, PrototypeHud.CreamMuted.g, PrototypeHud.CreamMuted.b, .38f);
            float half = Mathf.Round(r.width * .27f);
            float stroke = Mathf.Max(1.6f, Mathf.Round(2f * scale));
            Vector2 c = r.center;
            PrototypeHud.DrawLine(new Vector2(c.x - half, c.y), new Vector2(c.x + half, c.y), stroke, glyph);
            if (plus)
            {
                PrototypeHud.DrawLine(new Vector2(c.x, c.y - half), new Vector2(c.x, c.y + half), stroke, glyph);
            }
        }

        private string BuildMinimapMetricText(Vector3? activeObj)
        {
            if (route != null && route.ReturnedToTrailhead)
            {
                return $"{route.CompletedCheckpoints}/{route.TotalCheckpoints}";
            }
            if (activeObj.HasValue && walker != null)
            {
                Vector3 pos = walker.transform.position;
                float dist = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(activeObj.Value.x, activeObj.Value.z));
                return $"{dist:F0} m";
            }
            return route != null && route.HasJunctionCheckpoint ? $"{route.CompletedCheckpoints}/{route.TotalCheckpoints}" : string.Empty;
        }

        private void DrawMinimapContents(Rect localMap, Vector2 canvasOrigin, Rect viewBounds)
        {
            float scale = PrototypeHud.Scale;
            bool gentleActive = IsGentleRouteActive;
            Vector3[] mutedTrail = gentleActive ? directTrail : gentleTrail;
            Vector3[] activeTrail = gentleActive ? gentleTrail : directTrail;

            // Secondary branch stays visible but visually muted so the active route reads immediately.
            DrawTrailSolid(localMap, mutedTrail, viewBounds, MutedBranch, 1.6f * scale);

            // Real walked trace subtly layered underneath active dots.
            if (trace.Count > 1)
            {
                Vector2 previous = Project(trace.Peek(), localMap, viewBounds);
                foreach (Vector2 point in trace)
                {
                    Vector2 next = Project(point, localMap, viewBounds);
                    PrototypeHud.DrawLine(previous, next, 1.3f, WalkedTrail);
                    previous = next;
                }
            }

            // Active route rendered as a crisp amber dotted path from real trail geometry.
            DrawTrailSolid(localMap, activeTrail, viewBounds, TrailShadow, 6f * scale);
            DrawDottedAmberTrail(localMap, activeTrail, viewBounds, 8.5f * scale, 6f * scale);

            // Subtle reference dots for Trailhead, Junction, Lookout.
            DrawDot(Project(ToGroundPoint(directTrail[0]), localMap, viewBounds), 4.5f, MutedPoi);
            if (junctionPoint.HasValue)
            {
                DrawDot(Project(ToGroundPoint(junctionPoint.Value), localMap, viewBounds), 4.5f, MutedPoi);
            }
            DrawDot(Project(ToGroundPoint(directTrail[^1]), localMap, viewBounds), 4.5f, MutedPoi);

            // Red/amber flag icon on the actual next checkpoint (clamped neatly inside edges if outside cropped window).
            Vector3? activePoint = ActiveObjectivePoint;
            if (activePoint.HasValue)
            {
                Vector2 targetLocal = Project(ToGroundPoint(activePoint.Value), localMap, viewBounds);
                float flagSize = Mathf.Round(35f * scale);
                float edgePad = Mathf.Round(12f * scale);
                Vector2 clamped = new(
                    Mathf.Clamp(targetLocal.x, edgePad, localMap.width - flagSize),
                    Mathf.Clamp(targetLocal.y, flagSize, localMap.height - edgePad));
                // Anchor flag pole base cleanly on the target point.
                Rect flagRect = new(clamped.x - flagSize * 0.28f, clamped.y - flagSize * 0.92f, flagSize, flagSize);
                PrototypeHud.DrawDisc(clamped, 15f * scale, MarkerHalo);
                PrototypeHud.DrawDisc(clamped, 11f * scale, PrototypeHud.Cream);
                PrototypeHud.DrawDisc(clamped, 8f * scale, PrototypeHud.FlagRed);
                PrototypeHud.DrawIcon(HudIcon.Flag, flagRect, PrototypeHud.Cream, PrototypeHud.FlagRed);
                MinimapObjectiveScreenPos = canvasOrigin + clamped;
            }
            else
            {
                MinimapObjectiveScreenPos = null;
            }

            // Understated North indicator (^ B) in top-left corner matching reference style.
            float nx = Mathf.Round(21f * scale);
            float ny = Mathf.Round(14f * scale);
            PrototypeHud.DrawDisc(new Vector2(nx, ny + 10f * scale), 33f * scale, TrailShadow);
            PrototypeHud.DrawLine(new Vector2(nx - 4f * scale, ny + 4f * scale), new Vector2(nx, ny), 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(new Vector2(nx, ny), new Vector2(nx + 4f * scale, ny + 4f * scale), 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawShadowLabel(new Rect(nx - 10f * scale, ny + 4f * scale, 20f * scale, 16f * scale), "B", miniNorthStyle);

            // Live player position and terrain-facing arrow (strictly walker.FacingForward, not TPS camera yaw).
            Vector2 worldXZ = ToGroundPoint(walker.transform.position);
            Vector2 center = Project(worldXZ, localMap, viewBounds);
            float inset = 20f * scale;
            center.x = Mathf.Clamp(center.x, inset, localMap.width - inset);
            center.y = Mathf.Clamp(center.y, inset, localMap.height - inset);
            Vector3 facing = walker.FacingForward;
            Vector2 forward = new Vector2(facing.x, -facing.z).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector2.down;
            Vector2 side = new(-forward.y, forward.x);

            DrawPlayerArrow(center, forward, side, 18f * scale, 11f * scale);
            MinimapPlayerScreenPos = canvasOrigin + center;
            MinimapPlayerHeading2D = forward;
        }

        private void DrawFullMapContents(Rect map)
        {
            DrawTrailSolid(map, directTrail, mapBounds, BrownTrail, 3.2f);
            DrawTrailSolid(map, gentleTrail, mapBounds, BlueTrail, 3.2f);

            if (trace.Count > 1)
            {
                Vector2 previous = Project(trace.Peek(), map, mapBounds);
                foreach (Vector2 point in trace)
                {
                    Vector2 next = Project(point, map, mapBounds);
                    PrototypeHud.DrawLine(previous, next, 1.8f, WalkedTrail);
                    previous = next;
                }
            }

            // Usable campsite bench (same point as the E rest check), drawn under checkpoints, flag and player.
            if (restSpot.HasValue)
            {
                Vector2 rest = Project(ToGroundPoint(restSpot.Value), map, mapBounds);
                float size = Mathf.Max(12f, Mathf.Round(15f * PrototypeHud.Scale));
                Rect badge = new(rest.x - size * 0.5f, rest.y - size * 0.5f, size, size);
                DrawRestBadge(badge);
                FullMapRestMarkerScreenPos = rest;
                FullMapRestMarkerRect = badge;
            }

            // Water refill anchors. One sitting on a checkpoint dot gets a short leader callout instead of hiding it.
            if (waterPoints.Count > 0)
            {
                DrawWaterMarkers(map);
            }

            if (directTrail != null && directTrail.Length > 0)
            {
                DrawDot(Project(ToGroundPoint(directTrail[0]), map, mapBounds), 8f, PrototypeHud.CompleteGreen);
                DrawDot(Project(ToGroundPoint(directTrail[^1]), map, mapBounds), 9f, LookoutColor);
            }
            if (junctionPoint.HasValue)
            {
                DrawDot(Project(ToGroundPoint(junctionPoint.Value), map, mapBounds), 8f, JunctionColor);
            }

            Vector3? activePoint = ActiveObjectivePoint;
            if (activePoint.HasValue)
            {
                Vector2 target = Project(ToGroundPoint(activePoint.Value), map, mapBounds);
                Rect flagRect = new(target.x - 6f, target.y - 18f, 20f, 20f);
                PrototypeHud.DrawDisc(target, 9f, MarkerHalo);
                PrototypeHud.DrawIcon(HudIcon.Flag, flagRect, PrototypeHud.Cream, PrototypeHud.FlagRed);
            }

            Vector2 center = Project(ToGroundPoint(walker.transform.position), map, mapBounds);
            Vector3 facing = walker.FacingForward;
            Vector2 forward = new Vector2(facing.x, -facing.z).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector2.down;
            Vector2 side = new(-forward.y, forward.x);
            DrawPlayerArrow(center, forward, side, 12f, 6.5f);
        }

        private void DrawDottedAmberTrail(Rect localMap, Vector3[] points, Rect bounds, float stepPx, float dotSize)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            float carry = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = Project(ToGroundPoint(points[i - 1]), localMap, bounds);
                Vector2 b = Project(ToGroundPoint(points[i]), localMap, bounds);
                Vector2 seg = b - a;
                float len = seg.magnitude;
                if (len < 0.5f)
                {
                    continue;
                }
                Vector2 dir = seg / len;
                float dist = carry;
                while (dist <= len)
                {
                    Vector2 p = a + dir * dist;
                    if (p.x >= -dotSize && p.x <= localMap.width + dotSize && p.y >= -dotSize && p.y <= localMap.height + dotSize)
                    {
                        PrototypeHud.DrawDisc(p, dotSize + 2f, MarkerHalo);
                        PrototypeHud.DrawDisc(p, dotSize, TrailGold);
                    }
                    dist += stepPx;
                }
                carry = dist - len;
            }
        }

        private void DrawTrailSolid(Rect map, Vector3[] points, Rect bounds, Color color, float width)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            Vector2 previous = Project(ToGroundPoint(points[0]), map, bounds);
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 next = Project(ToGroundPoint(points[i]), map, bounds);
                PrototypeHud.DrawLine(previous, next, width, color);
                previous = next;
            }
        }

        private void EnsureMinimapStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (miniFooterStyle != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            fullCloseStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            fullFooterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            miniNorthStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = PrototypeHud.Cream }
            };
            miniFooterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            miniMetricStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            miniHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
        }

        private static void DrawPlayerArrow(Vector2 center, Vector2 forward, Vector2 side, float length, float wingSpan)
        {
            Vector2 tail = center - forward * (length * 0.06f);
            Vector2 tip = center + forward * length;
            Vector2 leftWing = center - forward * (length * 0.5f) + side * wingSpan;
            Vector2 rightWing = center - forward * (length * 0.5f) - side * wingSpan;

            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Vector2.SignedAngle(Vector2.up, forward), center);
            PrototypeHud.DrawDownTriangle(center + Vector2.up * (length * .25f), wingSpan * 2.1f, length * 1.5f, MarkerHalo);
            GUI.matrix = previous;
            PrototypeHud.DrawLine(tip, leftWing, 3.8f, MarkerHalo);
            PrototypeHud.DrawLine(tip, rightWing, 3.8f, MarkerHalo);
            PrototypeHud.DrawLine(leftWing, tail, 3.2f, MarkerHalo);
            PrototypeHud.DrawLine(rightWing, tail, 3.2f, MarkerHalo);

            PrototypeHud.DrawLine(tip, leftWing, 2.0f, PlayerArrowFill);
            PrototypeHud.DrawLine(tip, rightWing, 2.0f, PlayerArrowFill);
            PrototypeHud.DrawLine(leftWing, tail, 1.6f, PlayerArrowFill);
            PrototypeHud.DrawLine(rightWing, tail, 1.6f, PlayerArrowFill);
        }

        private void DrawWaterMarkers(Rect map)
        {
            float scale = PrototypeHud.Scale;
            float size = Mathf.Max(12f, Mathf.Round(16f * scale));
            float reach = Mathf.Round(30f * scale);
            Rect restRect = FullMapRestMarkerRect;
            foreach (Vector3 point in waterPoints)
            {
                Vector2 anchor = Project(ToGroundPoint(point), map, mapBounds);
                bool callout = NearCheckpoint(anchor, map, size * 0.5f + 7f);
                Vector2 center = anchor;
                if (callout)
                {
                    center = anchor + CalloutDirections[0] * reach;
                    foreach (Vector2 dir in CalloutDirections)
                    {
                        Vector2 c = anchor + dir * reach;
                        if (CalloutIsClear(c, size, map, restRect))
                        {
                            center = c;
                            break;
                        }
                    }
                    Vector2 dirToMarker = (center - anchor).normalized;
                    Vector2 a = anchor + dirToMarker * Mathf.Round(6f * scale);
                    Vector2 b = center - dirToMarker * (size * 0.45f);
                    PrototypeHud.DrawLine(a, b, 3.4f, MarkerHalo);
                    PrototypeHud.DrawLine(a, b, 1.4f, PrototypeHud.Cream);
                }
                Rect marker = DrawWaterDrop(center, size);
                waterMarkerRects.Add(marker);
                waterAnchorScreen.Add(anchor);
                waterCallouts.Add(callout);
            }
        }

        private bool NearCheckpoint(Vector2 p, Rect map, float radius)
        {
            if (directTrail != null && directTrail.Length > 0)
            {
                if ((Project(ToGroundPoint(directTrail[0]), map, mapBounds) - p).magnitude < radius) return true;
                if ((Project(ToGroundPoint(directTrail[^1]), map, mapBounds) - p).magnitude < radius) return true;
            }
            return junctionPoint.HasValue && (Project(ToGroundPoint(junctionPoint.Value), map, mapBounds) - p).magnitude < radius;
        }

        private bool CalloutIsClear(Vector2 c, float size, Rect map, Rect restRect)
        {
            float half = size * 0.5f + 3f;
            if (c.x - half < 0f || c.y - half < 0f || c.x + half > map.width || c.y + half > map.height) return false;
            if (NearCheckpoint(c, map, half + 6f)) return false;
            if (restRect.width > 0f && restRect.Overlaps(new Rect(c.x - half, c.y - half, half * 2f, half * 2f))) return false;
            return DistanceToTrail(c, directTrail, map) > half + 2f && DistanceToTrail(c, gentleTrail, map) > half + 2f;
        }

        private float DistanceToTrail(Vector2 p, Vector3[] trail, Rect map)
        {
            if (trail == null || trail.Length < 2) return float.MaxValue;
            float best = float.MaxValue;
            Vector2 a = Project(ToGroundPoint(trail[0]), map, mapBounds);
            for (int i = 1; i < trail.Length; i++)
            {
                Vector2 b = Project(ToGroundPoint(trail[i]), map, mapBounds);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                a = b;
            }
            return best;
        }

        // Teardrop whose round bulb is centred on the given point. Returns its bounding rect.
        private static Rect DrawWaterDrop(Vector2 bulbCenter, float size)
        {
            Rect r = new(bulbCenter.x - size * 0.5f, bulbCenter.y - size * 0.64f, size, size);
            Rect halo = new(r.x - 2f, r.y - 2.5f, r.width + 4f, r.height + 4f);
            PrototypeHud.DrawIcon(HudIcon.Droplet, halo, MarkerHalo, MarkerHalo);
            PrototypeHud.DrawIcon(HudIcon.Droplet, r, WaterFill, WaterFill);
            PrototypeHud.DrawDisc(new Vector2(bulbCenter.x - size * 0.11f, bulbCenter.y - size * 0.06f), Mathf.Max(2f, size * 0.16f), WaterHighlight);
            return r;
        }

        private static void DrawRestBadge(Rect r)
        {
            float radius = Mathf.Round(r.width * 0.22f);
            PrototypeHud.DrawRoundedRect(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), MarkerHalo, radius + 2f);
            PrototypeHud.DrawRoundedRect(r, RestBadgeFill, radius);
            PrototypeHud.DrawRoundedBorder(r, PrototypeHud.Cream, radius, 1f);
            float inset = Mathf.Round(r.width * 0.16f);
            PrototypeHud.DrawIcon(HudIcon.Rest, new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f), PrototypeHud.Cream, PrototypeHud.Cream);
        }

        private static void DrawDot(Vector2 center, float size, Color color)
        {
            PrototypeHud.DrawDisc(center, size, color);
        }

        private void DrawLegend(float x, float y, Color swatch, string label)
        {
            float scale = PrototypeHud.Scale;
            PrototypeHud.Fill(new Rect(x, y + Mathf.Round(5f * scale), Mathf.Round(10f * scale), Mathf.Round(8f * scale)), swatch);
            GUI.Label(new Rect(x + Mathf.Round(14f * scale), y, Mathf.Round(72f * scale), Mathf.Round(18f * scale)), label, fullFooterStyle);
        }

        private static Vector2 Project(Vector2 position, Rect rect, Rect bounds)
        {
            return new Vector2(
                rect.x + (position.x - bounds.xMin) / bounds.width * rect.width,
                rect.y + (bounds.yMax - position.y) / bounds.height * rect.height);
        }

        private static Vector2 ToGroundPoint(Vector3 position) => new(position.x, position.z);

        private static bool DefaultWaterSampler(float x, float z)
        {
            return Mathf.Abs(x - PrototypeLandscape.CreekX(z)) <= 2.2f;
        }

        private Texture2D CreateReliefMap()
        {
            // Sample each height just once. Derive slopes and contour widths from this same grid.
            int size = applyHillshade ? 448 : 224;
            float stepX = mapBounds.width / size;
            float stepZ = mapBounds.height / size;
            var heights = new float[size * size];
            var pixels = new Color32[heights.Length];
            for (int row = 0; row < size; row++)
            {
                float z = mapBounds.yMin + (row + .5f) * stepZ;
                for (int column = 0; column < size; column++)
                {
                    float x = mapBounds.xMin + (column + .5f) * stepX;
                    heights[row * size + column] = heightSampler(x, z);
                }
            }

            var valley = new Color(.012f, .019f, .007f);
            var slope = new Color(.063f, .085f, .035f);
            var ridge = new Color(.204f, .245f, .071f);
            var contour = new Color(.38f, .425f, .156f);
            var creek = new Color(.024f, .072f, .076f);
            Vector3 light = new Vector3(-.72f, .58f, .48f).normalized;
            for (int row = 0; row < size; row++)
            {
                float z = mapBounds.yMin + (row + .5f) * stepZ;
                for (int column = 0; column < size; column++)
                {
                    int index = row * size + column;
                    float x = mapBounds.xMin + (column + .5f) * stepX;
                    if (waterSampler != null && waterSampler(x, z))
                    {
                        pixels[index] = creek;
                        continue;
                    }

                    float h = heights[index];
                    float dx = (heights[column < size - 1 ? index + 1 : index] - heights[column > 0 ? index - 1 : index]) * .5f;
                    float dz = (heights[row < size - 1 ? index + size : index] - heights[row > 0 ? index - size : index]) * .5f;
                    float t = Mathf.InverseLerp(reliefMinHeight, reliefMaxHeight, h);
                    Color tint = t < .50f ? Color.Lerp(valley, slope, t * 2f) : Color.Lerp(slope, ridge, t * 2f - 1f);
                    float illumination = 1f;
                    if (applyHillshade)
                    {
                        Vector3 normal = new Vector3(-dx / stepX, 1f, -dz / stepZ).normalized;
                        illumination = Mathf.Clamp(.19f + Vector3.Dot(normal, light) * 1.45f, .34f, 1.62f);
                    }

                    // Lift the uphill edge and shade its foot, keeping strokes fine even across shallow slopes.
                    float band = Mathf.Repeat(h - reliefMinHeight, contourInterval);
                    float gradient = Mathf.Max(.001f, Mathf.Sqrt(dx * dx + dz * dz));
                    // Suppress aliasing where many contour lines converge on steep slopes.
                    float spacing = contourInterval / gradient;
                    float edge = Mathf.Min(band, contourInterval - band) / gradient;
                    float line = Mathf.SmoothStep(1f, 0f, edge / 1.6f);
                    float shoulder = Mathf.SmoothStep(1f, 0f, band / (gradient * 6f));
                    float shadow = Mathf.SmoothStep(1f, 0f, (contourInterval - band) / (gradient * 7f));
                    float detail = Mathf.SmoothStep(.16f, 1f, Mathf.InverseLerp(4f, 15f, spacing));
                    Color color = tint * (illumination * (1f + detail * (.42f * shoulder - .30f * shadow)));
                    color = Color.Lerp(color, contour, .13f * detail * line);
                    color.a = 1f;
                    pixels[index] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void ResetTrace()
        {
            trace.Clear();
            lastTracePoint = ToGroundPoint(walker.transform.position);
            trace.Enqueue(lastTracePoint);
        }

        private void OnDestroy()
        {
            if (walker != null)
            {
                walker.Respawned -= ResetTrace;
            }
            if (reliefMap != null)
            {
                Destroy(reliefMap);
            }
        }
    }
}
