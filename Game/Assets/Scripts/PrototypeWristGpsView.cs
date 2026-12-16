using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // View for the raised-wrist GPS (PrototypeWristGps). Owns no gameplay state: it shows the shared PrototypeGpsWatch
    // readings (World Clock time, heading, elevation, next checkpoint and distance) on a watch face.
    //
    // Primary: the ValleyWrist model (Resources/ValleyWrist, art delivered separately) parented to the view camera at
    // RaisedLocalPosition with identity rotation and unit scale, rising into view over RiseSeconds when the wrist opens
    // and hidden at once when it closes (the camera view is restored in the same frame, so a lowering animation would
    // play in the wrong view). Its direct child ScreenAnchor is the blank round 44 mm face at local origin facing the
    // camera; the live readings are drawn over it in screen space, sized by projecting the anchor ± right × face radius.
    // The model belongs to the camera, not the hiker rig (which is hidden in first person), and casts/receives no shadows.
    //
    // Fallback: when the model or its ScreenAnchor cannot be loaded, the earlier flat IMGUI watch face is drawn instead.
    // Both modes also draw what must stay visible while the normal HUD is hidden: the close hint and urgent warnings.
    public sealed class PrototypeWristGpsView : MonoBehaviour
    {
        public const string CloseHintText = "Hạ tay";
        public const string CloseKeysText = "T / Esc";

        // Test harnesses may point this at a missing resource to exercise the fallback. Null means WristResourceName.
        internal static string ResourceNameOverride;
        public const string WristResourceName = "ValleyWrist";
        public const string ScreenAnchorName = "ScreenAnchor";
        public static readonly Vector3 RaisedLocalPosition = new(-.0023f, -.014f, .125f);
        // Start of the rise: straight down from the raised pose, fully below the bottom of a 54° view at this depth.
        public static readonly Vector3 LoweredLocalPosition = RaisedLocalPosition + new Vector3(0f, -.085f, 0f);
        public const float RiseSeconds = .35f;
        public const float FaceRadiusMeters = .022f;

        public enum WatchModel
        {
            NotLoaded,
            Model3D,
            FallbackMissingResource,
            FallbackMissingAnchor,
            FallbackNoCamera
        }

        internal readonly struct Layout
        {
            public readonly Rect Strap;
            public readonly Rect Case;
            public readonly Rect Face;
            public readonly Rect Time;
            public readonly Rect Bearing;
            public readonly Rect Elevation;
            public readonly Rect Objective;
            public readonly Rect Distance;
            public readonly Rect CloseHint;
            public readonly Rect Alert;

            public Layout(Rect strap, Rect watchCase, Rect face, Rect time, Rect bearing, Rect elevation, Rect objective,
                Rect distance, Rect closeHint, Rect alert)
            {
                Strap = strap;
                Case = watchCase;
                Face = face;
                Time = time;
                Bearing = bearing;
                Elevation = elevation;
                Objective = objective;
                Distance = distance;
                CloseHint = closeHint;
                Alert = alert;
            }
        }

        // Fallback (flat) layout; pure so tests can check every resolution without drawing (batch mode runs no OnGUI).
        internal static Layout ComputeLayout(float screenW, float screenH, float scale)
        {
            float caseW = Mathf.Round(340f * scale), caseH = Mathf.Round(250f * scale);
            float margin = Mathf.Round(18f * scale);
            // Left wrist raised into view: lower-left of centre, clear of the screen edges.
            float caseX = Mathf.Round(Mathf.Clamp(screenW * .5f - caseW * .82f, margin, screenW - margin - caseW));
            float caseY = Mathf.Round(Mathf.Clamp(screenH * .5f - caseH * .25f, margin, screenH - margin - caseH));
            Rect watchCase = new(caseX, caseY, caseW, caseH);
            float strapW = Mathf.Round(170f * scale);
            Rect strap = new(Mathf.Round(watchCase.center.x - strapW * .5f), watchCase.y - Mathf.Round(40f * scale), strapW,
                caseH + Mathf.Round(80f * scale));
            float bezel = Mathf.Round(12f * scale);
            Rect face = new(watchCase.x + bezel, watchCase.y + bezel, caseW - bezel * 2f, caseH - bezel * 2f);

            float pad = Mathf.Round(14f * scale), x = face.x + pad, w = face.width - pad * 2f, y = face.y + Mathf.Round(8f * scale);
            Rect time = new(x, y, w, Mathf.Round(54f * scale));
            y = time.yMax + Mathf.Round(4f * scale);
            Rect bearing = new(x, y, w, Mathf.Round(26f * scale));
            y = bearing.yMax + Mathf.Round(6f * scale);
            Rect elevation = new(x, y, w, Mathf.Round(22f * scale));
            y = elevation.yMax + Mathf.Round(6f * scale);
            Rect objective = new(x, y, w, Mathf.Round(24f * scale));
            y = objective.yMax + Mathf.Round(2f * scale);
            Rect distance = new(x, y, w, Mathf.Round(22f * scale));

            Rect closeHint = CloseHintBelow(new Vector2(watchCase.center.x, strap.yMax), screenH, scale);
            return new Layout(strap, watchCase, face, time, bearing, elevation, objective, distance, closeHint, AlertRect(screenW, scale));
        }

        internal static Rect CloseHintBelow(Vector2 anchorBottomCentre, float screenH, float scale)
        {
            float margin = Mathf.Round(18f * scale);
            float hintW = Mathf.Round(200f * scale), hintH = Mathf.Round(36f * scale);
            return new Rect(Mathf.Round(anchorBottomCentre.x - hintW * .5f),
                Mathf.Round(Mathf.Min(anchorBottomCentre.y + Mathf.Round(8f * scale), screenH - margin - hintH)), hintW, hintH);
        }

        internal static Rect AlertRect(float screenW, float scale)
        {
            float margin = Mathf.Round(18f * scale);
            float alertW = Mathf.Min(Mathf.Round(520f * scale), screenW - margin * 2f), alertH = Mathf.Round(40f * scale);
            return new Rect(Mathf.Round((screenW - alertW) * .5f), margin + Mathf.Round(24f * scale), alertW, alertH);
        }

        // Rows on the round face, as fractions of the face radius: (top, height) measured from the centre, +y down.
        // Each row's usable width is the circle's chord at its edge farthest from the centre, with a small inset.
        private static readonly Vector2[] FaceRows =
        {
            new(-.64f, .34f), // time
            new(-.26f, .17f), // bearing
            new(-.06f, .14f), // elevation
            new(.12f, .17f),  // next checkpoint
            new(.31f, .15f)   // distance
        };
        private const float FaceRowInset = .9f;

        internal static Rect FaceRow(Vector2 centre, float radius, int index)
        {
            Vector2 row = FaceRows[index];
            float far = Mathf.Max(Mathf.Abs(row.x), Mathf.Abs(row.x + row.y));
            float half = Mathf.Sqrt(Mathf.Max(0f, 1f - far * far)) * radius * FaceRowInset;
            return new Rect(centre.x - half, centre.y + row.x * radius, half * 2f, row.y * radius);
        }

        // Screen-space (GUI, y down) centre and radius of the face: projects the anchor and anchor ± right × face radius.
        internal static bool ProjectFace(Camera camera, Transform anchor, float screenH, out Vector2 centre, out float radius)
        {
            centre = default;
            radius = 0f;
            if (camera == null || anchor == null) return false;
            Vector3 c = camera.WorldToScreenPoint(anchor.position);
            Vector3 r = camera.WorldToScreenPoint(anchor.position + anchor.right * FaceRadiusMeters);
            Vector3 l = camera.WorldToScreenPoint(anchor.position - anchor.right * FaceRadiusMeters);
            if (c.z <= camera.nearClipPlane || r.z <= 0f || l.z <= 0f) return false;
            centre = new Vector2(c.x, screenH - c.y);
            radius = Vector2.Distance(new Vector2(r.x, r.y), new Vector2(l.x, l.y)) * .5f;
            return radius > 1f;
        }

        private PrototypeWristGps wrist;
        private GUIStyle timeStyle;
        private GUIStyle lineStyle;
        private GUIStyle captionStyle;
        private GUIStyle accentStyle;
        private GUIStyle keyStyle;
        private GUIStyle alertStyle;
        private int cachedScaleKey;

        // Face styles for the 3D watch, sized from the projected radius (rebuilt only when that radius changes).
        private readonly GUIStyle[] faceStyles = new GUIStyle[5];
        private readonly int[] faceBaseSizes = new int[5];
        private int faceRadiusKey = -1;
        // Fitted font size per row, kept until that row's text or the radius changes (CalcSize allocates).
        private readonly string[] fittedText = new string[5];
        private readonly int[] fittedSize = new int[5];
        private readonly bool[] fittedClipped = new bool[5];

        // Strings rebuilt only when the shown value changes.
        private int bearingKey = int.MinValue;
        private string bearingText;
        private int elevationKey = int.MinValue;
        private string elevationText;
        private int distanceKey = int.MinValue;
        private string distanceText;
        private string objectiveSource;
        private string objectiveText;

        private GameObject watchInstance;
        private Transform screenAnchor;
        private Renderer[] watchRenderers;
        private Camera viewCamera;
        private float riseStartTime;

        public WatchModel Model { get; private set; } = WatchModel.NotLoaded;
        public bool Uses3DWatch => Model == WatchModel.Model3D && watchInstance != null && screenAnchor != null;
        public GameObject WatchInstance => watchInstance;
        public Transform ScreenAnchor => screenAnchor;
        public Renderer[] WatchRenderers => watchRenderers;
        public int WatchInstancesCreated { get; private set; }
        // 0 → 1 over RiseSeconds after opening (eased); 0 while closed.
        public float RiseProgress { get; private set; }
        // GDD §26 reduced motion, opt-in (off by default, which keeps the stock RiseSeconds rise exactly). When on, the 3D
        // watch appears already at RaisedLocalPosition with its face fully opaque from the first frame it is shown. The
        // choice is latched when the wrist opens, so changing it never moves a watch that is already up; the flat fallback,
        // close hint, urgent warnings, controls and camera are the same either way. Set by the HUD preferences owner.
        public bool ReducedMotion { get; set; }
        private bool reducedMotionThisRaise;
        public int RepaintCount { get; private set; }
        public bool LastTextClipped { get; private set; }
        public Vector2 LastFaceCentre { get; private set; }
        public float LastFaceRadius { get; private set; }

        private void Start()
        {
            wrist = GetComponent<PrototypeWristGps>();
            if (wrist == null)
            {
                return;
            }
            LoadWatchModel();
            wrist.OpenChanged += HandleOpenChanged;
        }

        private void LoadWatchModel()
        {
            viewCamera = wrist.ViewCamera;
            if (viewCamera == null)
            {
                Model = WatchModel.FallbackNoCamera;
                return;
            }
            string resource = string.IsNullOrEmpty(ResourceNameOverride) ? WristResourceName : ResourceNameOverride;
            GameObject source = Resources.Load<GameObject>(resource);
            if (source == null)
            {
                Model = WatchModel.FallbackMissingResource;
                Debug.LogWarning($"Wrist GPS: Resources/{resource} could not be loaded; using the flat fallback watch.");
                return;
            }

            watchInstance = Instantiate(source, viewCamera.transform, false);
            WatchInstancesCreated++;
            watchInstance.name = "Wrist GPS Watch (camera)";
            screenAnchor = watchInstance.transform.Find(ScreenAnchorName);
            if (screenAnchor == null)
            {
                Destroy(watchInstance);
                watchInstance = null;
                Model = WatchModel.FallbackMissingAnchor;
                Debug.LogWarning($"Wrist GPS: {resource} has no direct child {ScreenAnchorName}; using the flat fallback watch.");
                return;
            }

            Transform t = watchInstance.transform;
            t.localPosition = RaisedLocalPosition;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            watchRenderers = watchInstance.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in watchRenderers)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            watchInstance.SetActive(false);
            Model = WatchModel.Model3D;
        }

        private void HandleOpenChanged(bool open)
        {
            RiseProgress = 0f;
            reducedMotionThisRaise = open && ReducedMotion;
            if (watchInstance == null)
            {
                return;
            }
            if (open)
            {
                riseStartTime = Time.unscaledTime;
                if (reducedMotionThisRaise)
                {
                    RiseProgress = 1f;
                    watchInstance.transform.localPosition = RaisedLocalPosition;
                }
                else
                {
                    watchInstance.transform.localPosition = LoweredLocalPosition;
                }
                watchInstance.SetActive(true);
            }
            else
            {
                watchInstance.SetActive(false);
                watchInstance.transform.localPosition = RaisedLocalPosition;
            }
        }

        private void LateUpdate()
        {
            if (wrist == null || !wrist.IsOpen)
            {
                return;
            }
            if (reducedMotionThisRaise && Uses3DWatch)
            {
                RiseProgress = 1f;
                watchInstance.transform.localPosition = RaisedLocalPosition;
                return;
            }
            float linear = Mathf.Clamp01((Time.unscaledTime - riseStartTime) / RiseSeconds);
            RiseProgress = Uses3DWatch ? linear * linear * (3f - 2f * linear) : 1f;
            if (Uses3DWatch)
            {
                watchInstance.transform.localPosition = Vector3.LerpUnclamped(LoweredLocalPosition, RaisedLocalPosition, RiseProgress);
            }
        }

        private void RefreshTexts(PrototypeGpsWatch watch)
        {
            int bKey = Mathf.RoundToInt(watch.BearingDegrees) % 360;
            if (bKey != bearingKey || bearingText == null)
            {
                bearingKey = bKey;
                bearingText = $"{bKey:000}° {watch.CardinalShort} · {watch.CardinalFull}";
            }
            float elev = Mathf.Abs(watch.RelativeElevationMeters) < .05f ? 0f : watch.RelativeElevationMeters;
            int eKey = Mathf.RoundToInt(elev * 10f);
            if (eKey != elevationKey || elevationText == null)
            {
                elevationKey = eKey;
                elevationText = $"Chênh cao {elev:+0.0;-0.0;+0.0} m (so với trạm)";
            }
            if (watch.DisplayedDistanceMeters.HasValue)
            {
                int dKey = Mathf.RoundToInt(watch.DisplayedDistanceMeters.Value) * 2 + (watch.IsDistanceAlongRoute ? 1 : 0);
                if (dKey != distanceKey || distanceText == null)
                {
                    distanceKey = dKey;
                    distanceText = $"{watch.DistanceLabel}: {watch.DisplayedDistanceMeters.Value:F0} m";
                }
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || wrist == null || !wrist.IsOpen)
            {
                return;
            }
            PrototypeGpsWatch watch = wrist.Watch;
            if (watch == null)
            {
                return;
            }
            EnsureStyles();
            RefreshTexts(watch);
            RepaintCount++;

            float s = PrototypeHud.Scale;
            int previousDepth = GUI.depth;
            GUI.depth = -6;

            string time = watch.WorldTimeText ?? "--:--";
            bool finished = watch.RouteFinished;
            string distance = finished ? "Đã về trạm nghỉ" : watch.DisplayedDistanceMeters.HasValue ? distanceText : null;

            bool clipped;
            Rect closeHint;
            if (Uses3DWatch && ProjectFace(viewCamera, screenAnchor, Screen.height, out Vector2 centre, out float radius))
            {
                LastFaceCentre = centre;
                LastFaceRadius = radius;
                if (!ReferenceEquals(objectiveSource, watch.NextCheckpointName))
                {
                    objectiveSource = watch.NextCheckpointName;
                    objectiveText = $"→ {objectiveSource}";
                }
                string objective = finished ? "Hoàn thành" : objectiveText;
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, RiseProgress);
                clipped = DrawFaceText(centre, radius, time, objective, distance);
                GUI.color = previous;
                closeHint = CloseHintBelow(new Vector2(centre.x, centre.y + radius * 1.35f), Screen.height, s);
            }
            else
            {
                Layout l = ComputeLayout(Screen.width, Screen.height, s);
                string objective = finished ? "Hoàn thành" : $"Mốc kế tiếp: {watch.NextCheckpointName}";
                clipped = DrawFlatWatch(l, s, time, objective, distance);
                closeHint = l.CloseHint;
            }

            clipped |= DrawCloseHint(closeHint, s);

            // Urgent condition warning (exhausted / thirsty) stays visible over the wrist view.
            string alert = wrist.UrgentAlert;
            if (alert != null)
            {
                Rect alertRect = AlertRect(Screen.width, s);
                PrototypeHud.DrawRoundedPanel(alertRect, PrototypeHud.BackgroundDeep, PrototypeHud.Accent, Mathf.Round(6f * s), 1.2f);
                Rect label = new(alertRect.x + 8f, alertRect.y, alertRect.width - 16f, alertRect.height);
                PrototypeHud.DrawShadowLabel(label, alert, alertStyle);
                clipped |= PrototypeHud.IsTextClipped(alert, alertStyle, label.width);
            }

            LastTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        // Live readings over the blank 3D face. Each row shrinks its font until the text fits the circle's chord.
        private bool DrawFaceText(Vector2 centre, float radius, string time, string objective, string distance)
        {
            EnsureFaceStyles(radius);
            bool clipped = false;
            clipped |= FaceLabel(0, time, true);
            clipped |= FaceLabel(1, bearingText, false);
            clipped |= FaceLabel(2, elevationText, false);
            clipped |= FaceLabel(3, objective, true);
            if (distance != null) clipped |= FaceLabel(4, distance, false);
            return clipped;

            bool FaceLabel(int row, string text, bool shadow)
            {
                Rect rect = FaceRow(centre, radius, row);
                GUIStyle style = faceStyles[row];
                bool tooWide = false;
                if (!ReferenceEquals(fittedText[row], text))
                {
                    style.fontSize = faceBaseSizes[row];
                    while (style.fontSize > 9 && style.CalcSize(new GUIContent(text)).x > rect.width)
                    {
                        style.fontSize--;
                    }
                    fittedText[row] = text;
                    fittedSize[row] = style.fontSize;
                    tooWide = PrototypeHud.IsTextClipped(text, style, rect.width);
                    fittedClipped[row] = tooWide;
                }
                else
                {
                    style.fontSize = fittedSize[row];
                    tooWide = fittedClipped[row];
                }
                if (shadow) PrototypeHud.DrawShadowLabel(rect, text, style);
                else GUI.Label(rect, text, style);
                return tooWide;
            }
        }

        private void EnsureFaceStyles(float radius)
        {
            int key = Mathf.RoundToInt(radius);
            if (faceStyles[0] != null && key == faceRadiusKey)
            {
                return;
            }
            faceRadiusKey = key;
            System.Array.Clear(fittedText, 0, fittedText.Length);
            Color[] colors = { PrototypeHud.Cream, PrototypeHud.Cream, PrototypeHud.CreamMuted, PrototypeHud.Cream, PrototypeHud.Accent };
            for (int i = 0; i < faceStyles.Length; i++)
            {
                faceStyles[i] = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Max(9, Mathf.RoundToInt(FaceRows[i].y * radius * .8f)),
                    fontStyle = i == 2 ? FontStyle.Normal : FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0),
                    normal = { textColor = colors[i] }
                };
                faceBaseSizes[i] = faceStyles[i].fontSize;
            }
        }

        private bool DrawFlatWatch(Layout l, float s, string time, string objective, string distance)
        {
            PrototypeHud.DrawRoundedPanel(l.Strap, new Color(.018f, .025f, .019f, .96f), PrototypeHud.WarmBorder, Mathf.Round(18f * s), 1f);
            PrototypeHud.DrawRoundedPanel(l.Case, PrototypeHud.Background, PrototypeHud.WarmBorderStrong, Mathf.Round(22f * s), 1.6f);
            PrototypeHud.DrawRoundedPanel(l.Face, PrototypeHud.PanelInner, PrototypeHud.WarmBorder, Mathf.Round(14f * s), 1f);
            PrototypeHud.DrawShadowLabel(l.Time, time, timeStyle);
            GUI.Label(l.Bearing, bearingText, lineStyle);
            GUI.Label(l.Elevation, elevationText, captionStyle);
            PrototypeHud.DrawShadowLabel(l.Objective, objective, lineStyle);
            if (distance != null)
            {
                GUI.Label(l.Distance, distance, accentStyle);
            }
            return PrototypeHud.IsTextClipped(time, timeStyle, l.Time.width)
                || PrototypeHud.IsTextClipped(bearingText, lineStyle, l.Bearing.width)
                || PrototypeHud.IsTextClipped(elevationText, captionStyle, l.Elevation.width)
                || PrototypeHud.IsTextClipped(objective, lineStyle, l.Objective.width)
                || (distance != null && PrototypeHud.IsTextClipped(distance, accentStyle, l.Distance.width));
        }

        // Close hint: always shown while the wrist is raised.
        private bool DrawCloseHint(Rect closeHint, float s)
        {
            PrototypeHud.DrawRoundedPanel(closeHint, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorderStrong, Mathf.Round(8f * s), 1f);
            float keyW = Mathf.Round(76f * s);
            Rect keys = new(closeHint.x + Mathf.Round(6f * s), closeHint.y + Mathf.Round(5f * s), keyW, closeHint.height - Mathf.Round(10f * s));
            PrototypeHud.DrawRoundedPanel(keys, PrototypeHud.PanelInner, PrototypeHud.Accent, Mathf.Round(5f * s), 1f);
            GUI.Label(keys, CloseKeysText, keyStyle);
            Rect hint = new(keys.xMax + Mathf.Round(10f * s), closeHint.y, closeHint.xMax - keys.xMax - Mathf.Round(14f * s), closeHint.height);
            GUI.Label(hint, CloseHintText, lineStyle);
            return PrototypeHud.IsTextClipped(CloseKeysText, keyStyle, keys.width)
                || PrototypeHud.IsTextClipped(CloseHintText, lineStyle, hint.width);
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (timeStyle != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;
            timeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(40), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Cream }
            };
            lineStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            captionStyle = new GUIStyle(lineStyle)
            {
                fontSize = PrototypeHud.FontSize(13), fontStyle = FontStyle.Normal, normal = { textColor = PrototypeHud.CreamMuted }
            };
            accentStyle = new GUIStyle(lineStyle)
            {
                fontSize = PrototypeHud.FontSize(14), normal = { textColor = PrototypeHud.Accent }
            };
            keyStyle = new GUIStyle(lineStyle)
            {
                fontSize = PrototypeHud.FontSize(13), alignment = TextAnchor.MiddleCenter, normal = { textColor = PrototypeHud.Accent }
            };
            alertStyle = new GUIStyle(lineStyle)
            {
                alignment = TextAnchor.MiddleCenter, normal = { textColor = PrototypeHud.Accent }
            };
        }

        private void OnDestroy()
        {
            if (wrist != null)
            {
                wrist.OpenChanged -= HandleOpenChanged;
            }
            if (watchInstance != null)
            {
                Destroy(watchInstance);
                watchInstance = null;
            }
        }
    }
}
