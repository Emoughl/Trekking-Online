using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeRoute : MonoBehaviour
    {
        [Flags]
        public enum Trail
        {
            None = 0,
            Direct = 1,
            Gentle = 2,
            Mixed = Direct | Gentle
        }

        private GUIStyle heading;
        private GUIStyle caption;
        private GUIStyle line;

        private PrototypeWalker walker;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;

        private void Start()
        {
            fieldMap = GetComponent<PrototypeFieldMap>();
            survival = GetComponent<PrototypeSurvival>();
        }

        private Bounds trailhead;
        private Bounds junction;
        private Bounds destination;
        private bool hasJunctionCheckpoint;
        private Bounds directSection;
        private Bounds gentleSection;
        private Vector3[] directCorridor;
        private Vector3[] gentleCorridor;
        private float corridorHalfWidth;
        private Vector3 previousPosition;
        private double? startedAt;
        private string previousResult;
        private string lastCompletedJourney;
        private string lastDirectOutbound;
        private string lastGentleOutbound;
        private float returnDistance;

        public event Action JourneyCompleted;

        public Trail PlannedTrail { get; private set; }
        public Trail OutboundTrail { get; private set; }
        public Trail ReturnTrail { get; private set; }
        public bool HasJunctionCheckpoint => hasJunctionCheckpoint;
        public bool ReachedJunction { get; private set; }
        public bool MissedJunctionAtLookout { get; private set; }
        public bool ReachedDestination { get; private set; }
        public bool ReturnedToTrailhead { get; private set; }
        public int CompletedCheckpoints { get; private set; }
        public int TotalCheckpoints => hasJunctionCheckpoint ? 3 : 2;
        public int CompletionCount { get; private set; }
        public float HorizontalDistance { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public float RoundTripDistance => HorizontalDistance + returnDistance;
        public double RoundTripElapsedSeconds { get; private set; }
        public string CurrentObjective => ReturnedToTrailhead ? "Đã về trạm nghỉ"
            : ReachedDestination ? "Quay về trạm nghỉ"
            : hasJunctionCheckpoint && !ReachedJunction ? "Qua ngã rẽ"
            : "Đến đài ngắm cảnh";

        public void SetTrailSections(Bounds direct, Bounds gentle)
        {
            directSection = direct;
            gentleSection = gentle;
            directCorridor = null;
            gentleCorridor = null;
        }

        public void SetTrailCorridors(Vector3[] directPoints, Vector3[] gentlePoints, float halfWidth)
        {
            directCorridor = directPoints;
            gentleCorridor = gentlePoints;
            corridorHalfWidth = Mathf.Max(0.5f, halfWidth);
        }

        public void SetJunctionCheckpoint(Vector3 junctionCenter, float halfExtent, float height)
        {
            junction = CreateArrivalBounds(junctionCenter, halfExtent, height);
            hasJunctionCheckpoint = true;
        }

        public void Initialize(PrototypeWalker player, Vector3 trailheadCenter, Vector3 destinationCenter)
        {
            Initialize(player, trailheadCenter, destinationCenter, 1.2f, 0.8f);
        }

        public void Initialize(PrototypeWalker player, Vector3 trailheadCenter, Vector3 destinationCenter,
            float arrivalHalfExtent, float arrivalHeight)
        {
            walker = player;
            trailhead = CreateArrivalBounds(trailheadCenter, arrivalHalfExtent, arrivalHeight);
            destination = CreateArrivalBounds(destinationCenter, arrivalHalfExtent, arrivalHeight);
            walker.Respawned += ResetRoute;
            ResetRoute();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (startedAt.HasValue || walker == null || !trailhead.Contains(walker.transform.position) || keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                PlannedTrail = Trail.Direct;
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                PlannedTrail = Trail.Gentle;
            }
        }

        private void LateUpdate()
        {
            if (ReturnedToTrailhead || walker == null)
            {
                return;
            }

            Vector3 position = walker.transform.position;
            Vector3 step = position - previousPosition;
            previousPosition = position;
            step.y = 0f;
            float distance = step.magnitude;

            if (ReachedDestination)
            {
                ReturnTrail |= TrailAt(position);
                returnDistance += distance;
                if (trailhead.Contains(position))
                {
                    RoundTripElapsedSeconds = Time.timeAsDouble - startedAt.GetValueOrDefault(Time.timeAsDouble);
                    ReturnedToTrailhead = true;
                    CompletedCheckpoints = TotalCheckpoints;
                    CompletionCount++;
                    RecordCompletedJourney();
                    JourneyCompleted?.Invoke();
                }
                return;
            }

            if (!startedAt.HasValue && (distance > 0.001f || !trailhead.Contains(position)))
            {
                startedAt = Time.timeAsDouble - Time.deltaTime;
            }

            if (startedAt.HasValue)
            {
                OutboundTrail |= TrailAt(position);
                HorizontalDistance += distance;
                ElapsedSeconds = Time.timeAsDouble - startedAt.Value;
            }

            if (hasJunctionCheckpoint && !ReachedJunction)
            {
                if (junction.Contains(position))
                {
                    ReachedJunction = true;
                    MissedJunctionAtLookout = false;
                    CompletedCheckpoints = 1;
                }
                else if (destination.Contains(position))
                {
                    MissedJunctionAtLookout = true;
                }
                return;
            }

            if (destination.Contains(position))
            {
                ReachedDestination = true;
                CompletedCheckpoints = hasJunctionCheckpoint ? 2 : 1;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            bool mapOpen = fieldMap != null && fieldMap.IsOpen;
            if (mapOpen && survival != null && (survival.IsConditionPanelOpen || Screen.height < 460)) return;
            float width = Mathf.Min(310f, Screen.width - (mapOpen ? 445f : PrototypeHud.StatusWidth) - 36f);
            if (width < 260f) return;

            heading ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            line ??= new GUIStyle(GUI.skin.label) { fontSize = 12 };
            caption ??= new GUIStyle(line) { fontSize = 11, fontStyle = FontStyle.Bold,
                normal = { textColor = PrototypeHud.Accent } };
            bool planning = !startedAt.HasValue;
            bool history = planning || ReturnedToTrailhead;
            bool showOrderHint = !planning && hasJunctionCheckpoint && !ReachedJunction && MissedJunctionAtLookout;
            int extras = (showOrderHint ? 1 : 0) + (history ? (previousResult != null ? 1 : 0) + (lastDirectOutbound != null ? 1 : 0)
                + (lastGentleOutbound != null ? 1 : 0) + (planning && lastCompletedJourney != null ? 1 : 0) : 0);
            float height = (planning || ReturnedToTrailhead ? 110f : 88f) + extras * 19f;
            Rect panel = new(12f, 12f, width, height);
            PrototypeHud.Fill(panel, PrototypeHud.Background);
            PrototypeHud.Fill(new Rect(panel.x, panel.y, 3f, panel.height), PrototypeHud.Accent);
            float y = 20f;
            void Row(string text, GUIStyle style, float h = 19f)
            {
                GUI.Label(new Rect(26f, y, width - 18f, h), text, style);
                y += h;
            }
            string stage = ReturnedToTrailhead ? "ĐÃ HOÀN THÀNH" : ReachedDestination ? "LƯỢT VỀ" :
                planning ? "THUNG LŨNG THÔNG" : "LƯỢT ĐI";
            string header = hasJunctionCheckpoint ? $"{stage}  ·  MỐC {CompletedCheckpoints}/{TotalCheckpoints}" : stage;
            Row(header, caption);
            Row(CurrentObjective, heading, 26f);
            if (planning)
            {
                Row(PlannedTrail == Trail.None ? "Chọn lối     1   Đường dốc     2   Đường thoải" :
                    $"Đã chọn {DescribeTrail(PlannedTrail, "")}     1 / 2   Đổi lối", line, 22f);
                Row("WASD  Di chuyển     Giữ chuột phải  Xoay", line);
            }
            else
            {
                Trail trail = ReachedDestination ? ReturnTrail : OutboundTrail;
                string label = DescribeTrail(trail, DescribeTrail(PlannedTrail, "Đường chung"));
                double elapsed = ReturnedToTrailhead ? RoundTripElapsedSeconds : Time.timeAsDouble - startedAt.Value;
                Row($"{label}    {FormatResult(elapsed, RoundTripDistance)}", line);
                if (showOrderHint) Row("Cần qua ngã rẽ trước khi lên đài", line);
                if (ReturnedToTrailhead) Row("Nhấn R để bắt đầu chuyến mới", line);
            }
            if (history)
            {
                if (planning && lastCompletedJourney != null) Row(lastCompletedJourney, line);
                if (previousResult != null) Row(previousResult, line);
                if (lastDirectOutbound != null) Row(lastDirectOutbound, line);
                if (lastGentleOutbound != null) Row(lastGentleOutbound, line);
            }
        }

        private void ResetRoute()
        {
            if (ReachedDestination)
            {
                previousResult = $"Lượt đi trước   {FormatResult(ElapsedSeconds, HorizontalDistance)}";
            }
            ReachedJunction = false;
            MissedJunctionAtLookout = false;
            ReachedDestination = false;
            ReturnedToTrailhead = false;
            CompletedCheckpoints = 0;
            PlannedTrail = Trail.None;
            OutboundTrail = Trail.None;
            ReturnTrail = Trail.None;
            previousPosition = walker.transform.position;
            startedAt = null;
            HorizontalDistance = 0f;
            ElapsedSeconds = 0;
            returnDistance = 0f;
            RoundTripElapsedSeconds = 0;
        }

        private Trail TrailAt(Vector3 position)
        {
            if (directCorridor != null || gentleCorridor != null)
            {
                if (IsWithinCorridor(position, directCorridor, corridorHalfWidth))
                {
                    return Trail.Direct;
                }
                return IsWithinCorridor(position, gentleCorridor, corridorHalfWidth) ? Trail.Gentle : Trail.None;
            }
            if (directSection.Contains(position))
            {
                return Trail.Direct;
            }
            return gentleSection.Contains(position) ? Trail.Gentle : Trail.None;
        }

        private static bool IsWithinCorridor(Vector3 position, Vector3[] points, float halfWidth)
        {
            if (points == null || points.Length < 2)
            {
                return false;
            }

            float maxDistanceSqr = halfWidth * halfWidth;
            Vector2 p = new(position.x, position.z);
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a3 = points[i - 1];
                Vector3 b3 = points[i];
                Vector2 a = new(a3.x, a3.z);
                Vector2 b = new(b3.x, b3.z);
                Vector2 ab = b - a;
                float lengthSqr = ab.sqrMagnitude;
                float t = lengthSqr > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr) : 0f;
                Vector2 closest = a + ab * t;
                if ((p - closest).sqrMagnitude <= maxDistanceSqr)
                {
                    float segmentY = Mathf.Lerp(a3.y, b3.y, t);
                    if (Mathf.Abs(position.y - segmentY) <= 3.5f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void RecordCompletedJourney()
        {
            lastCompletedJourney = $"Khứ hồi trước   {FormatResult(RoundTripElapsedSeconds, RoundTripDistance)}";
            string outbound = FormatResult(ElapsedSeconds, HorizontalDistance);
            switch (OutboundTrail)
            {
                case Trail.Direct:
                    lastDirectOutbound = $"Lối dốc lần trước   {outbound}";
                    break;
                case Trail.Gentle:
                    lastGentleOutbound = $"Lối thoải lần trước   {outbound}";
                    break;
            }
        }

        private static string DescribeTrail(Trail trail, string emptyLabel)
        {
            return trail switch
            {
                Trail.Direct => "Lối dốc",
                Trail.Gentle => "Lối thoải",
                Trail.Mixed => "Cả hai lối",
                _ => emptyLabel
            };
        }

        private static Bounds CreateArrivalBounds(Vector3 groundCenter, float halfExtent, float height)
        {
            return new Bounds(groundCenter + Vector3.up * (height * 0.25f),
                new Vector3(halfExtent * 2f, height, halfExtent * 2f));
        }

        private static string FormatResult(double elapsedSeconds, float horizontalDistance)
        {
            return $"{horizontalDistance:F0} m     {elapsedSeconds:F1} giây";
        }

        private void OnDestroy()
        {
            if (walker != null)
            {
                walker.Respawned -= ResetRoute;
            }
        }
    }
}
