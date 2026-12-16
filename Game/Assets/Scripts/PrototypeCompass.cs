using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Top-center slim soft-fade dark instrument compass ribbon with cardinal ticks and amber objective bearing.
    public sealed class PrototypeCompass : MonoBehaviour
    {
        private const float HalfFovDegrees = 75f;
        private static readonly string[] CardinalLabels = { "B", "ĐB", "Đ", "ĐN", "N", "TN", "T", "TB" };

        private PrototypeWalker walker;
        private PrototypeRoute route;
        private PrototypeFieldMap fieldMap;

        private GUIStyle cardinalStyle;
        private GUIStyle intercardinalStyle;
        private GUIStyle degreeTickStyle;
        private GUIStyle bearingBadgeStyle;
        private int cachedScaleKey;

        public bool IsVisible { get; private set; }
        public Rect CompassBarRect { get; private set; }
        public Rect BearingBadgeRect { get; private set; }
        public Rect FullBoundsRect { get; private set; }
        public float BearingDegrees { get; private set; }
        public bool HasObjectiveBearing { get; private set; }
        public float ObjectiveBearingDegrees { get; private set; }
        public float ObjectiveRelativeDegrees { get; private set; }
        public float ObjectiveMarkerX { get; private set; }
        public bool LastCompassTextClipped { get; private set; }

        // "La bàn" choice from the "Tùy chỉnh HUD" panel. False hides only this top strip and its bearing pill; bearing telemetry
        // keeps updating and the GPS watch, full map and minimap are unaffected.
        public bool StripEnabled { get; private set; } = true;

        public void SetStripEnabled(bool enabled)
        {
            StripEnabled = enabled;
            if (!enabled)
            {
                ClearRects();
            }
        }

        private void ClearRects()
        {
            IsVisible = false;
            CompassBarRect = Rect.zero;
            BearingBadgeRect = Rect.zero;
            FullBoundsRect = Rect.zero;
        }

        public void Initialize(PrototypeWalker player, PrototypeRoute journey, PrototypeFieldMap map)
        {
            walker = player;
            route = journey;
            fieldMap = map;
            RefreshTelemetry();
        }

        private void LateUpdate()
        {
            if (walker == null)
            {
                return;
            }
            RefreshTelemetry();
        }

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
            BearingDegrees = Mathf.Repeat(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, 360f);

            if (route != null && route.ReturnedToTrailhead)
            {
                HasObjectiveBearing = false;
                return;
            }

            Vector3? objective = fieldMap != null ? fieldMap.ActiveObjectivePoint : null;
            if (objective.HasValue)
            {
                Vector3 pos = walker.transform.position;
                Vector2 delta = new(objective.Value.x - pos.x, objective.Value.z - pos.z);
                if (delta.sqrMagnitude > 0.04f)
                {
                    HasObjectiveBearing = true;
                    ObjectiveBearingDegrees = Mathf.Repeat(Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 360f);
                    ObjectiveRelativeDegrees = Mathf.DeltaAngle(BearingDegrees, ObjectiveBearingDegrees);
                    return;
                }
            }

            HasObjectiveBearing = false;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || walker == null)
            {
                return;
            }

            float scale = PrototypeHud.Scale;
            float width = PrototypeHud.CompassWidth;
            if (width < 220f || !StripEnabled || PrototypeHud.NormalHudSuppressed)
            {
                ClearRects();
                return;
            }

            EnsureStyles();

            float barHeight = Mathf.Round(48f * scale);
            float left = Mathf.Round((Screen.width - width) * 0.5f);
            float top = Mathf.Round(18f * scale);
            Rect bar = new(left, top, width, barHeight);

            float badgeW = Mathf.Round(68f * scale);
            float badgeH = Mathf.Round(27f * scale);
            Rect badge = new(Mathf.Round(bar.center.x - badgeW * 0.5f), bar.yMax + Mathf.Round(3f * scale), badgeW, badgeH);

            IsVisible = true;
            CompassBarRect = bar;
            BearingBadgeRect = badge;
            FullBoundsRect = new Rect(bar.x, bar.y, bar.width, badge.yMax - bar.y);

            int previousDepth = GUI.depth;
            GUI.depth = -4;

            // Soft-fade dark instrument ribbon (no hard box edges).
            PrototypeHud.DrawHorizontalFade(bar, new Color(0.005f, 0.009f, 0.006f, 0.86f));
            float baselineY = bar.yMax - Mathf.Round(10f * scale);
            PrototypeHud.DrawHorizontalFade(new Rect(bar.x, baselineY, bar.width, 1f),
                new Color(0.68f, 0.65f, 0.50f, 0.45f));

            float trackPad = Mathf.Round(24f * scale);
            float trackLeft = bar.x + trackPad;
            float trackWidth = bar.width - trackPad * 2f;
            float centerX = bar.center.x;

            GUI.BeginGroup(new Rect(trackLeft, bar.y, trackWidth, bar.height));
            float localCenterX = trackWidth * 0.5f;
            float localBaseY = baselineY - bar.y;
            float pxPerDeg = (trackWidth * 0.5f) / HalfFovDegrees;

            int baseTick = Mathf.FloorToInt(BearingDegrees / 15f) * 15;
            for (int offset = -90; offset <= 90; offset += 15)
            {
                int rawDeg = baseTick + offset;
                int normDeg = ((rawDeg % 360) + 360) % 360;
                float delta = Mathf.DeltaAngle(BearingDegrees, normDeg);
                if (Mathf.Abs(delta) > HalfFovDegrees + 3f)
                {
                    continue;
                }

                float tx = localCenterX + delta * pxPerDeg;
                float edgeFade = Mathf.Clamp01(1f - Mathf.InverseLerp(HalfFovDegrees - 20f, HalfFovDegrees + 1f, Mathf.Abs(delta)));
                bool isCardinal = normDeg % 45 == 0;
                bool isMajorCardinal = normDeg % 90 == 0;
                float tickH = (isMajorCardinal ? 6f : isCardinal ? 5f : 3.5f) * scale;

                Color tickColor = isCardinal ? PrototypeHud.WarmBorderStrong : PrototypeHud.WarmBorder;
                tickColor.a *= edgeFade;
                PrototypeHud.Fill(new Rect(tx - 0.5f, localBaseY - tickH, isCardinal ? 1.5f : 1f, tickH), tickColor);

                if (isCardinal)
                {
                    string label = CardinalLabels[(normDeg / 45) % 8];
                    GUIStyle activeStyle = isMajorCardinal ? cardinalStyle : intercardinalStyle;
                    Color col = isMajorCardinal ? PrototypeHud.Cream : PrototypeHud.CreamMuted;
                    col.a *= edgeFade;
                    Color prev = activeStyle.normal.textColor;
                    activeStyle.normal.textColor = col;
                    float lw = 32f * scale;
                    GUI.Label(new Rect(tx - lw * 0.5f, 5f * scale, lw, 25f * scale), label, activeStyle);
                    activeStyle.normal.textColor = prev;
                }
                else
                {
                    string degText = normDeg.ToString("000");
                    Color col = PrototypeHud.CreamMuted;
                    col.a *= edgeFade * 0.85f;
                    Color prev = degreeTickStyle.normal.textColor;
                    degreeTickStyle.normal.textColor = col;
                    float lw = 30f * scale;
                    GUI.Label(new Rect(tx - lw * 0.5f, 7f * scale, lw, 23f * scale), degText, degreeTickStyle);
                    degreeTickStyle.normal.textColor = prev;
                }
            }

            // Amber diamond marker toward the active next checkpoint.
            if (HasObjectiveBearing)
            {
                float clampedRel = Mathf.Clamp(ObjectiveRelativeDegrees, -HalfFovDegrees, HalfFovDegrees);
                float edgeInset = 12f * scale;
                float markerLocalX = Mathf.Clamp(localCenterX + clampedRel * pxPerDeg,
                    edgeInset, trackWidth - edgeInset);
                float markerY = localBaseY - 1f * scale;
                ObjectiveMarkerX = trackLeft + markerLocalX;

                PrototypeHud.DrawDiamond(new Vector2(markerLocalX, markerY), 15f * scale, PrototypeHud.PanelInner);
                PrototypeHud.DrawDiamond(new Vector2(markerLocalX, markerY), 11f * scale, PrototypeHud.Accent);
                PrototypeHud.DrawDiamond(new Vector2(markerLocalX, markerY), 5.5f * scale, PrototypeHud.PanelInner);
            }
            else
            {
                ObjectiveMarkerX = -1f;
            }

            GUI.EndGroup();

            // Crisp golden-amber center pointer above ribbon and subtle center tick.
            PrototypeHud.DrawDownTriangle(new Vector2(centerX, bar.y + 3f * scale), 14f * scale, 10f * scale, PrototypeHud.Accent);
            PrototypeHud.Fill(new Rect(centerX - 0.75f, baselineY - 3f * scale, 1.5f, 6f * scale), PrototypeHud.Accent);

            // Compact dark-olive bearing pill directly under center pointer.
            PrototypeHud.DrawRoundedPanel(badge, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorder, Mathf.Round(5f * scale), 1f);
            string bearingLabel = $"{Mathf.RoundToInt(BearingDegrees) % 360:000}°";
            PrototypeHud.DrawShadowLabel(badge, bearingLabel, bearingBadgeStyle);

            LastCompassTextClipped = PrototypeHud.IsTextClipped(bearingLabel, bearingBadgeStyle, badge.width - 4f);
            GUI.depth = previousDepth;
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (cardinalStyle != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            cardinalStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(20),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Cream }
            };
            intercardinalStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(17),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            degreeTickStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            bearingBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Cream }
            };
        }
    }
}
