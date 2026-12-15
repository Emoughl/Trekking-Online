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

        private const string GoalText = "Walk to the golden lookout marker.";
        private const string ReturnText = "Lookout reached. Return to the white trailhead marker.";
        private const string CompleteText = "Round trip complete. Press R for another walk.";
        private const string ControlsText = "WASD / arrows   Right-drag camera";

        private PrototypeWalker walker;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;

        private void Start()
        {
            fieldMap = GetComponent<PrototypeFieldMap>();
            survival = GetComponent<PrototypeSurvival>();
        }

        private Bounds trailhead;
        private Bounds destination;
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

        public Trail PlannedTrail { get; private set; }
        public Trail OutboundTrail { get; private set; }
        public Trail ReturnTrail { get; private set; }
        public bool ReachedDestination { get; private set; }
        public bool ReturnedToTrailhead { get; private set; }
        public float HorizontalDistance { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public float RoundTripDistance => HorizontalDistance + returnDistance;
        public double RoundTripElapsedSeconds { get; private set; }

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
                    RecordCompletedJourney();
                }
                return;
            }

            if (!startedAt.HasValue && distance > 0.001f)
            {
                startedAt = Time.timeAsDouble - Time.deltaTime;
            }

            if (startedAt.HasValue)
            {
                OutboundTrail |= TrailAt(position);
                HorizontalDistance += distance;
                ElapsedSeconds = Time.timeAsDouble - startedAt.Value;
            }

            if (destination.Contains(position))
            {
                ReachedDestination = true;
            }
        }

        private void OnGUI()
        {
            bool mapOpen = fieldMap != null && fieldMap.IsOpen;
            // The map repeats the current goal. Leave room for condition data on short screens.
            if (mapOpen && survival != null && (survival.IsConditionPanelOpen || Screen.height < 460)) return;
            float reserved = mapOpen ? 445f : PrototypeHud.StatusWidth;
            float width = Mathf.Min(445f, Screen.width - reserved - 3f * PrototypeHud.Margin);
            if (mapOpen && width < 285f) return;
            GUILayout.BeginArea(new Rect(12f, 12f, width, 245f));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(ReturnedToTrailhead ? CompleteText : ReachedDestination ? ReturnText : GoalText);
            if (!startedAt.HasValue)
            {
                GUILayout.Label("Plan a trail before leaving   1 Brown / 2 Blue");
            }
            GUILayout.Label($"Plan   {DescribeTrail(PlannedTrail, "Free choice")}");
            GUILayout.Label($"Outbound   {DescribeTrail(OutboundTrail, "Unmarked")}   {FormatResult(ElapsedSeconds, HorizontalDistance)}");
            if (ReturnedToTrailhead)
            {
                GUILayout.Label($"Return   {DescribeTrail(ReturnTrail, "Unmarked")}");
                GUILayout.Label($"Round trip   {FormatResult(RoundTripElapsedSeconds, RoundTripDistance)}");
            }
            if (lastCompletedJourney != null && !ReturnedToTrailhead)
            {
                GUILayout.Label(lastCompletedJourney);
            }
            if (previousResult != null)
            {
                GUILayout.Label(previousResult);
            }
            if (lastDirectOutbound != null)
            {
                GUILayout.Label(lastDirectOutbound);
            }
            if (lastGentleOutbound != null)
            {
                GUILayout.Label(lastGentleOutbound);
            }
            GUILayout.Label(ControlsText);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void ResetRoute()
        {
            if (ReachedDestination)
            {
                previousResult = $"Previous outbound   {FormatResult(ElapsedSeconds, HorizontalDistance)}";
            }
            ReachedDestination = false;
            ReturnedToTrailhead = false;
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
            lastCompletedJourney = $"Previous round trip   {FormatResult(RoundTripElapsedSeconds, RoundTripDistance)}";
            string outbound = FormatResult(ElapsedSeconds, HorizontalDistance);
            switch (OutboundTrail)
            {
                case Trail.Direct:
                    lastDirectOutbound = $"Last brown outbound   {outbound}";
                    break;
                case Trail.Gentle:
                    lastGentleOutbound = $"Last blue outbound   {outbound}";
                    break;
            }
        }

        private static string DescribeTrail(Trail trail, string emptyLabel)
        {
            return trail switch
            {
                Trail.Direct => "Brown / direct",
                Trail.Gentle => "Blue / gentle",
                Trail.Mixed => "Brown and blue",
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
            return $"Time {elapsedSeconds:F1} s   Distance {horizontalDistance:F1} m";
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
