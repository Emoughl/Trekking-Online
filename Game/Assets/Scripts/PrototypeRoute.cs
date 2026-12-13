using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeRoute : MonoBehaviour
    {
        private const string GoalText = "Take the brown or blue trail to the golden marker.";
        private const string ReturnText = "Lookout reached. Return to the white trailhead marker.";
        private const string CompleteText = "Round trip complete. Press R for another walk.";
        private const string ControlsText = "WASD / arrows   Right-drag camera   R reset";

        private PrototypeWalker walker;
        private Bounds trailhead;
        private Bounds destination;
        private Vector3 previousPosition;
        private double? startedAt;
        private string previousResult;
        private float returnDistance;

        public bool ReachedDestination { get; private set; }
        public bool ReturnedToTrailhead { get; private set; }
        public float HorizontalDistance { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public float RoundTripDistance => HorizontalDistance + returnDistance;
        public double RoundTripElapsedSeconds { get; private set; }

        public void Initialize(PrototypeWalker player, Vector3 trailheadCenter, Vector3 destinationCenter)
        {
            walker = player;
            trailhead = CreateArrivalBounds(trailheadCenter);
            destination = CreateArrivalBounds(destinationCenter);
            walker.Respawned += ResetRoute;
            ResetRoute();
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
                returnDistance += distance;
                if (trailhead.Contains(position))
                {
                    RoundTripElapsedSeconds = Time.timeAsDouble - startedAt.GetValueOrDefault(Time.timeAsDouble);
                    ReturnedToTrailhead = true;
                }
                return;
            }

            if (!startedAt.HasValue && distance > 0.001f)
            {
                startedAt = Time.timeAsDouble - Time.deltaTime;
            }

            if (startedAt.HasValue)
            {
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
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(Screen.width - 24f, 420f), 122f), GUI.skin.box);
            GUILayout.Label(ReturnedToTrailhead ? CompleteText : ReachedDestination ? ReturnText : GoalText);
            GUILayout.Label($"Outbound   {FormatResult(ElapsedSeconds, HorizontalDistance)}");
            if (ReturnedToTrailhead)
            {
                GUILayout.Label($"Round trip   {FormatResult(RoundTripElapsedSeconds, RoundTripDistance)}");
            }
            if (previousResult != null)
            {
                GUILayout.Label(previousResult);
            }
            GUILayout.Label(ControlsText);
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
            previousPosition = walker.transform.position;
            startedAt = null;
            HorizontalDistance = 0f;
            ElapsedSeconds = 0;
            returnDistance = 0f;
            RoundTripElapsedSeconds = 0;
        }

        private static Bounds CreateArrivalBounds(Vector3 groundCenter)
        {
            return new Bounds(groundCenter + Vector3.up * 0.2f, new Vector3(2.4f, 0.8f, 2.4f));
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
