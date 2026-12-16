using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeGpsWatch : MonoBehaviour
    {
        private static readonly Color StrapColor = new(0.018f, 0.025f, 0.019f, 0.94f);

        private static readonly string[] CardinalShortNames = { "B", "ĐB", "Đ", "ĐN", "N", "TN", "T", "TB" };
        private static readonly string[] CardinalFullNames =
        {
            "Hướng Bắc", "Đông Bắc", "Hướng Đông", "Đông Nam",
            "Hướng Nam", "Tây Nam", "Hướng Tây", "Tây Bắc"
        };

        private PrototypeWalker walker;
        private CharacterController controller;
        private PrototypeRoute route;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;
        private PrototypeJournal journal;
        private PrototypeWorldClock worldClock;
        private float trailheadGroundY;

        // Along-route distance: a position counts as on the active route within EnterLateralMeters (horizontal) and
        // RouteVerticalMeters (same height test as the route corridor), and keeps that fix out to StayLateralMeters.
        public const float EnterLateralMeters = 4f;
        public const float StayLateralMeters = 5f;
        public const float RouteVerticalMeters = 3.5f;
        public const float TargetOnRouteMeters = 1f;
        // The mode word (the part that differs between the two modes) is drawn bold in Cream; the shared qualifier keeps
        // the muted caption style. Together they read exactly as the full label.
        public const string RouteModeText = "Theo lối";
        public const string StraightModeText = "Chim bay";
        public const string DistanceQualifierText = " (ngang)";
        public const string RouteDistanceLabel = RouteModeText + DistanceQualifierText;
        public const string StraightDistanceLabel = StraightModeText + DistanceQualifierText;

        // Distance row: one row of the watch face, laid out from measured text sizes so draw and tests share the math.
        internal readonly struct DistanceRowLayout
        {
            public readonly Rect Mode;
            public readonly Rect Qualifier;
            public readonly Rect Value;
            public readonly bool LabelClipped;

            public DistanceRowLayout(Rect mode, Rect qualifier, Rect value, bool labelClipped)
            {
                Mode = mode;
                Qualifier = qualifier;
                Value = value;
                LabelClipped = labelClipped;
            }
        }

        // modeWidth/qualifierWidth are CalcSize widths (padding included). The qualifier starts where the mode word's
        // glyphs end, so the space inside DistanceQualifierText is the only gap, as in the single-string label.
        // The row grows from 18 to 20 units only into the face's existing bottom slack (never past faceBottom).
        internal static DistanceRowLayout LayoutDistanceRow(float x, float y, float width, float faceBottom, float scale,
            float modeWidth, float modePaddingRight, float qualifierWidth, float qualifierPaddingLeft)
        {
            float baseH = Mathf.Round(18f * scale);
            float rowH = Mathf.Max(baseH, Mathf.Min(Mathf.Round(20f * scale), faceBottom - y));
            float valueW = Mathf.Round(66f * scale);
            float labelW = width - valueW;
            float modeW = Mathf.Min(modeWidth, labelW);
            float qualifierX = x + modeW - modePaddingRight - qualifierPaddingLeft;
            Rect mode = new(x, y, modeW, rowH);
            Rect qualifier = new(qualifierX, y, Mathf.Max(0f, x + labelW - qualifierX), rowH);
            Rect value = new(x + width - valueW, y, valueW, rowH);
            float textEnd = qualifierX + qualifierWidth;
            return new DistanceRowLayout(mode, qualifier, value, textEnd > x + labelW + 1.5f);
        }

        public enum RouteDistanceStatus
        {
            NotComputed,
            NoTarget,
            OnRoute,
            OffRoute,
            Ambiguous,
            TargetNotOnRoute,
            InvalidTrail
        }

        // Header row: title, in-game time (HH:mm, right-aligned in a fixed slot sized for the widest time), [G].
        internal readonly struct HeaderRowLayout
        {
            public readonly Rect Title;
            public readonly Rect Time;
            public readonly Rect Toggle;

            public HeaderRowLayout(Rect title, Rect time, Rect toggle)
            {
                Title = title;
                Time = time;
                Toggle = toggle;
            }
        }

        // timeWidth 0 (no clock) gives the original header: the title spans everything left of [G].
        internal static HeaderRowLayout LayoutHeaderRow(float x, float y, float width, float scale, float timeWidth)
        {
            float rowH = Mathf.Round(18f * scale);
            float toggleW = Mathf.Round(36f * scale);
            float gap = timeWidth > 0f ? Mathf.Round(6f * scale) : 0f;
            float timeW = Mathf.Max(0f, timeWidth);
            Rect toggle = new(x + width - toggleW, y, toggleW, rowH);
            Rect time = new(toggle.x - gap - timeW, y, timeW, rowH);
            Rect title = new(x, y, Mathf.Max(0f, time.x - x), rowH);
            return new HeaderRowLayout(title, time, toggle);
        }

        private TrailPathLocator locatorA;
        private TrailPathLocator locatorB;
        private TrailPathLocator targetLocator;
        private Vector3 cachedTarget;
        private TrailPathLocator.Result cachedTargetResult;
        private float cachedTargetAlong;
        private bool routeFixLatched;

        private Keyboard activeKeyboard;
        private string keyboardLayout;
        private KeyControl toggleKey;

        private GUIStyle headerStyle;
        private GUIStyle hintKeyStyle;
        private GUIStyle hintLabelStyle;
        private GUIStyle bearingStyle;
        private GUIStyle cardinalFullStyle;
        private GUIStyle captionStyle;
        private GUIStyle captionRightStyle;
        private GUIStyle valueStyle;
        private GUIStyle objectiveStyle;
        private GUIStyle distanceLabelStyle;
        private GUIStyle distanceModeStyle;
        private GUIStyle distanceValueStyle;
        private GUIStyle clockStyle;
        private float clockSlotWidth;

        // In-game time text, rebuilt only when the displayed minute changes (one small string per in-game minute).
        private int cachedClockMinute = -1;
        private string cachedClockText;
        internal int ClockTextRebuilds { get; private set; }

        internal static GUIStyle CreateClockStyle(GUIStyle baseLabel) => new(baseLabel)
        {
            fontSize = PrototypeHud.FontSize(13),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = PrototypeHud.Cream }
        };

        // Widest "d d:d d" over all digits, so the slot never jumps as minutes change.
        internal static float MeasureClockSlotWidth(GUIStyle style)
        {
            float widest = 0f;
            for (int d = 0; d <= 9; d++)
            {
                char c = (char)('0' + d);
                widest = Mathf.Max(widest, style.CalcSize(new GUIContent(new string(new[] { c, c, ':', c, c }))).x);
            }
            return Mathf.Ceil(widest);
        }

        // Same size and weight as the saffron metres value, in Cream: the mode reads by its word and weight, not by colour.
        internal static GUIStyle CreateDistanceModeStyle(GUIStyle baseLabel) => new(baseLabel)
        {
            fontSize = PrototypeHud.FontSize(13),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = PrototypeHud.Cream }
        };
        private int cachedScaleKey;

        public bool IsToggledOn { get; private set; }
        // The raised wrist GPS view also hides this HUD watch; G keeps its own on/off choice and shows it again after.
        public bool IsSuppressed => PrototypeHud.NormalHudSuppressed
            || (fieldMap != null && fieldMap.IsOpen)
            || (survival != null && survival.IsConditionPanelOpen)
            || (journal != null && journal.IsOpen);

        // Set by PrototypeWristGps while the raised wrist shows these same readings, so the along-route distance is
        // computed for it exactly as for the HUD face (one calculation, no copy).
        public bool ExternalReadoutActive { get; internal set; }
        public bool IsVisible => IsToggledOn && !IsSuppressed;
        public bool IsHintVisible => !IsToggledOn && !IsSuppressed;
        public Rect WatchPanelRect { get; private set; }
        public Rect HintPillRect { get; private set; }
        public bool LastWatchTextClipped { get; private set; }

        public float BearingDegrees { get; private set; }
        public string CardinalShort { get; private set; } = "B";
        public string CardinalFull { get; private set; } = "Hướng Bắc";
        public float RelativeElevationMeters { get; private set; }
        public string NextCheckpointName { get; private set; } = "Ngã rẽ";
        public float? StraightLineDistanceMeters { get; private set; }
        public bool HasActiveDistance => StraightLineDistanceMeters.HasValue;

        // Estimated horizontal walking distance along the active trail to the next checkpoint; null when the player
        // cannot be placed on that trail with confidence (then the watch shows StraightLineDistanceMeters).
        public float? RouteDistanceMeters { get; private set; }
        public RouteDistanceStatus RouteStatus { get; private set; } = RouteDistanceStatus.NotComputed;
        public float RouteLateralMeters { get; private set; } = float.PositiveInfinity;
        public float RouteAlongMeters { get; private set; }
        public float RouteTargetAlongMeters { get; private set; }
        public bool IsDistanceAlongRoute => RouteDistanceMeters.HasValue;
        public float? DisplayedDistanceMeters => RouteDistanceMeters ?? StraightLineDistanceMeters;
        public string DistanceLabel => IsDistanceAlongRoute ? RouteDistanceLabel : StraightDistanceLabel;

        // 24-hour in-game time shown in the watch header, or null when the scene has no World Clock.
        public string WorldTimeText => RefreshClockText();
        public bool HasWorldClock => worldClock != null;
        public bool RouteFinished => route != null && route.ReturnedToTrailhead;

        public void Initialize(
            PrototypeWalker player,
            PrototypeRoute journey,
            PrototypeFieldMap map,
            PrototypeSurvival survivalSystem,
            float trailheadElevationY)
        {
            if (walker != null)
            {
                walker.Respawned -= HandleRespawned;
            }

            walker = player;
            controller = player != null ? player.GetComponent<CharacterController>() : null;
            route = journey;
            fieldMap = map;
            survival = survivalSystem;
            trailheadGroundY = trailheadElevationY;
            IsToggledOn = false;

            if (walker != null)
            {
                walker.Respawned += HandleRespawned;
            }
            RefreshTelemetry();
        }

        private void Start()
        {
            journal = GetComponent<PrototypeJournal>();
            worldClock = GetComponent<PrototypeWorldClock>();
        }

        private string RefreshClockText()
        {
            if (worldClock == null)
            {
                return null;
            }
            int minute = worldClock.Clock.MinuteOfDay;
            if (minute != cachedClockMinute || cachedClockText == null)
            {
                cachedClockMinute = minute;
                cachedClockText = WorldClock.FormatHhMm(minute);
                ClockTextRebuilds++;
            }
            return cachedClockText;
        }

        private void HandleRespawned()
        {
            IsToggledOn = false;
            routeFixLatched = false;
            RefreshTelemetry();
        }

        private void Update()
        {
            if (walker == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            RefreshBinding(keyboard);
            if (toggleKey != null && toggleKey.wasPressedThisFrame && !PrototypeHud.NormalHudSuppressed)
            {
                IsToggledOn = !IsToggledOn;
            }
        }

        private void LateUpdate()
        {
            if (walker == null)
            {
                return;
            }
            RefreshTelemetry();
        }

        private void RefreshBinding(Keyboard keyboard)
        {
            string layout = keyboard?.keyboardLayout;
            if (keyboard == activeKeyboard && layout == keyboardLayout)
            {
                return;
            }
            activeKeyboard = keyboard;
            keyboardLayout = layout;
            if (keyboard == null)
            {
                toggleKey = null;
                return;
            }

            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("g") ?? keyboard.gKey;
            // Only bind G if it does not collide with existing movement or HUD keys.
            if (candidate == null
                || candidate == keyboard.wKey || candidate == keyboard.aKey
                || candidate == keyboard.sKey || candidate == keyboard.dKey
                || candidate == keyboard.mKey || candidate == keyboard.rKey
                || candidate == keyboard.vKey || candidate == keyboard.eKey
                || candidate == keyboard.fKey || candidate == keyboard.cKey)
            {
                toggleKey = null;
                return;
            }
            toggleKey = candidate;
        }

        // Paint-time users can read current feet after F9 moves the walker later than GPS LateUpdate.
        internal float SampleRelativeElevationMeters() => walker != null
            ? PrototypeHud.FootHeight(walker, controller) - trailheadGroundY
            : float.NaN;

        private void RefreshTelemetry()
        {
            if (walker == null)
            {
                return;
            }

            Vector3 facing = walker.FacingForward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f)
            {
                facing = Vector3.forward;
            }
            float bearing = Mathf.Repeat(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, 360f);
            BearingDegrees = bearing;
            int sector = Mathf.FloorToInt(Mathf.Repeat(bearing + 22.5f, 360f) / 45f) % 8;
            CardinalShort = CardinalShortNames[sector];
            CardinalFull = CardinalFullNames[sector];

            RelativeElevationMeters = SampleRelativeElevationMeters();

            if (route != null && route.ReturnedToTrailhead)
            {
                NextCheckpointName = "Đã hoàn thành";
                StraightLineDistanceMeters = null;
                ClearRouteDistance(RouteDistanceStatus.NoTarget);
                return;
            }

            Vector3? target = fieldMap != null ? fieldMap.ActiveObjectivePoint : null;
            if (target.HasValue)
            {
                NextCheckpointName = ResolveCheckpointName();
                Vector3 pos = walker.transform.position;
                Vector2 deltaXZ = new(target.Value.x - pos.x, target.Value.z - pos.z);
                StraightLineDistanceMeters = deltaXZ.magnitude;
                RefreshRouteDistance(target.Value, pos, deltaXZ.magnitude);
            }
            else
            {
                NextCheckpointName = route != null ? route.CurrentObjective : "—";
                StraightLineDistanceMeters = null;
                ClearRouteDistance(RouteDistanceStatus.NoTarget);
            }
        }

        // Only while the watch face is shown. The target and the player are both projected onto the active trail;
        // the estimate is the distance between them along it, never less than the straight-line distance.
        private void RefreshRouteDistance(Vector3 target, Vector3 position, float straightLine)
        {
            if (!(IsVisible || ExternalReadoutActive) || fieldMap == null)
            {
                ClearRouteDistance(RouteDistanceStatus.NotComputed);
                return;
            }

            TrailPathLocator locator = LocatorFor(fieldMap.ActiveTrailPoints);
            if (locator == null || !locator.IsValid)
            {
                ClearRouteDistance(RouteDistanceStatus.InvalidTrail);
                return;
            }

            if (locator != targetLocator || target != cachedTarget)
            {
                targetLocator = locator;
                cachedTarget = target;
                cachedTargetResult = locator.Locate(target, TargetOnRouteMeters, RouteVerticalMeters, out cachedTargetAlong, out _);
                routeFixLatched = false;
            }
            if (cachedTargetResult != TrailPathLocator.Result.OnPath)
            {
                ClearRouteDistance(RouteDistanceStatus.TargetNotOnRoute);
                return;
            }

            float limit = routeFixLatched ? StayLateralMeters : EnterLateralMeters;
            ValleyCreekGuide guide = route != null ? route.CreekGuide : null;
            if (guide != null && fieldMap.ActiveTrailPoints == guide.Trail && !guide.CanFollow(position, limit))
            {
                ClearRouteDistance(RouteDistanceStatus.OffRoute);
                return;
            }
            TrailPathLocator.Result fix = locator.Locate(position, limit, RouteVerticalMeters, out float along, out float lateral);
            if (fix != TrailPathLocator.Result.OnPath)
            {
                ClearRouteDistance(fix == TrailPathLocator.Result.Ambiguous ? RouteDistanceStatus.Ambiguous
                    : fix == TrailPathLocator.Result.Invalid ? RouteDistanceStatus.InvalidTrail
                    : RouteDistanceStatus.OffRoute);
                return;
            }

            routeFixLatched = true;
            RouteStatus = RouteDistanceStatus.OnRoute;
            RouteLateralMeters = lateral;
            RouteAlongMeters = along;
            RouteTargetAlongMeters = cachedTargetAlong;
            RouteDistanceMeters = Mathf.Max(Mathf.Abs(cachedTargetAlong - along), straightLine);
        }

        private void ClearRouteDistance(RouteDistanceStatus status)
        {
            routeFixLatched = false;
            RouteStatus = status;
            RouteDistanceMeters = null;
            RouteLateralMeters = float.PositiveInfinity;
            RouteAlongMeters = 0f;
            RouteTargetAlongMeters = 0f;
        }

        // Two cached slots (Direct and Gentle); a locator is built once per trail array.
        private TrailPathLocator LocatorFor(Vector3[] trail)
        {
            if (trail == null)
            {
                return null;
            }
            if (locatorA != null && locatorA.IsBuiltFrom(trail))
            {
                return locatorA;
            }
            if (locatorB != null && locatorB.IsBuiltFrom(trail))
            {
                return locatorB;
            }
            locatorB = locatorA;
            locatorA = new TrailPathLocator(trail);
            return locatorA;
        }

        private string ResolveCheckpointName()
        {
            if (route == null)
            {
                return fieldMap != null ? fieldMap.MinimapObjectiveLabel : "—";
            }
            if (route.HasJunctionCheckpoint && !route.ReachedJunction)
            {
                return "Ngã rẽ";
            }
            return route.ReachedDestination ? "Trạm nghỉ" : "Đài ngắm cảnh";
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || walker == null)
            {
                return;
            }

            EnsureStyles();

            if (IsSuppressed)
            {
                WatchPanelRect = Rect.zero;
                HintPillRect = Rect.zero;
                return;
            }

            if (!IsToggledOn)
            {
                WatchPanelRect = Rect.zero;
                DrawHintPill();
                return;
            }

            HintPillRect = Rect.zero;
            DrawWatchPanel();
        }

        private float ResolveRightRailTop()
        {
            if (route != null && route.PanelRect.height > 0f)
            {
                return route.PanelRect.yMax + PrototypeHud.PanelGap;
            }
            return PrototypeHud.Margin;
        }

        private void DrawHintPill()
        {
            float scale = PrototypeHud.Scale;
            float width = PrototypeHud.GuideWidth;
            float height = PrototypeHud.GpsHintHeight;
            float top = Screen.height - PrototypeHud.Margin - height;
            Rect pill = new(Screen.width - PrototypeHud.Margin - width, top, width, height);
            HintPillRect = pill;

            int previousDepth = GUI.depth;
            GUI.depth = -4;
            float radius = Mathf.Round(8f * scale);
            PrototypeHud.DrawRoundedPanel(pill, PrototypeHud.Background, PrototypeHud.WarmBorder, radius, 1.15f);

            float keySize = Mathf.Round(23f * scale);
            Rect keyBox = new(pill.x + Mathf.Round(14f * scale), pill.y + Mathf.Round((height - keySize) * 0.5f), keySize, keySize);
            PrototypeHud.DrawRoundedPanel(keyBox, PrototypeHud.PanelInner, PrototypeHud.Accent, Mathf.Round(5f * scale), 1f);

            Rect labelRect = new(keyBox.xMax + Mathf.Round(12f * scale), pill.y, pill.xMax - keyBox.xMax - Mathf.Round(12f * scale), height);
            const string keyText = "G";
            const string labelText = "Đồng hồ GPS";
            GUI.Label(keyBox, keyText, hintKeyStyle);
            GUI.Label(labelRect, labelText, hintLabelStyle);

            LastWatchTextClipped = PrototypeHud.IsTextClipped(keyText, hintKeyStyle, keyBox.width)
                || PrototypeHud.IsTextClipped(labelText, hintLabelStyle, labelRect.width);
            GUI.depth = previousDepth;
        }

        private void DrawWatchPanel()
        {
            float scale = PrototypeHud.Scale;
            float crownWidth = Mathf.Round(4f * scale);
            float railWidth = PrototypeHud.RightRailWidth;
            float caseWidth = railWidth - crownWidth;
            float caseHeight = Mathf.Round(198f * scale);
            float lugHeight = Mathf.Round(6f * scale);
            float lugWidth = Mathf.Round(84f * scale);

            float totalWidth = caseWidth + crownWidth;
            float totalHeight = caseHeight + lugHeight * 2f;
            float caseLeft = Screen.width - PrototypeHud.Margin - totalWidth;
            float top = ResolveRightRailTop();

            // Guard against crowding the bottom edge on compact heights (survival strip sits bottom-center, C suppresses GPS).
            float bottomCeiling = Screen.height - PrototypeHud.Margin - PrototypeHud.PanelGap;
            if (top + totalHeight > bottomCeiling)
            {
                caseHeight = Mathf.Max(Mathf.Round(156f * scale), bottomCeiling - top - lugHeight * 2f);
                totalHeight = caseHeight + lugHeight * 2f;
            }

            Rect fullBounds = new(caseLeft, top, totalWidth, totalHeight);
            Rect caseRect = new(caseLeft, top + lugHeight, caseWidth, caseHeight);
            float bezelPad = Mathf.Round(8f * scale);
            Rect faceRect = new(caseRect.x + bezelPad, caseRect.y + bezelPad, caseRect.width - bezelPad * 2f, caseRect.height - bezelPad * 2f);
            WatchPanelRect = fullBounds;

            int previousDepth = GUI.depth;
            GUI.depth = -4;

            // Watch strap lugs & side hardware buttons on unified right rail.
            float lugLeft = caseRect.x + (caseRect.width - lugWidth) * 0.5f;
            Rect topLug = new(lugLeft, top, lugWidth, lugHeight + 2f);
            Rect bottomLug = new(lugLeft, caseRect.yMax - 2f, lugWidth, lugHeight + 2f);
            PrototypeHud.DrawRoundedPanel(topLug, StrapColor, PrototypeHud.WarmBorder, Mathf.Round(4f * scale), 1f);
            PrototypeHud.DrawRoundedPanel(bottomLug, StrapColor, PrototypeHud.WarmBorder, Mathf.Round(4f * scale), 1f);

            PrototypeHud.DrawRoundedRect(new Rect(caseRect.xMax - 1f, caseRect.y + Mathf.Round(38f * scale), crownWidth, Mathf.Round(24f * scale)),
                PrototypeHud.WarmBorderStrong, 2f);
            PrototypeHud.DrawRoundedRect(new Rect(caseRect.xMax - 1f, caseRect.y + Mathf.Round(108f * scale), crownWidth, Mathf.Round(20f * scale)),
                PrototypeHud.WarmBorderStrong, 2f);

            // Outer dark evergreen rounded watch housing & recessed LCD display face.
            PrototypeHud.DrawRoundedPanel(caseRect, PrototypeHud.Background, PrototypeHud.WarmBorderStrong, Mathf.Round(13f * scale), 1.4f);
            PrototypeHud.DrawRoundedPanel(faceRect, PrototypeHud.PanelInner, PrototypeHud.WarmBorder, Mathf.Round(9f * scale), 1f);

            float padX = Mathf.Round(11f * scale);
            float x = faceRect.x + padX;
            float w = faceRect.width - padX * 2f;
            float y = faceRect.y + Mathf.Round(6f * scale);

            // Header row.
            const string titleText = "ĐỒNG HỒ GPS";
            const string toggleText = "[G]";
            float hdrH = Mathf.Round(18f * scale);
            string clockText = RefreshClockText();
            HeaderRowLayout header = LayoutHeaderRow(x, y, w, scale, clockText != null ? clockSlotWidth : 0f);
            Rect titleRect = header.Title;
            Rect toggleRect = header.Toggle;
            GUI.Label(titleRect, titleText, headerStyle);
            GUI.Label(toggleRect, toggleText, captionRightStyle);
            if (clockText != null)
            {
                GUI.Label(header.Time, clockText, clockStyle);
            }
            y += hdrH + Mathf.Round(3f * scale);
            PrototypeHud.Fill(new Rect(x, y, w, 1f), PrototypeHud.Divider);
            y += Mathf.Round(5f * scale);

            // Live facing / cardinal bearing.
            string bearingText = $"{Mathf.RoundToInt(BearingDegrees) % 360:000}°  {CardinalShort}";
            float bearH = Mathf.Round(28f * scale);
            float bearW = Mathf.Round(126f * scale);
            Rect bearingRect = new(x, y, bearW, bearH);
            Rect cardinalRect = new(x + bearW, y + Mathf.Round(3f * scale), w - bearW, bearH - Mathf.Round(4f * scale));
            PrototypeHud.DrawShadowLabel(bearingRect, bearingText, bearingStyle);
            GUI.Label(cardinalRect, CardinalFull, cardinalFullStyle);
            y += bearH + Mathf.Round(4f * scale);
            PrototypeHud.Fill(new Rect(x, y, w, 1f), PrototypeHud.Divider);
            y += Mathf.Round(5f * scale);

            // Elevation relative to Trailhead (explicitly labeled, not sea level).
            const string elevCaption = "Chênh cao (so với trạm)";
            float roundedElev = Mathf.Abs(RelativeElevationMeters) < 0.05f ? 0f : RelativeElevationMeters;
            string elevValue = $"{roundedElev:+0.0;-0.0;+0.0} m";
            float capH = Mathf.Round(16f * scale);
            float valH = Mathf.Round(21f * scale);
            Rect elevCapRect = new(x, y, w, capH);
            GUI.Label(elevCapRect, elevCaption, captionStyle);
            y += capH;
            Rect elevValRect = new(x, y, w, valH);
            PrototypeHud.DrawShadowLabel(elevValRect, elevValue, valueStyle);
            y += valH + Mathf.Round(4f * scale);
            PrototypeHud.Fill(new Rect(x, y, w, 1f), PrototypeHud.Divider);
            y += Mathf.Round(5f * scale);

            // Next checkpoint & horizontal distance (along the trail when located on it, else straight line), or completion.
            bool finished = route != null && route.ReturnedToTrailhead;
            string cpCaption = finished ? "HOÀN THÀNH" : "MỐC KẾ TIẾP";
            string cpProgress = route != null && route.HasJunctionCheckpoint
                ? $"{route.CompletedCheckpoints}/{route.TotalCheckpoints}"
                : string.Empty;
            float progW = Mathf.Round(38f * scale);
            Rect cpCapRect = new(x, y, w - progW, capH);
            Rect cpProgRect = new(x + w - progW, y, progW, capH);
            GUI.Label(cpCapRect, cpCaption, captionStyle);
            if (!string.IsNullOrEmpty(cpProgress))
            {
                GUI.Label(cpProgRect, cpProgress, captionRightStyle);
            }
            y += capH + Mathf.Round(1f * scale);

            Rect objRect = new(x, y, w, valH);
            PrototypeHud.DrawShadowLabel(objRect, NextCheckpointName, objectiveStyle);
            y += valH;

            bool clipped = PrototypeHud.IsTextClipped(titleText, headerStyle, titleRect.width)
                || (clockText != null && PrototypeHud.IsTextClipped(clockText, clockStyle, header.Time.width))
                || PrototypeHud.IsTextClipped(toggleText, captionRightStyle, toggleRect.width)
                || PrototypeHud.IsTextClipped(bearingText, bearingStyle, bearingRect.width)
                || PrototypeHud.IsTextClipped(CardinalFull, cardinalFullStyle, cardinalRect.width)
                || PrototypeHud.IsTextClipped(elevCaption, captionStyle, elevCapRect.width)
                || PrototypeHud.IsTextClipped(elevValue, valueStyle, elevValRect.width)
                || PrototypeHud.IsTextClipped(cpCaption, captionStyle, cpCapRect.width)
                || (!string.IsNullOrEmpty(cpProgress) && PrototypeHud.IsTextClipped(cpProgress, captionRightStyle, cpProgRect.width))
                || PrototypeHud.IsTextClipped(NextCheckpointName, objectiveStyle, objRect.width);

            float subH = Mathf.Round(18f * scale);
            if (finished)
            {
                const string doneSub = "Đã về trạm nghỉ";
                Rect doneRect = new(x, y, w, subH);
                GUI.Label(doneRect, doneSub, distanceLabelStyle);
                clipped |= PrototypeHud.IsTextClipped(doneSub, distanceLabelStyle, doneRect.width);
            }
            else if (DisplayedDistanceMeters.HasValue)
            {
                string modeText = IsDistanceAlongRoute ? RouteModeText : StraightModeText;
                string distValue = $"{DisplayedDistanceMeters.Value:F0} m";
                DistanceRowLayout row = MeasureDistanceRow(IsDistanceAlongRoute, x, y, w, faceRect.yMax - Mathf.Round(3f * scale), scale);
                GUI.Label(row.Mode, modeText, distanceModeStyle);
                GUI.Label(row.Qualifier, DistanceQualifierText, distanceLabelStyle);
                GUI.Label(row.Value, distValue, distanceValueStyle);
                clipped |= row.LabelClipped
                    || PrototypeHud.IsTextClipped(distValue, distanceValueStyle, row.Value.width);
            }

            LastWatchTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        // CalcSize allocates, so the three fixed texts are measured once per style rebuild (EnsureStyles), not per repaint.
        private float routeModeWidth;
        private float straightModeWidth;
        private float qualifierWidth;

        private void CacheDistanceRowWidths()
        {
            routeModeWidth = distanceModeStyle.CalcSize(new GUIContent(RouteModeText)).x;
            straightModeWidth = distanceModeStyle.CalcSize(new GUIContent(StraightModeText)).x;
            qualifierWidth = distanceLabelStyle.CalcSize(new GUIContent(DistanceQualifierText)).x;
        }

        private DistanceRowLayout MeasureDistanceRow(bool alongRoute, float x, float y, float w, float faceBottom, float scale)
        {
            return LayoutDistanceRow(x, y, w, faceBottom, scale, alongRoute ? routeModeWidth : straightModeWidth,
                distanceModeStyle.padding.right, qualifierWidth, distanceLabelStyle.padding.left);
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (headerStyle != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(11),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            hintKeyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Accent }
            };
            hintLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            bearingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(20),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            cardinalFullStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            captionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(11),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            captionRightStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(11),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            valueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            objectiveStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            distanceLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            distanceModeStyle = CreateDistanceModeStyle(GUI.skin.label);
            CacheDistanceRowWidths();
            distanceValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(13),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            clockStyle = CreateClockStyle(GUI.skin.label);
            clockSlotWidth = MeasureClockSlotWidth(clockStyle);
        }

        private void OnDestroy()
        {
            if (walker != null)
            {
                walker.Respawned -= HandleRespawned;
            }
        }
    }
}
