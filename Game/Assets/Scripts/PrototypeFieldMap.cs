using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeFieldMap : MonoBehaviour
    {
        private static readonly Rect MapBounds = new(-18f, -17f, 52f, 48f);
        private static readonly Color PanelColor = new(0.10f, 0.16f, 0.14f, 0.96f);
        private static readonly Color BrownTrail = new(0.79f, 0.44f, 0.20f);
        private static readonly Color BlueTrail = new(0.27f, 0.68f, 0.92f);
        private static readonly Color WalkedTrail = new(0.99f, 0.96f, 0.84f);
        private static readonly Color LookoutColor = new(1f, 0.79f, 0.25f);
        private static readonly Color PlayerColor = new(0.26f, 0.94f, 0.72f);
        private const int MaxTracePoints = 512;
        private const float TraceSampleDistance = 0.45f;

        private readonly Queue<Vector2> trace = new();
        private Vector3[] directTrail;
        private Vector3[] gentleTrail;
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeRoute route;
        private Vector2 lastTracePoint;
        private Texture2D reliefMap;
        private GUIStyle titleStyle;

        public bool IsOpen { get; private set; }
        public int TracePointCount => trace.Count;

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

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                IsOpen = !IsOpen;
            }
        }

        private void LateUpdate()
        {
            Vector2 point = ToGroundPoint(walker.transform.position);
            if (route.ReturnedToTrailhead || (point - lastTracePoint).sqrMagnitude < TraceSampleDistance * TraceSampleDistance)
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

            const float gutter = 12f;
            float width = Mathf.Min(445f, Mathf.Min(Screen.width - 2f * gutter,
                (Screen.height - 120f) * MapBounds.width / MapBounds.height));
            if (width < 120f)
            {
                return;
            }
            float height = width * MapBounds.height / MapBounds.width;
            float left = Screen.width - width - gutter;
            Rect panel = new(left, gutter, width, height + 96f);
            int previousDepth = GUI.depth;
            GUI.depth = -10;
            DrawRect(panel, PanelColor);
            GUI.Label(new Rect(left + 10f, 17f, width - 20f, 24f), "Field map", titleStyle);
            GUI.Label(new Rect(panel.xMax - 84f, 19f, 76f, 22f), "M  close");

            Rect map = new(left, 48f, width, height);
            GUI.DrawTexture(map, reliefMap);
            GUI.BeginGroup(map);
            Rect localMap = new(0f, 0f, width, height);
            DrawCourse(localMap);
            GUI.EndGroup();

            float footer = map.yMax + 5f;
            DrawLegend(left + 10f, footer, BrownTrail, "Brown");
            DrawLegend(left + 80f, footer, BlueTrail, "Blue");
            DrawLegend(left + 137f, footer, WalkedTrail, "Walked");
            string goal = route.ReturnedToTrailhead ? "Round trip complete" : route.ReachedDestination ? "Goal  White trailhead" : "Goal  Golden lookout";
            GUI.Label(new Rect(left + 10f, footer + 21f, width - 20f, 20f), goal);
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

            DrawWaypoint(map, directTrail[0], "Trailhead", WalkedTrail);
            DrawWaypoint(map, directTrail[^1], "Lookout", LookoutColor);
            GUI.Label(new Rect(12f, 8f, 40f, 23f), "N ↑");

            Vector2 position = ToGroundPoint(walker.transform.position);
            if (!MapBounds.Contains(position))
            {
                GUI.Label(new Rect(11f, map.height - 27f, map.width - 22f, 22f), "You are outside the map");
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

        private static void DrawTrail(Rect map, Vector3[] trail, Color color, float thickness)
        {
            for (int i = 1; i < trail.Length; i++)
            {
                DrawLine(Project(ToGroundPoint(trail[i - 1]), map), Project(ToGroundPoint(trail[i]), map), thickness, color);
            }
        }

        private static void DrawWaypoint(Rect map, Vector3 worldPoint, string label, Color color)
        {
            Vector2 point = Project(ToGroundPoint(worldPoint), map);
            DrawRect(new Rect(point.x - 4f, point.y - 4f, 8f, 8f), color);
            GUI.Label(new Rect(point.x - 72f, point.y - 11f, 68f, 22f), label);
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

        private static Vector2 Project(Vector2 position, Rect rect)
        {
            return new Vector2(
                rect.x + (position.x - MapBounds.xMin) / MapBounds.width * rect.width,
                rect.y + (MapBounds.yMax - position.y) / MapBounds.height * rect.height);
        }

        private static Vector2 ToGroundPoint(Vector3 position) => new(position.x, position.z);

        private static Texture2D CreateReliefMap()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            var low = new Color(0.14f, 0.26f, 0.23f);
            var high = new Color(0.37f, 0.47f, 0.32f);
            var contour = new Color(0.45f, 0.54f, 0.39f);
            var water = new Color(0.20f, 0.43f, 0.54f);
            for (int row = 0; row < size; row++)
            {
                float z = Mathf.Lerp(MapBounds.yMin, MapBounds.yMax, (row + 0.5f) / size);
                for (int column = 0; column < size; column++)
                {
                    float x = Mathf.Lerp(MapBounds.xMin, MapBounds.xMax, (column + 0.5f) / size);
                    float height = PrototypeLandscape.GroundHeight(x, z);
                    Color color = Color.Lerp(low, high, Mathf.InverseLerp(-4f, 10f, height));
                    if (height > -2.7f && Mathf.Repeat(height, 1.5f) < 0.12f)
                    {
                        color = contour;
                    }
                    if (Mathf.Abs(x - PrototypeLandscape.CreekX(z)) <= 2.2f)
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
