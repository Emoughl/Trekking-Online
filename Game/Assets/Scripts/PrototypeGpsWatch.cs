using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeGpsWatch : MonoBehaviour
    {
        private static readonly Color HousingColor = new(0.028f, 0.078f, 0.060f, 0.96f);
        private static readonly Color FaceColor = new(0.018f, 0.052f, 0.041f, 0.97f);
        private static readonly Color StrapColor = new(0.020f, 0.055f, 0.043f, 0.94f);
        private static readonly Color BezelBorder = new(0.19f, 0.34f, 0.27f, 0.96f);
        private static readonly Color DividerColor = new(0.14f, 0.25f, 0.20f, 0.92f);
        private static readonly Color HintBg = new(0.028f, 0.078f, 0.060f, 0.88f);
        private static readonly Color CreamText = new(0.96f, 0.93f, 0.84f, 1f);
        private static readonly Color MutedCream = new(0.80f, 0.78f, 0.70f, 0.95f);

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
        private float trailheadGroundY;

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
        private GUIStyle distanceValueStyle;

        public bool IsToggledOn { get; private set; }
        public bool IsSuppressed => (fieldMap != null && fieldMap.IsOpen)
            || (survival != null && survival.IsConditionPanelOpen);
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

        private void HandleRespawned()
        {
            IsToggledOn = false;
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
            if (toggleKey != null && toggleKey.wasPressedThisFrame)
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

            float feetY = controller != null ? walker.transform.position.y - controller.skinWidth : walker.transform.position.y;
            RelativeElevationMeters = feetY - trailheadGroundY;

            if (route != null && route.ReturnedToTrailhead)
            {
                NextCheckpointName = "Đã hoàn thành";
                StraightLineDistanceMeters = null;
                return;
            }

            Vector3? target = fieldMap != null ? fieldMap.ActiveObjectivePoint : null;
            if (target.HasValue)
            {
                NextCheckpointName = ResolveCheckpointName();
                Vector3 pos = walker.transform.position;
                Vector2 deltaXZ = new(target.Value.x - pos.x, target.Value.z - pos.z);
                StraightLineDistanceMeters = deltaXZ.magnitude;
            }
            else
            {
                NextCheckpointName = route != null ? route.CurrentObjective : "—";
                StraightLineDistanceMeters = null;
            }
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

        private void DrawHintPill()
        {
            const float width = 136f;
            const float height = 26f;
            Rect pill = new(Screen.width - PrototypeHud.Margin - width, PrototypeHud.Margin, width, height);
            HintPillRect = pill;

            int previousDepth = GUI.depth;
            GUI.depth = -4;
            PrototypeHud.Fill(pill, HintBg);
            DrawFrame(pill, BezelBorder, 1f);
            PrototypeHud.Fill(new Rect(pill.x, pill.y, 2f, pill.height), PrototypeHud.Accent);

            Rect keyRect = new(pill.x + 8f, pill.y, 20f, height);
            Rect labelRect = new(pill.x + 30f, pill.y, width - 38f, height);
            const string keyText = "G";
            const string labelText = "Đồng hồ GPS";
            GUI.Label(keyRect, keyText, hintKeyStyle);
            GUI.Label(labelRect, labelText, hintLabelStyle);

            LastWatchTextClipped = IsClipped(keyText, hintKeyStyle, keyRect.width)
                || IsClipped(labelText, hintLabelStyle, labelRect.width);
            GUI.depth = previousDepth;
        }

        private void DrawWatchPanel()
        {
            const float caseWidth = 224f;
            const float caseHeight = 194f;
            const float lugHeight = 7f;
            const float lugWidth = 76f;
            const float crownWidth = 4f;

            float totalWidth = caseWidth + crownWidth;
            float totalHeight = caseHeight + lugHeight * 2f;
            float caseLeft = Screen.width - PrototypeHud.Margin - totalWidth;
            float top = PrototypeHud.Margin;

            Rect fullBounds = new(caseLeft, top, totalWidth, totalHeight);
            Rect caseRect = new(caseLeft, top + lugHeight, caseWidth, caseHeight);
            Rect faceRect = new(caseRect.x + 8f, caseRect.y + 8f, caseRect.width - 16f, caseRect.height - 16f);
            WatchPanelRect = fullBounds;

            int previousDepth = GUI.depth;
            GUI.depth = -4;

            // Watch strap lugs & side hardware buttons.
            float lugLeft = caseRect.x + (caseRect.width - lugWidth) * 0.5f;
            Rect topLug = new(lugLeft, top, lugWidth, lugHeight + 1f);
            Rect bottomLug = new(lugLeft, caseRect.yMax - 1f, lugWidth, lugHeight + 1f);
            PrototypeHud.Fill(topLug, StrapColor);
            DrawFrame(topLug, BezelBorder, 1f);
            PrototypeHud.Fill(bottomLug, StrapColor);
            DrawFrame(bottomLug, BezelBorder, 1f);

            PrototypeHud.Fill(new Rect(caseRect.xMax - 1f, caseRect.y + 38f, crownWidth, 24f), BezelBorder);
            PrototypeHud.Fill(new Rect(caseRect.xMax - 1f, caseRect.y + 114f, crownWidth, 20f), BezelBorder);

            // Outer dark evergreen watch housing & inner recessed display face.
            PrototypeHud.Fill(caseRect, HousingColor);
            DrawFrame(caseRect, BezelBorder, 2f);
            PrototypeHud.Fill(new Rect(caseRect.x + 2f, caseRect.y + 2f, caseRect.width - 4f, 2f), PrototypeHud.Accent);

            PrototypeHud.Fill(faceRect, FaceColor);
            DrawFrame(faceRect, DividerColor, 1f);

            float x = faceRect.x + 10f;
            float w = faceRect.width - 20f;
            float y = faceRect.y + 6f;

            // Header row.
            const string titleText = "ĐỒNG HỒ GPS";
            const string toggleText = "[G]";
            Rect titleRect = new(x, y, w - 32f, 18f);
            Rect toggleRect = new(x + w - 32f, y, 32f, 18f);
            GUI.Label(titleRect, titleText, headerStyle);
            GUI.Label(toggleRect, toggleText, captionRightStyle);
            y += 20f;
            PrototypeHud.Fill(new Rect(x, y, w, 1f), DividerColor);
            y += 5f;

            // Live facing / cardinal bearing.
            string bearingText = $"{Mathf.RoundToInt(BearingDegrees) % 360:000}°  {CardinalShort}";
            Rect bearingRect = new(x, y, 108f, 28f);
            Rect cardinalRect = new(x + 108f, y + 4f, w - 108f, 22f);
            GUI.Label(bearingRect, bearingText, bearingStyle);
            GUI.Label(cardinalRect, CardinalFull, cardinalFullStyle);
            y += 32f;
            PrototypeHud.Fill(new Rect(x, y, w, 1f), DividerColor);
            y += 6f;

            // Elevation relative to Trailhead (explicitly labeled, not sea level).
            const string elevCaption = "Chênh cao (so với trạm)";
            float roundedElev = Mathf.Abs(RelativeElevationMeters) < 0.05f ? 0f : RelativeElevationMeters;
            string elevValue = $"{roundedElev:+0.0;-0.0;+0.0} m";
            Rect elevCapRect = new(x, y, w, 16f);
            GUI.Label(elevCapRect, elevCaption, captionStyle);
            y += 16f;
            Rect elevValRect = new(x, y, w, 20f);
            GUI.Label(elevValRect, elevValue, valueStyle);
            y += 24f;
            PrototypeHud.Fill(new Rect(x, y, w, 1f), DividerColor);
            y += 6f;

            // Next checkpoint & straight-line horizontal distance, or completion without stale distance.
            bool finished = route != null && route.ReturnedToTrailhead;
            string cpCaption = finished ? "HOÀN THÀNH" : "MỐC KẾ TIẾP";
            string cpProgress = route != null && route.HasJunctionCheckpoint
                ? $"{route.CompletedCheckpoints}/{route.TotalCheckpoints}"
                : string.Empty;
            Rect cpCapRect = new(x, y, w - 34f, 16f);
            Rect cpProgRect = new(x + w - 34f, y, 34f, 16f);
            GUI.Label(cpCapRect, cpCaption, captionStyle);
            if (!string.IsNullOrEmpty(cpProgress))
            {
                GUI.Label(cpProgRect, cpProgress, captionRightStyle);
            }
            y += 17f;

            Rect objRect = new(x, y, w, 20f);
            GUI.Label(objRect, NextCheckpointName, objectiveStyle);
            y += 20f;

            bool clipped = IsClipped(titleText, headerStyle, titleRect.width)
                || IsClipped(toggleText, captionRightStyle, toggleRect.width)
                || IsClipped(bearingText, bearingStyle, bearingRect.width)
                || IsClipped(CardinalFull, cardinalFullStyle, cardinalRect.width)
                || IsClipped(elevCaption, captionStyle, elevCapRect.width)
                || IsClipped(elevValue, valueStyle, elevValRect.width)
                || IsClipped(cpCaption, captionStyle, cpCapRect.width)
                || (!string.IsNullOrEmpty(cpProgress) && IsClipped(cpProgress, captionRightStyle, cpProgRect.width))
                || IsClipped(NextCheckpointName, objectiveStyle, objRect.width);

            if (finished)
            {
                const string doneSub = "Đã về trạm nghỉ";
                Rect doneRect = new(x, y, w, 18f);
                GUI.Label(doneRect, doneSub, distanceLabelStyle);
                clipped |= IsClipped(doneSub, distanceLabelStyle, doneRect.width);
            }
            else if (StraightLineDistanceMeters.HasValue)
            {
                const string distLabel = "Chim bay (ngang)";
                string distValue = $"{StraightLineDistanceMeters.Value:F0} m";
                Rect distLabelRect = new(x, y, w - 58f, 18f);
                Rect distValRect = new(x + w - 58f, y, 58f, 18f);
                GUI.Label(distLabelRect, distLabel, distanceLabelStyle);
                GUI.Label(distValRect, distValue, distanceValueStyle);
                clipped |= IsClipped(distLabel, distanceLabelStyle, distLabelRect.width)
                    || IsClipped(distValue, distanceValueStyle, distValRect.width);
            }

            LastWatchTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        private void EnsureStyles()
        {
            headerStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = MutedCream }
            };
            hintKeyStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Accent }
            };
            hintLabelStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = CreamText }
            };
            bearingStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = CreamText }
            };
            cardinalFullStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            captionStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = MutedCream }
            };
            captionRightStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
            valueStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = CreamText }
            };
            objectiveStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = CreamText }
            };
            distanceLabelStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = MutedCream }
            };
            distanceValueStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Accent }
            };
        }

        private static bool IsClipped(string text, GUIStyle style, float availableWidth)
        {
            return style.CalcSize(new GUIContent(text)).x > availableWidth + 1f;
        }

        private static void DrawFrame(Rect rect, Color color, float thickness)
        {
            PrototypeHud.Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            PrototypeHud.Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            PrototypeHud.Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            PrototypeHud.Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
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
