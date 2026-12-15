using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeFieldMap : MonoBehaviour
    {
        private static readonly Rect DefaultMapBounds = new(-18f, -17f, 52f, 48f);
        private static readonly Color PanelColor = new(0.012f, 0.026f, 0.023f, 0.96f);
        private static readonly Color BrownTrail = new(0.79f, 0.44f, 0.20f);
        private static readonly Color BlueTrail = new(0.27f, 0.68f, 0.92f);
        private static readonly Color WalkedTrail = new(0.99f, 0.96f, 0.84f);
        private static readonly Color LookoutColor = new(1f, 0.79f, 0.25f);
        private static readonly Color JunctionColor = new(0.92f, 0.88f, 0.72f);
        private static readonly Color PlayerColor = new(0.26f, 0.94f, 0.72f);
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
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeRoute route;
        private Vector2 lastTracePoint;
        private Texture2D reliefMap;
        private GUIStyle titleStyle;

        public bool IsOpen { get; private set; }
        public int TracePointCount => trace.Count;
        public Rect MapBounds => mapBounds;
        public Vector3[] DirectTrail => directTrail;
        public Vector3[] GentleTrail => gentleTrail;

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

        private void LateUpdate()
        {
            Vector2 point = ToGroundPoint(walker.transform.position);
            if (route.ReturnedToTrailhead || (point - lastTracePoint).sqrMagnitude < traceSampleDistance * traceSampleDistance)
            {
                return;
            }

            if (trace.Count == MaxTracePoints)
            {
                trace.Dequeue();
            }
            trace.Enqueue(point);
            lastTracePoint = point;
        }

        private void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (reliefMap == null)
            {
                reliefMap = CreateReliefMap();
            }
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };

            const float gutter = PrototypeHud.Margin;
            float width = Mathf.Min(445f, Mathf.Min(Screen.width - PrototypeHud.StatusWidth - 3f * gutter,
                (PrototypeHud.ButtonTop - 120f) * mapBounds.width / mapBounds.height));
            if (width < 120f)
            {
                return;
            }
            float height = width * mapBounds.height / mapBounds.width;
            // Keep room for the legend even when a short Game View limits map height.
            float panelWidth = Mathf.Max(220f, width);
            float left = Screen.width - panelWidth - gutter;
            Rect panel = new(left, gutter, panelWidth, height + 96f);
            int previousDepth = GUI.depth;
            GUI.depth = -10;
            DrawRect(panel, PanelColor);
            GUI.Label(new Rect(left + 10f, 17f, width - 20f, 24f), "Bản đồ", titleStyle);
            GUI.Label(new Rect(panel.xMax - 84f, 19f, 76f, 22f), "M   Đóng");

            Rect map = new(left + (panelWidth - width) * 0.5f, 48f, width, height);
            GUI.DrawTexture(map, reliefMap);
            GUI.BeginGroup(map);
            Rect localMap = new(0f, 0f, width, height);
            DrawCourse(localMap);
            GUI.EndGroup();

            float footer = map.yMax + 5f;
            DrawLegend(left + 10f, footer, BrownTrail, "Dốc");
            DrawLegend(left + 80f, footer, BlueTrail, "Thoải");
            DrawLegend(left + 137f, footer, WalkedTrail, "Đã đi");
            string goal = route.HasJunctionCheckpoint
                ? $"Mốc {route.CompletedCheckpoints}/{route.TotalCheckpoints} · {route.CurrentObjective}"
                : (route.ReturnedToTrailhead ? "Đã về trạm" : route.ReachedDestination ? "Về trạm nghỉ" : "Đến đài ngắm cảnh");
            GUI.Label(new Rect(left + 10f, footer + 21f, panelWidth - 20f, 20f), goal);
            GUI.depth = previousDepth;
        }

        private void DrawCourse(Rect map)
        {
            DrawTrail(map, directTrail, BrownTrail, route.PlannedTrail == PrototypeRoute.Trail.Direct ? 5f : 3f);
            DrawTrail(map, gentleTrail, BlueTrail, route.PlannedTrail == PrototypeRoute.Trail.Gentle ? 5f : 3f);
            Vector2 previous = Project(trace.Peek(), map);
            foreach (Vector2 point in trace)
            {
                Vector2 next = Project(point, map);
                DrawLine(previous, next, 1.5f, WalkedTrail);
                previous = next;
            }

            DrawWaypoint(map, directTrail[0], "Trạm nghỉ", WalkedTrail);
            if (junctionPoint.HasValue)
            {
                DrawWaypoint(map, junctionPoint.Value, "Ngã rẽ", JunctionColor, 6f);
            }
            DrawWaypoint(map, directTrail[^1], "Đài ngắm", LookoutColor);
            GUI.Label(new Rect(12f, 8f, 40f, 23f), "Bắc ↑");

            Vector2 position = ToGroundPoint(walker.transform.position);
            if (!mapBounds.Contains(position))
            {
                GUI.Label(new Rect(11f, map.height - 27f, map.width - 22f, 22f), "Bạn đã ra ngoài bản đồ");
                return;
            }
            Vector2 center = Project(position, map);
            Vector3 facing = orbitCamera.Heading * Vector3.forward;
            Vector2 forward = new(facing.x, -facing.z);
            Vector2 side = new(-forward.y, forward.x);
            Vector2 tip = center + forward * 10f;
            DrawRect(new Rect(center.x - 3f, center.y - 3f, 6f, 6f), PlayerColor);
            DrawLine(center, tip, 2f, PlayerColor);
            DrawLine(tip, center + forward * 4f + side * 4f, 2f, PlayerColor);
            DrawLine(tip, center + forward * 4f - side * 4f, 2f, PlayerColor);
        }

        private void DrawTrail(Rect map, Vector3[] trail, Color color, float thickness)
        {
            for (int i = 1; i < trail.Length; i++)
            {
                DrawLine(Project(ToGroundPoint(trail[i - 1]), map), Project(ToGroundPoint(trail[i]), map), thickness, color);
            }
        }

        private void DrawWaypoint(Rect map, Vector3 worldPoint, string label, Color color, float markerSize = 8f)
        {
            Vector2 point = Project(ToGroundPoint(worldPoint), map);
            float half = markerSize * 0.5f;
            DrawRect(new Rect(point.x - half, point.y - half, markerSize, markerSize), color);
            float labelX = point.x >= 76f ? point.x - 72f : point.x + half + 4f;
            labelX = Mathf.Clamp(labelX, 4f, Mathf.Max(4f, map.width - 70f));
            float labelY = Mathf.Clamp(point.y - 11f, 2f, Mathf.Max(2f, map.height - 22f));
            GUI.Label(new Rect(labelX, labelY, 68f, 22f), label);
        }

        private static void DrawLegend(float x, float y, Color color, string label)
        {
            DrawRect(new Rect(x, y + 9f, 12f, 3f), color);
            GUI.Label(new Rect(x + 17f, y, 52f, 21f), label);
        }

        private static void DrawLine(Vector2 start, Vector2 end, float thickness, Color color)
        {
            Vector2 span = end - start;
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg, start);
            DrawRect(new Rect(start.x, start.y - thickness * 0.5f, span.magnitude, thickness), color);
            GUI.matrix = previous;
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private Vector2 Project(Vector2 position, Rect rect)
        {
            return new Vector2(
                rect.x + (position.x - mapBounds.xMin) / mapBounds.width * rect.width,
                rect.y + (mapBounds.yMax - position.y) / mapBounds.height * rect.height);
        }

        private static Vector2 ToGroundPoint(Vector3 position) => new(position.x, position.z);

        private static bool DefaultWaterSampler(float x, float z)
        {
            return Mathf.Abs(x - PrototypeLandscape.CreekX(z)) <= 2.2f;
        }

        private Texture2D CreateReliefMap()
        {
            int size = applyHillshade ? 160 : 128;
            var pixels = new Color32[size * size];
            var low = new Color(0.14f, 0.26f, 0.23f);
            var high = new Color(0.37f, 0.47f, 0.32f);
            var contour = new Color(0.47f, 0.56f, 0.41f);
            var water = new Color(0.20f, 0.43f, 0.54f);
            float sampleStepX = mapBounds.width / size;
            float sampleStepZ = mapBounds.height / size;
            for (int row = 0; row < size; row++)
            {
                float z = Mathf.Lerp(mapBounds.yMin, mapBounds.yMax, (row + 0.5f) / size);
                for (int column = 0; column < size; column++)
                {
                    float x = Mathf.Lerp(mapBounds.xMin, mapBounds.xMax, (column + 0.5f) / size);
                    float height = heightSampler(x, z);
                    Color color = Color.Lerp(low, high, Mathf.InverseLerp(reliefMinHeight, reliefMaxHeight, height));
                    if (applyHillshade)
                    {
                        float dx = (heightSampler(x + sampleStepX, z) - heightSampler(x - sampleStepX, z)) / (2f * sampleStepX);
                        float dz = (heightSampler(x, z + sampleStepZ) - heightSampler(x, z - sampleStepZ)) / (2f * sampleStepZ);
                        Vector3 normal = new Vector3(-dx, 1f, -dz).normalized;
                        float shade = Mathf.Clamp(Vector3.Dot(normal, new Vector3(-0.45f, 0.78f, 0.43f).normalized), 0.62f, 1.18f);
                        color = new Color(
                            Mathf.Clamp01(color.r * shade),
                            Mathf.Clamp01(color.g * shade),
                            Mathf.Clamp01(color.b * shade),
                            1f);
                    }
                    float contourBand = Mathf.Max(0.10f, contourInterval * 0.08f);
                    if (height > reliefMinHeight + 1.3f && Mathf.Repeat(height - reliefMinHeight, contourInterval) < contourBand)
                    {
                        color = Color.Lerp(color, contour, 0.65f);
                    }
                    if (waterSampler != null && waterSampler(x, z))
                    {
                        color = water;
                    }
                    pixels[row * size + column] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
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
