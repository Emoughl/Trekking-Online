using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeFieldMap : MonoBehaviour
    {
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
        // M map display layers (GDD v0.3 §22): the existing campsite and water legend rows double as on/off controls.
        // The state is spelled out in words, so it never depends on colour. "Ẩn" hides only the full-map marker.
        private const string RestLayerOnText = "[Hiện] " + RestLegendText;
        private const string RestLayerOffText = "[Ẩn] Chỗ nghỉ · bấm để hiện";
        private const string WaterLayerOnText = "[Hiện] " + WaterLegendText;
        private const string WaterLayerOffText = "[Ẩn] Lấy nước · bấm để hiện";
        // Optional VT-01 guide (GDD v0.3 §22, §27): its existing legend row is the on/off control. The label names what a
        // click does. Hiding never cancels the job; it only removes the map diamond and the progress hint line.
        internal const string SurveyGuideHideText = "Ẩn hướng dẫn VT-01";
        internal const string SurveyGuideShowText = "Hiện hướng dẫn VT-01";
        private static readonly Vector2[] CalloutDirections =
        {
            new(-1f, 0f), new(-0.71f, 0.71f), new(-0.71f, -0.71f), new(0f, 1f), new(1f, 0f), new(0.71f, 0.71f)
        };
        private const int MaxTracePoints = 2048;

        private readonly Queue<Vector2> trace = new();
        // Where the current trace began (3D, as the walker stood at ResetTrace), whether the 2048-point queue has ever dropped
        // its oldest point since, and a version bumped on every trace change so the full validation runs once per change.
        private Vector3 traceOrigin = new(float.NaN, float.NaN, float.NaN);
        private bool traceTruncated;
        private int traceVersion;
        private int validatedTraceVersion = -1;
        private bool validatedTraceOk;

        // Optional full-map retrace advice: one frozen copy of the real walked trace, taken on an accepted click. Never a
        // route, a target or progress; the native objective, GPS, wrist, minimap and route card do not read it.
        public enum ReturnTraceState { Hidden, NoStationTrace, Unavailable, Available, Active }
        internal const string ReturnTraceOnText = "Theo dấu về trạm";
        internal const string ReturnTraceOffText = "Tắt dấu về";
        internal const string ReturnTraceMissingText = "Chưa có dấu từ trạm";
        private const float ReturnTraceStationarySpeed = .15f;
        private const float ReturnTraceLatestReachMeters = 1f;
        // A sample is taken once the hiker is traceSampleDistance from the previous one, so a real walked step lands just past
        // it. Anything longer than one sample plus this slack (a teleport, a hitch) is treated as a gap: no retrace.
        private const float ReturnTraceGapSlackMeters = 1f;
        private const float ReturnTraceMinimumArrowSpacingMeters = 18f;
        private const int MaxReturnTraceArrows = 28;
        private static readonly Color ReturnTraceArrowColor = new(.99f, .99f, .91f, 1f);
        private Vector2[] frozenReturnTrace;
        private int frozenReturnTraceEpoch;
        private readonly List<Vector2> returnTraceArrowPoints = new(MaxReturnTraceArrows);
        private readonly List<Vector2> returnTraceArrowDirections = new(MaxReturnTraceArrows);
        public bool IsReturnTraceActive => frozenReturnTrace != null;
        public int ReturnTraceFrozenPointCount => frozenReturnTrace?.Length ?? 0;
        public int ReturnTraceArrowCount => returnTraceArrowPoints.Count;
        public bool TraceTruncated => traceTruncated;
        // Last repaint (Rect.zero when the row is not drawn), for layout checks only. Input uses TryGetFullMapLayout.
        public Rect FullMapReturnTraceRowRect { get; private set; }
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
        private Vector3? bridgeLandmark;
        private GUIContent bridgeLandmarkCaption;
        private readonly List<Vector3> waterPoints = new();
        private int creekBankWaterIndex = -1;
        private readonly List<Rect> waterMarkerRects = new();
        private readonly List<Vector2> waterAnchorScreen = new();
        private readonly List<bool> waterCallouts = new();
        // Display-only, this run only: never saved, both on at start, untouched by closing M. They never reach the minimap,
        // terrain water, bridges, path, trace, pins, checkpoints, VT-01, GPS, or the real F/E/S checks.
        private bool restLayerVisible = true;
        private bool waterLayerVisible = true;
        internal bool RestLayerVisible => restLayerVisible;
        internal bool WaterLayerVisible => waterLayerVisible;
        // The two layer rows exactly as the last repaint of the open map drew them (zero otherwise). A press counts only
        // where this and the freshly computed row agree; anything else on a row is swallowed, never re-routed.
        private Rect paintedRestLayerRow, paintedWaterLayerRow;
        // The fitted HUD scale and screen size that repaint drew those rows at; a press needs them unchanged too.
        private float paintedLayerScale;
        private int paintedLayerScreenWidth, paintedLayerScreenHeight;
        // VT-01 guide, session only: tracked for every new scene and every new job. It belongs to one actual job (its
        // instance id); a different job, a cancel, a reset or a report forgets it. Never saved; never touches the job.
        private bool surveyGuideHidden;
        private string surveyGuideMission;
        internal bool SurveyGuideTracked => !surveyGuideHidden;
        // The VT-01 row and the job/target/label it showed in the last repaint of the open map (zero/none otherwise).
        private Rect paintedSurveyGuideRow;
        private bool paintedSurveyGuideHidden;
        private string paintedSurveyGuideMission;
        private Vector3? paintedSurveyObjective;

        // Forget the painted layer rows (only these new caches; stock full-map geometry is left alone).
        private void ClearPaintedLayerRows()
        {
            paintedRestLayerRow = paintedWaterLayerRow = Rect.zero;
            paintedLayerScale = 0f;
            paintedLayerScreenWidth = paintedLayerScreenHeight = 0;
            paintedSurveyGuideRow = Rect.zero;
            paintedSurveyGuideHidden = false;
            paintedSurveyGuideMission = null;
            paintedSurveyObjective = null;
        }
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeRoute route;
        private Vector2 lastTracePoint;
        private bool swimTraceGap;
        private Texture2D reliefMap;
        private GUIStyle titleStyle;
        private GUIStyle miniNorthStyle;
        private GUIStyle miniFooterStyle;
        // Clock row text as drawn: miniFooterStyle with word wrap off, so the row can never break into a second line over
        // the pill edges. miniFooterStyle (wrap on, as stock) is kept only to ask the wrap layout whether a text stays on
        // one line.
        private GUIStyle clockRowStyle;
        // Reused for clock-row fit checks, which run only when the cached text is rebuilt (no per-frame allocation).
        private readonly GUIContent clockFitContent = new();
        private bool cachedClockRowClipped;
        private GUIStyle fullCloseStyle;
        private GUIStyle fullFooterStyle;
        private int cachedScaleKey;
        // Round minimap content clip (local canvas space), active only while the minimap contents are drawn.
        private bool clipActive;
        private Vector2 clipCenter;
        private float clipRadius;
        // Real world clock for the row under the minimap (null where the scene has none, e.g. MovementPrototype).
        private PrototypeWorldClock worldClock;
        // Optional (ValleyTrail only): current weather appended to the clock row. Null keeps the row clock-only.
        private PrototypeValleyWeather weather;
        private string cachedWeatherSuffix;
        private string cachedClockRowText;
        // Optional (ValleyTrail only, with weather): elevation source for the ambient air °C estimate on the clock row.
        // Display only (ValleyAirTemperature); nothing reads it back. int.MinValue = no temperature shown.
        private PrototypeGpsWatch gpsWatch;
        private int cachedAirCelsius = int.MinValue;
        private int cachedClockTextWidthKey = -1;
        private static readonly Color WetnessFill = new(.50f, .74f, .94f, 1f);
        private int cachedClockMinute = -1;
        private string cachedClockText;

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
        // Clock row under the round minimap (Rect.zero while hidden: full map open, no world clock, HUD suppressed).
        public Rect MinimapClockRowRect { get; private set; }

        // Canvas is the square bounding the round map (centre = Canvas.center, radius = Canvas.width / 2). Rail is the
        // zoom column left of the circle. Panel bounds both.
        public readonly struct MinimapLayout
        {
            public readonly Rect Panel, Canvas, ZoomIn, ZoomOut, View, Rail;
            public readonly float ButtonRadius;

            public MinimapLayout(Rect panel, Rect canvas, Rect zoomIn, Rect zoomOut, Rect view, Rect rail, float buttonRadius)
            {
                Panel = panel;
                Canvas = canvas;
                ZoomIn = zoomIn;
                ZoomOut = zoomOut;
                View = view;
                Rail = rail;
                ButtonRadius = buttonRadius;
            }

            public float Radius => Canvas.width * 0.5f;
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
                    PrototypeRoute.Trail returning = route.ReturnGuidanceTrail;
                    if (returning == PrototypeRoute.Trail.Gentle) return true;
                    if (returning == PrototypeRoute.Trail.Direct) return false;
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

        public string FullMapTitle => route != null && route.HasJunctionCheckpoint && route.ReachedDestination && !route.ReturnedToTrailhead
            ? (IsGentleRouteActive ? "Lối về · Thoải" : "Lối về · Dốc")
            : "Bản đồ địa hình";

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

        // Optional VT-01 pin on the full map only; never change the GPS/checkpoint route objective.
        public Vector3? SurveyObjectivePosition { get; private set; }
        private static readonly Color SurveyPinColor = new(.36f, .87f, .79f, 1f);

        public Rect FullMapSurveyLegendRect { get; private set; }

        // missionInstance names the actual job. A new target for the same job (sign → station) keeps the player's guide
        // choice; no target, or another job, starts tracked again.
        internal void SetSurveyObjective(Vector3? worldPoint, string missionInstance)
        {
            SurveyObjectivePosition = worldPoint;
            if (!worldPoint.HasValue || missionInstance != surveyGuideMission)
            {
                surveyGuideHidden = false;
                surveyGuideMission = worldPoint.HasValue ? missionInstance : null;
            }
        }

        // Personal map reference only: world XZ, not a reachable position, route objective or saved discovery.
        private const string PersonalPinHint = "Shift + nhấp · Đặt / bỏ ghim";
        private static readonly Color PersonalPinColor = new(.98f, .61f, .83f, 1f);
        internal Vector2? PersonalPinXZ { get; private set; }
        private bool PersonalPinAvailable => route != null && route.HasJunctionCheckpoint;
        private static float PersonalPinRadius => Mathf.Max(6f, Mathf.Round(9f * PrototypeHud.Scale));

        public void SetJunction(Vector3 worldPoint)
        {
            junctionPoint = worldPoint;
        }

        // Optional usable rest spot shown only on the full map (M), never on the minimap.
        public void SetRestSpot(Vector3 worldPoint)
        {
            restSpot = worldPoint;
        }

        // A landmark only: not a refill point, a route target or a normal HUD/minimap element.
        internal void SetBridgeLandmark(Vector3 worldPoint) => bridgeLandmark = worldPoint;

        // Optional usable water refill anchor (a point inside a real F refill zone), shown only on the full map.
        public void AddWaterPoint(Vector3 worldPoint)
        {
            waterPoints.Add(worldPoint);
        }

        internal void AddCreekBankWaterPoint(Vector3 groundPoint)
        {
            if (creekBankWaterIndex >= 0) return;
            creekBankWaterIndex = waterPoints.Count;
            AddWaterPoint(groundPoint);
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

        private void Start()
        {
            worldClock = GetComponent<PrototypeWorldClock>();
            weather = GetComponent<PrototypeValleyWeather>();
            gpsWatch = weather != null ? GetComponent<PrototypeGpsWatch>() : null;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            // Either direction: a reopen before the next repaint must never inherit rows painted for the earlier opening.
            ClearPaintedLayerRows();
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

        // Left click in GUI space (top-left origin). True when it landed on the visible round map or its zoom rail: the click
        // is used there and goes no further. Only the drawn (rounded) shape of an enabled button changes the zoom; a disabled
        // end, the gap or the map itself does nothing. The square corners outside the circle and the clock row pass through.
        // Lays out only when called, so idle frames cost nothing.
        public bool HandleMinimapClick(Vector2 point)
        {
            if (PrototypeHud.NormalHudSuppressed || !TryGetMinimapLayout(out MinimapLayout layout))
            {
                return false;
            }
            float r = layout.Radius;
            if ((point - layout.Canvas.center).sqrMagnitude > r * r && !layout.Rail.Contains(point))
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
                || !ComputeMinimapFrame(out Rect panel, out Rect canvas, out Rect zoomIn, out Rect zoomOut, out Rect rail, out float radius))
            {
                return false;
            }
            layout = new MinimapLayout(panel, canvas, zoomIn, zoomOut, ComputeMinimapView(canvas), rail, radius);
            return true;
        }

        // Round minimap in the upper-right corner: 208 px diameter and 32 px from the top and right edges at 1080p default
        // size, both following PrototypeHud.Scale. Adaptive: the diameter is also capped at 20% of the screen height (and
        // 16% of the width), so 720p gets 144 px and the right rail keeps room for its tallest stack (re-plan route card
        // with previous trips over the C panel); 1080p default stays exactly 208. Hidden below 96 px. The +/− rail sits just
        // left of the circle, centred on it, so it never covers map data.
        public static float MinimapEdgeInset => Mathf.Round(32f * PrototypeHud.Scale);
        public static float MinimapDiameter => Mathf.Min(Mathf.Round(208f * PrototypeHud.Scale),
            Mathf.Min(Mathf.Floor(PrototypeHud.ScreenHeight * .20f), Mathf.Floor(PrototypeHud.ScreenWidth * .16f)));

        private static bool ComputeMinimapFrame(out Rect panel, out Rect canvas, out Rect zoomIn, out Rect zoomOut, out Rect rail, out float radius)
        {
            panel = canvas = zoomIn = zoomOut = rail = Rect.zero;
            radius = 0f;
            float scale = PrototypeHud.Scale;
            float edge = MinimapEdgeInset;
            float diameter = MinimapDiameter;
            if (diameter < 96f)
            {
                return false;
            }
            canvas = new Rect(PrototypeHud.ScreenWidth - edge - diameter, edge, diameter, diameter);

            // + on top, − below, level pips between them, on a small backing panel centred on the circle's height.
            float button = Mathf.Max(20f, Mathf.Round(26f * scale));
            float pad = Mathf.Round(5f * scale);
            float gap = Mathf.Round(4f * scale);
            float group = button * 2f + gap * 2f + PipColumnHeight(scale);
            float railW = button + pad * 2f;
            float railH = group + pad * 2f;
            rail = new Rect(canvas.x - Mathf.Round(8f * scale) - railW, Mathf.Round(canvas.center.y - railH * .5f), railW, railH);
            zoomIn = new Rect(rail.x + pad, rail.y + pad, button, button);
            zoomOut = new Rect(zoomIn.x, zoomIn.y + group - button, button, button);
            panel = Rect.MinMaxRect(rail.xMin, canvas.yMin, canvas.xMax, Mathf.Max(canvas.yMax, rail.yMax));
            radius = Mathf.Round(5f * scale);
            return true;
        }

        // Clock row under the round minimap; it moves up into the corner when N hides the minimap, so the time stays
        // visible. Shows the real world clock; ValleyTrail appends its weather label and, when it fits, an ambient air °C
        // estimate (no altitude text).
        internal bool TryGetClockRow(out Rect row)
        {
            row = Rect.zero;
            if (IsOpen || worldClock == null || walker == null || route == null)
            {
                return false;
            }
            float scale = PrototypeHud.Scale;
            float edge = MinimapEdgeInset;
            float width = Mathf.Max(96f, MinimapDiameter);
            // Preserve the clock/sky/temperature line at PC sizes without resizing the minimap or the right rail.
            if (weather != null && gpsWatch != null)
                width = Mathf.Max(width, Mathf.Min(Mathf.Round(238f * scale), PrototypeHud.ScreenWidth - edge * 2f));
            float height = Mathf.Round(26f * scale);
            float top = TryGetMinimapLayout(out MinimapLayout layout) ? layout.Canvas.yMax + Mathf.Round(8f * scale) : edge;
            row = new Rect(PrototypeHud.ScreenWidth - edge - width, top, width, height);
            return true;
        }

        // Where the upper-right rail (route card, then G watch / H guide / journal that stack under it) begins: under the
        // minimap and clock row while they are shown, otherwise PrototypeHud.Margin as before (full map open, N off with no
        // world clock). Allocation-free; safe to call before this component's first repaint.
        public float RightRailTop
        {
            get
            {
                float bottom = 0f;
                if (TryGetClockRow(out Rect row))
                {
                    bottom = row.yMax;
                }
                else if (TryGetMinimapLayout(out MinimapLayout layout))
                {
                    bottom = layout.Panel.yMax;
                }
                return bottom > 0f ? Mathf.Round(bottom + PrototypeHud.PanelGap) : PrototypeHud.Margin;
            }
        }

        private static float PipSize(float scale) => Mathf.Max(4f, Mathf.Round(6f * scale));
        private static float PipColumnHeight(float scale) => PipSize(scale) * MinimapZoomLevelCount + Mathf.Round(4f * scale) * (MinimapZoomLevelCount - 1);

        // Strictly uniform-scale, square, north-up world window (zero geometry distortion). Level 0 is the original framing
        // (player plus a lean toward the next checkpoint); closer levels keep the player at the centre. Both clamp to mapBounds,
        // then stay within 0.28 view widths of the player so the player is always well inside the round map.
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
                // Same lean toward the next checkpoint as before (room for its pennant), but the offset from the player is
                // capped radially so the player stays well inside the round window instead of a square corner.
                Vector2 lean = new(
                    Mathf.Lerp(playerXZ.x, activeObj.Value.x, 0.30f) - playerXZ.x,
                    Mathf.Lerp(playerXZ.y, activeObj.Value.z, .50f) + viewH * .05f - playerXZ.y);
                lean = Vector2.ClampMagnitude(lean, viewW * .28f);
                targetX = playerXZ.x + lean.x;
                targetZ = playerXZ.y + lean.y;
            }

            float minCX = mapBounds.xMin + viewW * 0.5f;
            float maxCX = mapBounds.xMax - viewW * 0.5f;
            float minCZ = mapBounds.yMin + viewH * 0.5f;
            float maxCZ = mapBounds.yMax - viewH * 0.5f;
            float centerX = minCX <= maxCX ? Mathf.Clamp(targetX, minCX, maxCX) : mapBounds.center.x;
            float centerZ = minCZ <= maxCZ ? Mathf.Clamp(targetZ, minCZ, maxCZ) : mapBounds.center.y;
            // Round window: near a map edge or corner the clamp above would leave the player in a square corner outside the
            // circle. Pull the centre back so the player stays within 0.28 of the view width; the window may then extend past
            // the map, where DrawReliefDisc leaves the dark backing showing.
            Vector2 fromPlayer = Vector2.ClampMagnitude(new Vector2(centerX, centerZ) - playerXZ, viewW * .28f);
            centerX = playerXZ.x + fromPlayer.x;
            centerZ = playerXZ.y + fromPlayer.y;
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

        // Full map (M) geometry from current state only. OnGUI draws with it on Repaint and HandleReturnTraceClick hit-tests
        // with it, so a click never relies on a rectangle remembered from an earlier frame. Identical to the previous inline
        // layout when the retrace row is absent; the row adds 4 + 22 px (scaled) under the goal line only in its window.
        public readonly struct FullMapLayout
        {
            public readonly Rect Panel, Map, ReturnTraceRow, ReturnTraceButton;
            public readonly float Pad, HeaderH, Row;
            public readonly int LegendRows;
            public bool HasReturnTraceRow => ReturnTraceRow.width > 0f;

            public FullMapLayout(Rect panel, Rect map, Rect returnTraceRow, Rect returnTraceButton, float pad, float headerH,
                float row, int legendRows)
            {
                Panel = panel;
                Map = map;
                ReturnTraceRow = returnTraceRow;
                ReturnTraceButton = returnTraceButton;
                Pad = pad;
                HeaderH = headerH;
                Row = row;
                LegendRows = legendRows;
            }
        }

        public bool TryGetFullMapLayout(out FullMapLayout layout)
        {
            layout = default;
            if (!IsOpen || walker == null || route == null || PrototypeHud.NormalHudSuppressed) return false;
            float scale = PrototypeHud.Scale;
            float gutter = PrototypeHud.Margin;
            float aspect = mapBounds.height / Mathf.Max(1f, mapBounds.width);
            float pad = Mathf.Round(10f * scale);
            float headerH = Mathf.Round(28f * scale);
            int legendRows = (restSpot.HasValue ? 1 : 0) + (waterPoints.Count > 0 ? 1 : 0)
                + (SurveyObjectivePosition.HasValue ? 1 : 0) + (PersonalPinAvailable ? 1 : 0);
            bool retraceRow = CurrentReturnTraceState != ReturnTraceState.Hidden;
            float retraceGap = Mathf.Round(4f * scale);
            float retraceH = Mathf.Round(22f * scale);
            float footerH = Mathf.Round((44f + 20f * legendRows) * scale) + (retraceRow ? retraceGap + retraceH : 0f);
            float maxHeight = PrototypeHud.DockTop - gutter * 2f - headerH - footerH - pad * 2f;
            float compassLeft = (Screen.width - PrototypeHud.CompassWidth) * 0.5f;
            float maxWidth = Mathf.Min(
                Screen.width - PrototypeHud.RightRailWidth - gutter * 3f - pad * 2f,
                compassLeft - gutter * 2f - pad * 2f);
            float width = Mathf.Min(Mathf.Round(420f * scale), maxWidth, maxHeight / Mathf.Max(0.25f, aspect));
            if (width < 140f) return false;
            width = Mathf.Floor(width);
            float height = Mathf.Floor(width * aspect);
            float panelWidth = Mathf.Max(220f, width + pad * 2f);
            float panelHeight = headerH + height + footerH + pad * 2f;
            Rect panel = new(gutter, gutter, panelWidth, panelHeight);
            Rect map = new(panel.x + (panelWidth - width) * 0.5f, panel.y + pad + headerH, width, height);
            float row = Mathf.Round(20f * scale);
            Rect retrace = Rect.zero, button = Rect.zero;
            if (retraceRow)
            {
                // Under the goal line, which sits one row below the last legend row.
                float goalTop = map.yMax + Mathf.Round(6f * scale) + row * (legendRows + 1);
                retrace = new Rect(panel.x + pad, goalTop + row + retraceGap, panelWidth - pad * 2f, retraceH);
                button = new Rect(retrace.x, retrace.y, Mathf.Min(retrace.width, Mathf.Round(168f * scale)), retraceH);
            }
            layout = new FullMapLayout(panel, map, retrace, button, pad, headerH, row, legendRows);
            return true;
        }

        // The toggleable legend rows, recomputed from the same layout and arithmetic OnGUI draws them with. Nothing
        // is remembered between frames: a closed map, resize, HUD scale or footer change can never hit an old rectangle.
        private static void GetLayerLegendRows(in FullMapLayout layout, bool hasRest, bool hasWater, bool hasSurvey,
            out Rect restRow, out Rect waterRow, out Rect surveyRow)
        {
            float scale = PrototypeHud.Scale;
            float y = layout.Map.yMax + Mathf.Round(6f * scale) + layout.Row;
            float width = layout.Panel.width - layout.Pad * 2f;
            float height = Mathf.Round(18f * scale);
            restRow = waterRow = surveyRow = Rect.zero;
            if (hasRest)
            {
                restRow = new Rect(layout.Panel.x + layout.Pad, y, width, height);
                y += layout.Row;
            }
            if (hasWater)
            {
                waterRow = new Rect(layout.Panel.x + layout.Pad, y, width, height);
                y += layout.Row;
            }
            if (hasSurvey) surveyRow = new Rect(layout.Panel.x + layout.Pad, y, width, height);
        }

        // Plain left click on a legend row of the open M map flips that display layer, at any station (it runs before any
        // retrace-window test). A press on a row drawn by the last repaint, or on where a row is now, flips it only when
        // both agree exactly at the scale and screen size that repaint drew with; otherwise (close/reopen, resize, HUD
        // scale, footer change since that repaint) it is swallowed with no
        // effect, so a stale press is never routed as a retrace, guide or hotbar click. True when the press was used.
        // The VT-01 guide row works the same way and also needs the same job, target and label as that repaint.
        private bool HandleLayerLegendClick(Vector2 point)
        {
            if (!TryGetFullMapLayout(out FullMapLayout layout)) return false;
            GetLayerLegendRows(layout, restSpot.HasValue, waterPoints.Count > 0, SurveyObjectivePosition.HasValue,
                out Rect restRow, out Rect waterRow, out Rect surveyRow);
            bool onRest = (restRow.width > 0f && restRow.Contains(point))
                || (paintedRestLayerRow.width > 0f && paintedRestLayerRow.Contains(point));
            bool onWater = (waterRow.width > 0f && waterRow.Contains(point))
                || (paintedWaterLayerRow.width > 0f && paintedWaterLayerRow.Contains(point));
            bool onSurvey = (surveyRow.width > 0f && surveyRow.Contains(point))
                || (paintedSurveyGuideRow.width > 0f && paintedSurveyGuideRow.Contains(point));
            if (!onRest && !onWater && !onSurvey) return false;
            bool samePaint = paintedLayerScale > 0f && paintedLayerScale == PrototypeHud.Scale
                && paintedLayerScreenWidth == Screen.width && paintedLayerScreenHeight == Screen.height;
            bool restFresh = samePaint && restRow.width > 0f && restRow == paintedRestLayerRow && restRow.Contains(point);
            bool waterFresh = samePaint && waterRow.width > 0f && waterRow == paintedWaterLayerRow && waterRow.Contains(point);
            bool surveyFresh = samePaint && surveyRow.width > 0f && surveyRow == paintedSurveyGuideRow && surveyRow.Contains(point)
                && paintedSurveyGuideHidden == surveyGuideHidden && paintedSurveyGuideMission == surveyGuideMission
                && paintedSurveyObjective == SurveyObjectivePosition;
            if (restFresh && !onWater && !onSurvey) restLayerVisible = !restLayerVisible;
            else if (waterFresh && !onRest && !onSurvey) waterLayerVisible = !waterLayerVisible;
            else if (surveyFresh && !onRest && !onWater) surveyGuideHidden = !surveyGuideHidden;
            return true;
        }

        // Shown on the full map only between a native fork credit (1/3) and the lookout. Missing, truncated or gapped trace,
        // or a trace not begun inside the real station box (F9 restores from the saved point), never offers a retrace.
        public ReturnTraceState CurrentReturnTraceState
        {
            get
            {
                if (walker == null || route == null || !route.InReturnTraceWindow) return ReturnTraceState.Hidden;
                if (frozenReturnTrace != null) return ReturnTraceState.Active;
                Vector3 position = walker.transform.position;
                if (!StationTraceValid() || !LatestTraceNear(position)) return ReturnTraceState.NoStationTrace;
                float speed = walker.CurrentSpeed;
                if (route.IsInsideRealTrailhead(position) || !walker.IsGrounded || walker.IsWetRockSkidding
                    || !(speed >= 0f && speed <= ReturnTraceStationarySpeed))
                    return ReturnTraceState.Unavailable;
                return ReturnTraceState.Available;
            }
        }

        // Click in GUI space (top-left origin) on the live full map's retrace button. Off always drops the frozen copy; on
        // freezes exactly one copy, only when Available. True only when the click did one of these.
        // This is Controls' one plain-left-click entry into the open M map (already guarded against modifiers, other
        // buttons, held movement, same-frame key edges and other overlays), so it also serves the legend layer rows,
        // which sit above the goal line and never overlap the retrace row below it.
        internal bool HandleReturnTraceClick(Vector2 point)
        {
            if (HandleLayerLegendClick(point)) return true;
            if (!TryGetFullMapLayout(out FullMapLayout layout) || !layout.HasReturnTraceRow
                || !layout.ReturnTraceButton.Contains(point)) return false;
            ReturnTraceState state = CurrentReturnTraceState;
            if (state == ReturnTraceState.Active)
            {
                ClearReturnTrace();
                return true;
            }
            if (state != ReturnTraceState.Available) return false;
            frozenReturnTrace = trace.ToArray();
            frozenReturnTraceEpoch = route.ProgressEpoch;
            BuildReturnTraceArrows();
            return true;
        }

        // Controls has already claimed Shift + left click. Recompute the very same rect drawn by OnGUI;
        // a closed map, relayout, title, footer or letterbox never hits a saved GUI rectangle.
        internal bool HandlePersonalPinClick(Vector2 point)
        {
            if (!PersonalPinAvailable || !TryGetFullMapLayout(out FullMapLayout layout)
                || !TryUnprojectMapPoint(point, layout.Map, mapBounds, out Vector2 worldPoint)) return false;

            float radius = PersonalPinRadius;
            bool hitsPin = PersonalPinXZ is Vector2 pinned
                && PersonalPinOutlineRect(Project(pinned, layout.Map, mapBounds), radius).Contains(point);
            PersonalPinXZ = hitsPin ? null : worldPoint;
            return true;
        }

        private void ClearReturnTrace()
        {
            frozenReturnTrace = null;
            returnTraceArrowPoints.Clear();
            returnTraceArrowDirections.Clear();
        }

        private bool ReturnTraceDrawable => frozenReturnTrace != null && route != null && walker != null
            && route.InReturnTraceWindow && frozenReturnTraceEpoch == route.ProgressEpoch
            && !route.IsInsideRealTrailhead(walker.transform.position);

        private bool StationTraceValid()
        {
            if (validatedTraceVersion != traceVersion)
            {
                validatedTraceVersion = traceVersion;
                validatedTraceOk = ValidateStationTrace();
            }
            return validatedTraceOk;
        }

        // Whole chronological trace, fail closed: never truncated, begun inside the exact station box, every point finite and
        // inside the map, and no step between consecutive samples longer than one sample plus slack.
        private bool ValidateStationTrace()
        {
            if (traceTruncated || trace.Count < 2 || route == null || !IsFinite(traceOrigin)
                || !route.IsInsideRealTrailhead(traceOrigin)) return false;
            if ((trace.Peek() - ToGroundPoint(traceOrigin)).sqrMagnitude > 1e-6f) return false;
            float maxGap = traceSampleDistance + ReturnTraceGapSlackMeters;
            float maxGapSqr = maxGap * maxGap;
            bool first = true;
            Vector2 previous = default;
            foreach (Vector2 point in trace)
            {
                if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !mapBounds.Contains(point)) return false;
                if (!first && (point - previous).sqrMagnitude > maxGapSqr) return false;
                previous = point;
                first = false;
            }
            return true;
        }

        private bool LatestTraceNear(Vector3 position)
        {
            Vector2 current = ToGroundPoint(position);
            return float.IsFinite(current.x) && float.IsFinite(current.y)
                && (current - lastTracePoint).sqrMagnitude <= ReturnTraceLatestReachMeters * ReturnTraceLatestReachMeters;
        }

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        // Chevrons along the frozen trace from the latest point back toward its station start, by walked arc length. Each
        // points from a later sample to the earlier one, so they only ever follow segments the hiker actually walked.
        private void BuildReturnTraceArrows()
        {
            returnTraceArrowPoints.Clear();
            returnTraceArrowDirections.Clear();
            float total = 0f;
            for (int i = 1; i < frozenReturnTrace.Length; i++)
                total += Vector2.Distance(frozenReturnTrace[i - 1], frozenReturnTrace[i]);
            // Keep chevrons sparse on a narrow map and distribute them over the entire frozen walk.
            float spacing = Mathf.Max(ReturnTraceMinimumArrowSpacingMeters, total / (MaxReturnTraceArrows - 1));
            float next = Mathf.Min(spacing * .5f, total * .5f);
            float walked = 0f;
            for (int i = frozenReturnTrace.Length - 1; i > 0 && returnTraceArrowPoints.Count < MaxReturnTraceArrows; i--)
            {
                Vector2 later = frozenReturnTrace[i];
                Vector2 earlier = frozenReturnTrace[i - 1];
                float segment = Vector2.Distance(later, earlier);
                if (segment < 1e-4f) continue;
                Vector2 direction = (earlier - later) / segment;
                while (next <= walked + segment && returnTraceArrowPoints.Count < MaxReturnTraceArrows)
                {
                    returnTraceArrowPoints.Add(Vector2.Lerp(later, earlier, (next - walked) / segment));
                    returnTraceArrowDirections.Add(direction);
                    next += spacing;
                }
                walked += segment;
            }
        }

        private void DrawReturnTrace(Rect map)
        {
            if (!ReturnTraceDrawable || frozenReturnTrace.Length < 2) return;
            Vector2 previous = Project(frozenReturnTrace[0], map, mapBounds);
            for (int i = 1; i < frozenReturnTrace.Length; i++)
            {
                Vector2 next = Project(frozenReturnTrace[i], map, mapBounds);
                PrototypeHud.DrawLine(previous, next, 1.8f, WalkedTrail);
                previous = next;
            }
            float size = Mathf.Max(4f, Mathf.Round(6f * PrototypeHud.Scale));
            for (int i = 0; i < returnTraceArrowPoints.Count; i++)
            {
                Vector2 at = Project(returnTraceArrowPoints[i], map, mapBounds);
                Vector2 ahead = Project(returnTraceArrowPoints[i] + returnTraceArrowDirections[i], map, mapBounds) - at;
                if (ahead.sqrMagnitude < 1e-6f) continue;
                ahead.Normalize();
                Vector2 side = new(-ahead.y, ahead.x);
                Vector2 tip = at + ahead * (size * .5f);
                Vector2 left = tip - ahead * size + side * (size * .6f);
                Vector2 right = tip - ahead * size - side * (size * .6f);
                PrototypeHud.DrawLine(left, tip, 3f, TrailShadow);
                PrototypeHud.DrawLine(right, tip, 3f, TrailShadow);
                PrototypeHud.DrawLine(left, tip, 1.6f, ReturnTraceArrowColor);
                PrototypeHud.DrawLine(right, tip, 1.6f, ReturnTraceArrowColor);
            }
        }

        private void LateUpdate()
        {
            if (walker == null)
            {
                return;
            }

            // Retrace advice ends on Reset or restore (epoch), at 2/3 or any other end of the window, and on arrival in the
            // exact station box.
            if (frozenReturnTrace != null && (route == null || frozenReturnTraceEpoch != route.ProgressEpoch
                || !route.InReturnTraceWindow || route.IsInsideRealTrailhead(walker.transform.position)))
            {
                ClearReturnTrace();
            }

            if (walker.IsSurfaceSwimMotorFrame)
            {
                if (!swimTraceGap)
                {
                    swimTraceGap = true;
                    trace.Clear();
                    traceOrigin = new Vector3(float.NaN, float.NaN, float.NaN);
                    traceVersion++;
                    ClearReturnTrace();
                }
                return;
            }

            Vector2 current = ToGroundPoint(walker.transform.position);
            if (swimTraceGap)
            {
                // First actual ground segment after water can draw locally, but it never claims a station origin.
                if (!walker.IsGrounded) return;
                swimTraceGap = false;
            }
            else if ((current - lastTracePoint).sqrMagnitude < traceSampleDistance * traceSampleDistance)
            {
                return;
            }

            lastTracePoint = current;
            trace.Enqueue(current);
            traceVersion++;
            if (trace.Count > MaxTracePoints)
            {
                trace.Dequeue();
                traceTruncated = true;
            }
        }

        private void OnGUI()
        {
            // Every genuine repaint first forgets the painted layer rows, even when it returns early below (suppressed HUD,
            // missing walker or route); only a repaint that actually draws the open map records them again.
            if (Event.current.type == EventType.Repaint) ClearPaintedLayerRows();
            if (Event.current.type != EventType.Repaint || walker == null || route == null || PrototypeHud.NormalHudSuppressed)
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
            FullMapSurveyLegendRect = Rect.zero;
            waterMarkerRects.Clear();
            waterAnchorScreen.Clear();
            waterCallouts.Clear();
            FullMapReturnTraceRowRect = Rect.zero;
            if (!IsOpen)
            {
                FullMapPanelRect = Rect.zero;
                DrawMinimap();
                DrawClockRow();
                return;
            }

            IsMinimapVisible = false;
            MinimapClockRowRect = Rect.zero;
            MinimapPanelRect = Rect.zero;
            MinimapCanvasRect = Rect.zero;
            MinimapZoomInRect = MinimapZoomOutRect = Rect.zero;
            MinimapObjectiveScreenPos = null;
            EnsureMinimapStyles();

            float scale = PrototypeHud.Scale;
            if (!TryGetFullMapLayout(out FullMapLayout layout))
            {
                FullMapPanelRect = Rect.zero;
                return;
            }
            float pad = layout.Pad;
            float headerH = layout.HeaderH;
            Rect panel = layout.Panel;
            float panelWidth = panel.width;
            float width = layout.Map.width;
            float height = layout.Map.height;
            FullMapPanelRect = panel;
            GetLayerLegendRows(layout, restSpot.HasValue, waterPoints.Count > 0, SurveyObjectivePosition.HasValue,
                out paintedRestLayerRow, out paintedWaterLayerRow, out paintedSurveyGuideRow);
            paintedSurveyGuideHidden = surveyGuideHidden;
            paintedSurveyGuideMission = surveyGuideMission;
            paintedSurveyObjective = SurveyObjectivePosition;
            paintedLayerScale = scale;
            paintedLayerScreenWidth = Screen.width;
            paintedLayerScreenHeight = Screen.height;

            int previousDepth = GUI.depth;
            GUI.depth = -10;
            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.Background, PrototypeHud.WarmBorderStrong);

            Rect hdrRect = new(panel.x + pad, panel.y + pad, panelWidth - pad * 2f - 84f, headerH);
            Rect closeRect = new(panel.xMax - pad - 84f, panel.y + pad, 84f, headerH);
            PrototypeHud.DrawShadowLabel(hdrRect, FullMapTitle, titleStyle);
            GUI.Label(closeRect, "[M] Đóng", fullCloseStyle);

            Rect map = layout.Map;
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
                string restText = restLayerVisible ? RestLayerOnText : RestLayerOffText;
                GUI.Label(legend, restText, fullFooterStyle);
                FullMapRestLegendRect = new Rect(panel.x + pad, legend.y, legend.xMax - panel.x - pad, legend.height);
                clipped = PrototypeHud.IsTextClipped(restText, fullFooterStyle, legend.width);
                footer += row;
            }
            if (waterPoints.Count > 0)
            {
                float icon = Mathf.Round(14f * scale);
                DrawWaterDrop(new Vector2(panel.x + pad + icon * 0.5f, footer + row + Mathf.Round(2f * scale) + icon * 0.62f), icon);
                Rect legend = new(panel.x + pad + icon + Mathf.Round(5f * scale), footer + row, panelWidth - pad * 2f - icon - Mathf.Round(5f * scale), Mathf.Round(18f * scale));
                string waterText = waterLayerVisible ? WaterLayerOnText : WaterLayerOffText;
                GUI.Label(legend, waterText, fullFooterStyle);
                FullMapWaterLegendRect = new Rect(panel.x + pad, legend.y, legend.xMax - panel.x - pad, legend.height);
                clipped |= PrototypeHud.IsTextClipped(waterText, fullFooterStyle, legend.width);
                footer += row;
            }
            if (SurveyObjectivePosition.HasValue)
            {
                float size = Mathf.Round(12f * scale);
                float cx = panel.x + pad + size * .5f;
                float cy = footer + row + Mathf.Round(9f * scale);
                PrototypeHud.DrawDiamond(new Vector2(cx, cy), size * .72f, SurveyPinColor);
                Rect legend = new(panel.x + pad + size + Mathf.Round(5f * scale), footer + row,
                    panelWidth - pad * 2f - size - Mathf.Round(5f * scale), Mathf.Round(18f * scale));
                string text = surveyGuideHidden ? SurveyGuideShowText : SurveyGuideHideText;
                GUI.Label(legend, text, fullFooterStyle);
                FullMapSurveyLegendRect = new Rect(panel.x + pad, legend.y, legend.xMax - panel.x - pad, legend.height);
                clipped |= PrototypeHud.IsTextClipped(text, fullFooterStyle, legend.width);
                footer += row;
            }
            if (PersonalPinAvailable)
            {
                float size = Mathf.Min(7f, PersonalPinRadius);
                DrawPersonalPinOutline(new Vector2(panel.x + pad + size,
                    footer + row + Mathf.Round(9f * scale)), size);
                float indent = 2f * size + Mathf.Round(5f * scale);
                Rect hint = new(panel.x + pad + indent, footer + row, panelWidth - pad * 2f - indent, Mathf.Round(18f * scale));
                GUI.Label(hint, PersonalPinHint, fullFooterStyle);
                clipped |= PrototypeHud.IsTextClipped(PersonalPinHint, fullFooterStyle, hint.width);
                footer += row;
            }
            string goal = route.HasJunctionCheckpoint
                ? $"Mốc {route.CompletedCheckpoints}/{route.TotalCheckpoints} · {route.CurrentObjective}"
                : (route.ReturnedToTrailhead ? "Đã về trạm" : route.ReachedDestination ? "Về trạm nghỉ" : "Đến đài ngắm cảnh");
            GUI.Label(new Rect(panel.x + pad, footer + row, panelWidth - pad * 2f, Mathf.Round(20f * scale)), goal, fullFooterStyle);
            clipped |= PrototypeHud.IsTextClipped(goal, fullFooterStyle, panelWidth - pad * 2f);
            if (layout.HasReturnTraceRow)
            {
                clipped |= DrawReturnTraceRow(layout, scale);
            }
            LastFullMapTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        private bool DrawReturnTraceRow(FullMapLayout layout, float scale)
        {
            FullMapReturnTraceRowRect = layout.ReturnTraceRow;
            ReturnTraceState state = CurrentReturnTraceState;
            if (state == ReturnTraceState.Hidden) return false;
            if (state == ReturnTraceState.NoStationTrace)
            {
                Color normal = fullFooterStyle.normal.textColor;
                fullFooterStyle.normal.textColor = PrototypeHud.CreamMuted;
                GUI.Label(layout.ReturnTraceRow, ReturnTraceMissingText, fullFooterStyle);
                fullFooterStyle.normal.textColor = normal;
                return PrototypeHud.IsTextClipped(ReturnTraceMissingText, fullFooterStyle, layout.ReturnTraceRow.width);
            }
            bool enabled = state != ReturnTraceState.Unavailable;
            Rect button = layout.ReturnTraceButton;
            float radius = Mathf.Round(5f * scale);
            if (enabled) PrototypeHud.DrawRoundedPanel(button, PrototypeHud.ActionFill, PrototypeHud.WarmBorder, radius, 1f);
            else PrototypeHud.DrawRoundedPanel(button, PrototypeHud.ActionDisabledFill, PrototypeHud.ActionDisabledBorder, radius, 1f);
            string text = state == ReturnTraceState.Active ? ReturnTraceOffText : ReturnTraceOnText;
            TextAnchor anchor = fullFooterStyle.alignment;
            Color color = fullFooterStyle.normal.textColor;
            fullFooterStyle.alignment = TextAnchor.MiddleCenter;
            fullFooterStyle.normal.textColor = enabled ? PrototypeHud.Cream : PrototypeHud.CreamMuted;
            GUI.Label(button, text, fullFooterStyle);
            bool clipped = PrototypeHud.IsTextClipped(text, fullFooterStyle, button.width - Mathf.Round(8f * scale));
            fullFooterStyle.alignment = anchor;
            fullFooterStyle.normal.textColor = color;
            return clipped;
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
            Rect viewBounds = layout.View;
            MinimapViewBounds = viewBounds;
            MinimapScaleUniformityError = Mathf.Abs((canvas.width / viewBounds.width) - (canvas.height / viewBounds.height));

            IsMinimapVisible = true;
            MinimapPanelRect = panel;
            MinimapCanvasRect = canvas;

            int previousDepth = GUI.depth;
            GUI.depth = -5;

            float radius = layout.Radius;
            float rim = Mathf.Max(3f, Mathf.Round(3f * scale));
            // Dark halo just outside the circle, then the relief, content, and the rim on top (the rim also hides the
            // stepped edge of the relief strips).
            Rect halo = new(canvas.x - 2f, canvas.y - 2f, canvas.width + 4f, canvas.height + 4f);
            PrototypeHud.DrawRoundedRect(halo, PrototypeHud.BackgroundDeep, radius + 2f);
            DrawReliefDisc(canvas, viewBounds);

            clipActive = true;
            clipCenter = new Vector2(radius, radius);
            clipRadius = radius - rim;
            GUI.BeginGroup(canvas);
            Rect localMap = new(0f, 0f, canvas.width, canvas.height);
            DrawMinimapContents(localMap, canvas.position, viewBounds);
            GUI.EndGroup();
            clipActive = false;

            PrototypeHud.DrawRoundedBorder(canvas, PrototypeHud.BackgroundDeep, radius, rim);
            PrototypeHud.DrawRoundedBorder(canvas, PrototypeHud.WarmBorderStrong, radius, 1.4f);

            DrawMinimapZoomRail(layout);
            GUI.depth = previousDepth;
        }

        // The cached relief texture drawn as a disc: horizontal 2 px strips, each as wide as the circle's chord at the strip
        // edge farther from the centre (then cut to the map bounds), so nothing lands outside the circle. The uncovered sliver (under ~2.1 px, at the
        // edge) sits beneath the rim. Sub-UV per strip, no allocation.
        private void DrawReliefDisc(Rect canvas, Rect view)
        {
            const float strip = 2f;
            float r = canvas.width * 0.5f;
            float size = canvas.height;
            for (float top = 0f; top < size; top += strip)
            {
                float bottom = Mathf.Min(size, top + strip);
                float far = Mathf.Max(Mathf.Abs(top - r), Mathf.Abs(bottom - r));
                float halfSq = r * r - far * far;
                if (halfSq <= 0f)
                {
                    continue;
                }
                float half = Mathf.Sqrt(halfSq);
                float left = r - half;
                // World span of this strip, cut to the map (outside it the dark backing shows instead of stretched edge texels).
                float wx0 = Mathf.Max(mapBounds.xMin, view.xMin + left / canvas.width * view.width);
                float wx1 = Mathf.Min(mapBounds.xMax, view.xMin + (left + half * 2f) / canvas.width * view.width);
                float zTop = Mathf.Min(mapBounds.yMax, view.yMax - top / size * view.height);
                float zBottom = Mathf.Max(mapBounds.yMin, view.yMax - bottom / size * view.height);
                if (wx1 <= wx0 || zTop <= zBottom)
                {
                    continue;
                }
                Rect uv = new(
                    (wx0 - mapBounds.xMin) / mapBounds.width,
                    (zBottom - mapBounds.yMin) / mapBounds.height,
                    (wx1 - wx0) / mapBounds.width,
                    (zTop - zBottom) / mapBounds.height);
                Rect dst = new(
                    canvas.x + (wx0 - view.xMin) / view.width * canvas.width,
                    canvas.y + (view.yMax - zTop) / view.height * size,
                    (wx1 - wx0) / view.width * canvas.width,
                    (zTop - zBottom) / view.height * size);
                GUI.DrawTextureWithTexCoords(dst, reliefMap, uv, false);
            }
        }

        // DrawShadowLabel draws a copy 1 px to the right, so a fitting line needs that pixel too.
        internal const float ClockRowShadowOffset = 1f;

        // Same-line fit for the clock row. Raw CalcSize alone can accept a text that the label then wraps: it measures one
        // unwrapped line (word wrap is ignored), the shared IsTextClipped allows 1.5 px over, and Unity 6's IMGUI wrap
        // layout can break a line whose CalcSize width is inside the rect (native 1080p: "07:02 · Không mưa · 11°C" ≈ 190
        // of 196 px, still wrapped). So a text fits only when its CalcSize width plus the shadow pixel is inside the
        // width AND the wrap layout at that width still gives a single line.
        internal static bool ClockRowLineFits(float calcWidth, float wrappedHeight, float singleLineHeight, float textWidth)
            => calcWidth + ClockRowShadowOffset <= textWidth && wrappedHeight <= singleLineHeight + .5f;

        // Measures with the real styles; called only while the cached text is rebuilt.
        private bool ClockRowTextFits(string text, float textWidth)
        {
            clockFitContent.text = text;
            float calcWidth = clockRowStyle.CalcSize(clockFitContent).x;
            float singleLine = clockRowStyle.CalcHeight(clockFitContent, 100000f);
            float wrapped = miniFooterStyle.CalcHeight(clockFitContent, textWidth - ClockRowShadowOffset);
            clockFitContent.text = null;
            return ClockRowLineFits(calcWidth, wrapped, singleLine, textWidth);
        }

        // Real world-clock time under the minimap, with a small drawn clock face whose hands follow the same time.
        // The text is rebuilt only when the world minute, weather phase, rounded air °C or text fit (width, font size) changes.
        private void DrawClockRow()
        {
            MinimapClockRowRect = Rect.zero;
            if (!TryGetClockRow(out Rect row))
            {
                return;
            }
            EnsureMinimapStyles();
            float scale = PrototypeHud.Scale;
            float face = Mathf.Round(15f * scale);
            float padX = Mathf.Round(10f * scale);
            float textLeft = row.x + padX + face + Mathf.Round(7f * scale);
            float textWidth = row.xMax - padX - textLeft;
            int minute = worldClock.Clock.MinuteOfDay;
            string suffix = weather != null ? weather.RowSuffix : null;
            int airCelsius = int.MinValue;
            if (suffix != null && gpsWatch != null
                && ValleyAirTemperature.TryGetDisplayCelsius(minute, gpsWatch.SampleRelativeElevationMeters(), out int whole))
            {
                airCelsius = whole;
            }
            // Width and font size together: a HUD size or resolution change re-checks which °C form fits.
            int widthKey = Mathf.RoundToInt(textWidth) * 256 + clockRowStyle.fontSize;
            if (minute != cachedClockMinute || cachedClockText == null || !ReferenceEquals(suffix, cachedWeatherSuffix)
                || airCelsius != cachedAirCelsius || widthKey != cachedClockTextWidthKey)
            {
                cachedClockMinute = minute;
                cachedClockText = WorldClock.FormatHhMm(minute);
                cachedWeatherSuffix = suffix;
                cachedAirCelsius = airCelsius;
                cachedClockTextWidthKey = widthKey;
                cachedClockRowText = suffix == null ? cachedClockText : cachedClockText + suffix;
                if (airCelsius != int.MinValue)
                {
                    // Weather text always stays; the °C is added only in a form that fits the existing row width.
                    string temperature = airCelsius.ToString(System.Globalization.CultureInfo.InvariantCulture) + "°C";
                    string full = cachedClockRowText + " · " + temperature;
                    string compact = cachedClockRowText + " " + temperature;
                    if (ClockRowTextFits(full, textWidth)) cachedClockRowText = full;
                    else if (ClockRowTextFits(compact, textWidth)) cachedClockRowText = compact;
                }
                // Clock and weather always stay; if even they do not fit, the row stays one line and reports it.
                cachedClockRowClipped = !ClockRowTextFits(cachedClockRowText, textWidth);
            }
            MinimapClockRowRect = row;

            int previousDepth = GUI.depth;
            GUI.depth = -5;
            PrototypeHud.DrawRoundedPanel(row, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorderStrong, row.height * .5f, 1.2f);

            Rect faceRect = new(row.x + padX, Mathf.Round(row.center.y - face * .5f), face, face);
            Vector2 c = faceRect.center;
            PrototypeHud.DrawRoundedBorder(faceRect, PrototypeHud.Cream, face * .5f, 1.4f);
            float hourAngle = (minute % 720) / 720f * Mathf.PI * 2f;
            float minuteAngle = (minute % 60) / 60f * Mathf.PI * 2f;
            PrototypeHud.DrawLine(c, c + new Vector2(Mathf.Sin(hourAngle), -Mathf.Cos(hourAngle)) * face * .24f, 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(c, c + new Vector2(Mathf.Sin(minuteAngle), -Mathf.Cos(minuteAngle)) * face * .36f, 1.3f, PrototypeHud.Accent);

            Rect textRect = new(textLeft, row.y, textWidth, row.height);
            PrototypeHud.DrawShadowLabel(textRect, cachedClockRowText, clockRowStyle);
            // Outer-layer wetness (ValleyTrail weather): a thin fill along the bottom of the pill, only while wet.
            float wet = weather != null ? weather.OuterWetnessForDisplay : 0f;
            if (wet > 0f)
            {
                float barH = Mathf.Max(2f, Mathf.Round(2f * scale));
                Rect track = new(textLeft, row.yMax - barH - Mathf.Round(3f * scale), row.xMax - padX - textLeft, barH);
                PrototypeHud.DrawRoundedRect(track, PrototypeHud.Divider, barH * .5f);
                PrototypeHud.DrawRoundedRect(new Rect(track.x, track.y, Mathf.Max(barH, track.width * Mathf.Clamp01(wet)), barH),
                    WetnessFill, barH * .5f);
            }
            LastMinimapTextClipped = cachedClockRowClipped;
            GUI.depth = previousDepth;
        }

        // Lines inside the round minimap are cut to the circle (less half their width, so a thick line's sides stay inside);
        // elsewhere this is PrototypeHud.DrawLine.
        private void ClippedLine(Vector2 a, Vector2 b, float width, Color color)
        {
            if (clipActive && !ClipSegmentToCircle(ref a, ref b, clipCenter, clipRadius - width * .5f))
            {
                return;
            }
            PrototypeHud.DrawLine(a, b, width, color);
        }

        // Cuts segment a-b to the part inside the circle; false when no part is inside.
        internal static bool ClipSegmentToCircle(ref Vector2 a, ref Vector2 b, Vector2 center, float radius)
        {
            if (radius <= 0f)
            {
                return false;
            }
            Vector2 d = b - a;
            Vector2 f = a - center;
            float qa = Vector2.Dot(d, d);
            float qc = Vector2.Dot(f, f) - radius * radius;
            if (qa < 1e-6f)
            {
                return qc <= 0f;
            }
            float qb = 2f * Vector2.Dot(f, d);
            float disc = qb * qb - 4f * qa * qc;
            if (disc < 0f)
            {
                return false;
            }
            float sq = Mathf.Sqrt(disc);
            float t0 = Mathf.Max(0f, (-qb - sq) / (2f * qa));
            float t1 = Mathf.Min(1f, (-qb + sq) / (2f * qa));
            if (t0 >= t1)
            {
                return false;
            }
            Vector2 start = a;
            a = start + d * t0;
            b = start + d * t1;
            return true;
        }

        // True when a disc drawn by PrototypeHud.DrawDisc at p with this diameter is fully inside the minimap clip (its
        // texture's visible radius is 0.44 of the diameter). Always true outside the minimap.
        private bool DiscInsideClip(Vector2 p, float diameter)
        {
            if (!clipActive)
            {
                return true;
            }
            float limit = clipRadius - diameter * .44f;
            return limit > 0f && (p - clipCenter).sqrMagnitude <= limit * limit;
        }

        // Moves p toward the clip centre until it is at most maxDistance away.
        private Vector2 ClampIntoClip(Vector2 p, float maxDistance)
        {
            Vector2 offset = p - clipCenter;
            float limit = Mathf.Max(0f, maxDistance);
            return offset.sqrMagnitude > limit * limit ? clipCenter + offset.normalized * limit : p;
        }

        // Compact +/− rail with one pip per level (lit up to the current one). Hover follows the IMGUI mouse like the other HUD
        // buttons; a disabled end uses the shared recessed action visual with no hover. Glyphs are drawn lines: no strings or GUIContent per frame.
        private void DrawMinimapZoomRail(MinimapLayout layout)
        {
            float scale = PrototypeHud.Scale;
            Vector2 mouse = Event.current.mousePosition;
            MinimapZoomInRect = layout.ZoomIn;
            MinimapZoomOutRect = layout.ZoomOut;
            PrototypeHud.DrawRoundedPanel(layout.Rail, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorderStrong,
                Mathf.Round(8f * scale), 1.2f);
            DrawZoomButton(layout.ZoomIn, layout.ButtonRadius, true, mouse, scale);
            DrawZoomButton(layout.ZoomOut, layout.ButtonRadius, false, mouse, scale);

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

        internal PrototypeHud.ActionButtonVisual ResolveZoomButtonVisual(bool plus, Rect r, float radius, Vector2 mouse)
        {
            bool enabled = plus ? CanZoomMinimapIn : CanZoomMinimapOut;
            return PrototypeHud.ResolveActionButtonVisual(enabled, RoundedContains(r, radius, mouse));
        }

        private void DrawZoomButton(Rect r, float radius, bool plus, Vector2 mouse, float scale)
        {
            PrototypeHud.ActionButtonVisual visual = ResolveZoomButtonVisual(plus, r, radius, mouse);
            PrototypeHud.DrawRoundedPanel(r, visual.Fill, visual.Border, radius, visual.BorderWidth);
            float half = Mathf.Round(r.width * .27f);
            float stroke = Mathf.Max(1.6f, Mathf.Round(2f * scale));
            Vector2 c = r.center;
            PrototypeHud.DrawLine(new Vector2(c.x - half, c.y), new Vector2(c.x + half, c.y), stroke, visual.Content);
            if (plus)
            {
                PrototypeHud.DrawLine(new Vector2(c.x, c.y - half), new Vector2(c.x, c.y + half), stroke, visual.Content);
            }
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
                    ClippedLine(previous, next, 1.3f, WalkedTrail);
                    previous = next;
                }
            }

            // Active route rendered as a crisp amber dotted path from real trail geometry.
            DrawTrailSolid(localMap, activeTrail, viewBounds, TrailShadow, 6f * scale);
            DrawDottedAmberTrail(localMap, activeTrail, viewBounds, 8.5f * scale, 6f * scale);

            // Subtle reference dots for Trailhead, Junction, Lookout (only where they fall inside the circle).
            DrawClippedDot(Project(ToGroundPoint(directTrail[0]), localMap, viewBounds), 4.5f, MutedPoi);
            if (junctionPoint.HasValue)
            {
                DrawClippedDot(Project(ToGroundPoint(junctionPoint.Value), localMap, viewBounds), 4.5f, MutedPoi);
            }
            DrawClippedDot(Project(ToGroundPoint(directTrail[^1]), localMap, viewBounds), 4.5f, MutedPoi);

            // Red/amber flag icon on the actual next checkpoint. Off-window it sits on the rim toward the checkpoint, as the
            // square minimap clamped it to its edge; near the rim it is nudged in just enough for the pennant to stay inside.
            Vector3? activePoint = ActiveObjectivePoint;
            if (activePoint.HasValue)
            {
                Vector2 targetLocal = Project(ToGroundPoint(activePoint.Value), localMap, viewBounds);
                float flagSize = Mathf.Round(30f * scale);
                Vector2 anchor = AnchorFlagInsideClip(targetLocal, flagSize, 15f * scale);
                // Anchor flag pole base cleanly on the target point.
                Rect flagRect = new(anchor.x - flagSize * 0.28f, anchor.y - flagSize * 0.92f, flagSize, flagSize);
                PrototypeHud.DrawDisc(anchor, 15f * scale, MarkerHalo);
                PrototypeHud.DrawDisc(anchor, 11f * scale, PrototypeHud.Cream);
                PrototypeHud.DrawDisc(anchor, 8f * scale, PrototypeHud.FlagRed);
                PrototypeHud.DrawIcon(HudIcon.Flag, flagRect, PrototypeHud.Cream, PrototypeHud.FlagRed);
                MinimapObjectiveScreenPos = canvasOrigin + anchor;
            }
            else
            {
                MinimapObjectiveScreenPos = null;
            }

            // Understated North indicator (^ B) at the top of the circle, just inside the rim (map stays north-up).
            float nx = Mathf.Round(clipCenter.x);
            float ny = Mathf.Round(localMap.height * .5f - clipRadius + 5f * scale);
            PrototypeHud.DrawDisc(new Vector2(nx, ny + 10f * scale), 33f * scale, TrailShadow);
            PrototypeHud.DrawLine(new Vector2(nx - 4f * scale, ny + 4f * scale), new Vector2(nx, ny), 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(new Vector2(nx, ny), new Vector2(nx + 4f * scale, ny + 4f * scale), 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawShadowLabel(new Rect(nx - 10f * scale, ny + 4f * scale, 20f * scale, 16f * scale), "B", miniNorthStyle);

            // Live player position and terrain-facing arrow (strictly walker.FacingForward, not TPS camera yaw); kept inside
            // the circle like the square minimap kept it inside its edges.
            Vector2 worldXZ = ToGroundPoint(walker.transform.position);
            Vector2 center = ClampIntoClip(Project(worldXZ, localMap, viewBounds), clipRadius - 20f * scale);
            Vector3 facing = walker.FacingForward;
            Vector2 forward = new Vector2(facing.x, -facing.z).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector2.down;
            Vector2 side = new(-forward.y, forward.x);

            DrawPlayerArrow(center, forward, side, 18f * scale, 11f * scale);
            MinimapPlayerScreenPos = canvasOrigin + center;
            MinimapPlayerHeading2D = forward;
        }

        private void DrawClippedDot(Vector2 center, float size, Color color)
        {
            if (DiscInsideClip(center, size))
            {
                DrawDot(center, size, color);
            }
        }

        // Checkpoint flag anchor inside the round clip: an off-window target goes to the rim toward it (halo disc inside), and
        // an anchor whose pennant would cross the rim is pulled in radially just enough. Up to 4 steps (each step moves by the
        // current excess, which can only overshoot inward); exposed for the batch layout checks.
        internal Vector2 AnchorFlagInsideClip(Vector2 target, float flagSize, float haloDiameter)
        {
            Vector2 anchor = ClampIntoClip(target, clipRadius - haloDiameter * .44f);
            for (int i = 0; i < 4; i++)
            {
                float excess = FlagReach(anchor, flagSize) - clipRadius;
                if (excess <= 0f) break;
                Vector2 offset = anchor - clipCenter;
                float length = offset.magnitude;
                if (length < 0.01f) break;
                anchor = clipCenter + offset / length * Mathf.Max(0f, length - excess - 0.5f);
            }
            return anchor;
        }

        // Farthest corner of the flag icon rect (pole base at anchor) from the clip centre.
        internal float FlagReach(Vector2 anchor, float flagSize)
        {
            float x0 = anchor.x - flagSize * 0.28f - clipCenter.x, x1 = x0 + flagSize;
            float y0 = anchor.y - flagSize * 0.92f - clipCenter.y, y1 = y0 + flagSize;
            float dx = Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x1));
            float dy = Mathf.Max(Mathf.Abs(y0), Mathf.Abs(y1));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Rect PersonalPinOutlineRect(Vector2 center, float radius) =>
            new(center.x - radius, center.y - radius, radius * 2f, radius * 2f);

        private static void DrawPersonalPinOutline(Vector2 center, float radius)
        {
            Rect outline = PersonalPinOutlineRect(center, radius);
            PrototypeHud.DrawRoundedBorder(outline, MarkerHalo, 2.5f, 3.5f);
            PrototypeHud.DrawRoundedBorder(outline, PersonalPinColor, 2.5f, 1.5f);
        }

        private void DrawFullMapContents(Rect map)
        {
            // Keep authoritative trace, objectives, landmarks and actual player on top even if locations coincide.
            if (PersonalPinAvailable && PersonalPinXZ is Vector2 personalReference)
                DrawPersonalPinOutline(Project(personalReference, map, mapBounds), PersonalPinRadius);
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
            DrawReturnTrace(map);

            // Usable campsite bench (same point as the E rest check), drawn under checkpoints, flag and player.
            // While its layer is hidden only the badge is skipped: its logical rect stays the water-callout exclusion
            // (DrawWaterMarkers reads FullMapRestMarkerRect), so toggling the camp never moves a water mark.
            if (restSpot.HasValue)
            {
                Vector2 rest = Project(ToGroundPoint(restSpot.Value), map, mapBounds);
                float size = Mathf.Max(12f, Mathf.Round(15f * PrototypeHud.Scale));
                Rect badge = new(rest.x - size * 0.5f, rest.y - size * 0.5f, size, size);
                if (restLayerVisible) DrawRestBadge(badge);
                FullMapRestMarkerScreenPos = rest;
                FullMapRestMarkerRect = badge;
            }

            // Water refill anchors. One sitting on a checkpoint dot gets a short leader callout instead of hiding it.
            if (waterPoints.Count > 0 && waterLayerVisible)
            {
                DrawWaterMarkers(map);
            }

            if (bridgeLandmark.HasValue)
            {
                DrawBridgeLandmark(map, Project(ToGroundPoint(bridgeLandmark.Value), map, mapBounds));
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

            if (SurveyObjectivePosition.HasValue && !surveyGuideHidden)
            {
                var pin = Project(ToGroundPoint(SurveyObjectivePosition.Value), map, mapBounds);
                PrototypeHud.DrawDisc(pin, 15f, MarkerHalo);
                PrototypeHud.DrawDiamond(pin, 8f, SurveyPinColor);
            }

            Vector2 center = Project(ToGroundPoint(walker.transform.position), map, mapBounds);
            Vector3 facing = walker.FacingForward;
            Vector2 forward = new Vector2(facing.x, -facing.z).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector2.down;
            Vector2 side = new(-forward.y, forward.x);
            DrawPlayerArrow(center, forward, side, 12f, 6.5f);
        }

        private void DrawBridgeLandmark(Rect map, Vector2 anchor)
        {
            float scale = PrototypeHud.Scale;
            // A short deck silhouette and two end ticks, distinct from the spring drop, checkpoint dots and quest pin.
            float half = Mathf.Max(5f, Mathf.Round(6f * scale));
            float tick = Mathf.Max(3f, Mathf.Round(4f * scale));
            Vector2 west = anchor - Vector2.right * half;
            Vector2 east = anchor + Vector2.right * half;
            PrototypeHud.DrawLine(west, east, 4f, MarkerHalo);
            PrototypeHud.DrawLine(west, east, 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(west + Vector2.up * tick, west - Vector2.up * tick, 1.6f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(east + Vector2.up * tick, east - Vector2.up * tick, 1.6f, PrototypeHud.Cream);

            GUIContent caption = bridgeLandmarkCaption ??= new GUIContent("Cầu qua suối");
            Rect label = BridgeLabelRect(map, anchor, fullFooterStyle.CalcSize(caption), scale);
            float padding = BridgeLabelPadding(scale);
            Vector2 labelTop = new(Mathf.Clamp(anchor.x, label.xMin + padding, label.xMax - padding), label.yMin);
            PrototypeHud.DrawLine(anchor + Vector2.up * 3f, labelTop, 3f, MarkerHalo);
            PrototypeHud.DrawLine(anchor + Vector2.up * 3f, labelTop, 1.15f, PrototypeHud.Cream);
            PrototypeHud.DrawRoundedRect(label, MarkerHalo, Mathf.Max(3f, Mathf.Round(3f * scale)));
            GUI.Label(new Rect(label.x + padding, label.y, label.width - padding * 2f, label.height),
                caption, fullFooterStyle);
        }

        private static float BridgeLabelPadding(float scale) => Mathf.Max(4f, Mathf.Round(5f * scale));

        // Keep the directly labelled landmark below its anchor: existing rest and water points are north of it.
        // Scope is the already valid full-map canvas; do not hide the landmark or change its legend at narrow widths.
        internal static Rect BridgeLabelRect(Rect map, Vector2 anchor, Vector2 textSize, float scale)
        {
            float edge = Mathf.Max(2f, Mathf.Round(3f * scale));
            float padding = BridgeLabelPadding(scale);
            float width = Mathf.Min(map.width - edge * 2f, Mathf.Ceil(textSize.x) + padding * 2f);
            float height = Mathf.Min(map.height - edge * 2f, Mathf.Ceil(textSize.y) + Mathf.Max(4f, Mathf.Round(4f * scale)));
            float left = Mathf.Clamp(anchor.x - width * .5f, map.xMin + edge, map.xMax - edge - width);
            float top = Mathf.Clamp(anchor.y + Mathf.Max(16f, Mathf.Round(18f * scale)), map.yMin + edge, map.yMax - edge - height);
            return new Rect(left, top, width, height);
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
                    if (clipActive ? DiscInsideClip(p, dotSize + 2f)
                        : p.x >= -dotSize && p.x <= localMap.width + dotSize && p.y >= -dotSize && p.y <= localMap.height + dotSize)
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
                ClippedLine(previous, next, width, color);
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
            clockRowStyle = new GUIStyle(miniFooterStyle) { wordWrap = false };
            // New styles may measure differently: the clock row text is fitted again on its next draw.
            cachedClockTextWidthKey = -1;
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
            for (int i = 0; i < waterPoints.Count; i++)
            {
                Vector2 anchor, center;
                bool callout;
                if (i == creekBankWaterIndex)
                {
                    Vector2 bridgeText = bridgeLandmark.HasValue
                        ? fullFooterStyle.CalcSize(bridgeLandmarkCaption ??= new GUIContent("Cầu qua suối")) : Vector2.zero;
                    if (!TryGetCreekBankWaterLayout(map, scale, bridgeText, out anchor, out center, out callout)) continue;
                }
                else
                {
                    // The original station mark and its checkpoint offset are unchanged.
                    anchor = Project(ToGroundPoint(waterPoints[i]), map, mapBounds);
                    center = anchor;
                    callout = NearCheckpoint(anchor, map, size * 0.5f + 7f);
                    if (callout)
                    {
                        center = anchor + CalloutDirections[0] * reach;
                        foreach (Vector2 dir in CalloutDirections)
                        {
                            Vector2 c = anchor + dir * reach;
                            if (CalloutIsClear(c, size, map, restRect)) { center = c; break; }
                        }
                    }
                }
                if (callout)
                {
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

        // Same full-map projection and callout, with an extra keepout for the nearby real bridge glyph and label.
        // This layout can be checked without an OnGUI repaint; it never edits the trail or the ground anchor.
        internal bool TryGetCreekBankWaterLayout(Rect map, float scale, Vector2 bridgeTextSize,
            out Vector2 anchor, out Vector2 center, out bool callout)
        {
            anchor = center = default;
            callout = false;
            if (creekBankWaterIndex < 0 || creekBankWaterIndex >= waterPoints.Count) return false;
            anchor = center = Project(ToGroundPoint(waterPoints[creekBankWaterIndex]), map, mapBounds);
            float size = Mathf.Max(12f, Mathf.Round(16f * scale));
            Rect rest = default, glyph = default, label = default;
            if (restSpot.HasValue)
            {
                Vector2 p = Project(ToGroundPoint(restSpot.Value), map, mapBounds);
                float side = Mathf.Max(12f, Mathf.Round(15f * scale));
                rest = new Rect(p.x - side * .5f, p.y - side * .5f, side, side);
            }
            if (bridgeLandmark.HasValue)
            {
                Vector2 bridge = Project(ToGroundPoint(bridgeLandmark.Value), map, mapBounds);
                float half = Mathf.Max(5f, Mathf.Round(6f * scale)) + 2f;
                float tick = Mathf.Max(3f, Mathf.Round(4f * scale)) + 2f;
                glyph = Rect.MinMaxRect(bridge.x - half, bridge.y - tick, bridge.x + half, bridge.y + tick);
                label = BridgeLabelRect(map, bridge, bridgeTextSize, scale);
            }
            if (CreekDropIsClear(anchor, size, map, rest, glyph, label)) return true;
            float reach = Mathf.Round(30f * scale);
            for (int pass = 0; pass < 2; pass++)
            {
                float offset = pass == 0 ? reach : Mathf.Round(reach * 1.65f);
                foreach (Vector2 dir in CalloutDirections)
                {
                    Vector2 candidate = anchor + dir * offset;
                    if (!CreekDropIsClear(candidate, size, map, rest, glyph, label)) continue;
                    center = candidate;
                    callout = true;
                    return true;
                }
            }
            return false; // never place a misleading/obscured creek glyph on top of the bridge
        }

        private bool CreekDropIsClear(Vector2 center, float size, Rect map, Rect rest, Rect bridge, Rect label)
        {
            Rect halo = new(center.x - size * .5f - 2f, center.y - size * .64f - 2.5f, size + 4f, size + 4f);
            return CalloutIsClear(center, size, map, rest) && !halo.Overlaps(bridge) && !halo.Overlaps(label)
                && halo.xMin >= map.xMin && halo.yMin >= map.yMin && halo.xMax <= map.xMax && halo.yMax <= map.yMax;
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

        // Exact inverse of the existing north-up terrain map projection. The reference can be over water;
        // sampling a height would wrongly suggest the pin is a dry route waypoint or an interactable landmark.
        internal static bool TryUnprojectMapPoint(Vector2 point, Rect rect, Rect bounds, out Vector2 worldPoint)
        {
            worldPoint = default;
            if (!(rect.width > 0f && rect.height > 0f && bounds.width > 0f && bounds.height > 0f)
                || !float.IsFinite(rect.width) || !float.IsFinite(rect.height)
                || !float.IsFinite(point.x) || !float.IsFinite(point.y) || !rect.Contains(point)) return false;
            float x = bounds.xMin + (point.x - rect.x) / rect.width * bounds.width;
            float z = bounds.yMax - (point.y - rect.y) / rect.height * bounds.height;
            if (!float.IsFinite(x) || !float.IsFinite(z)) return false;
            worldPoint = new Vector2(x, z);
            return true;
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

        internal void ResetTrace()
        {
            trace.Clear();
            swimTraceGap = false;
            traceOrigin = walker.transform.position;
            traceTruncated = false;
            traceVersion++;
            lastTracePoint = ToGroundPoint(traceOrigin);
            trace.Enqueue(lastTracePoint);
            ClearReturnTrace();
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
