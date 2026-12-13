using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeRoute : MonoBehaviour
    {
        private const string GoalText = "Take the brown or blue trail to the golden marker.";
        private const string CompleteText = "Lookout reached. Press R to walk the route again.";
        private const string ControlsText = "WASD / arrows   Right-drag camera   R reset";

        private PrototypeWalker walker;
        private Bounds destination;
        private Vector3 previousPosition;
        private double? startedAt;
        private string previousResult;

        public bool ReachedDestination { get; private set; }
        public float HorizontalDistance { get; private set; }
        public double ElapsedSeconds { get; private set; }

        public void Initialize(PrototypeWalker player, Vector3 destinationCenter)
        {
            walker = player;
            destination = new Bounds(destinationCenter + Vector3.up * 0.2f, new Vector3(2.4f, 0.8f, 2.4f));
            walker.Respawned += ResetRoute;
            ResetRoute();
        }

        private void LateUpdate()
        {
            if (ReachedDestination || walker == null)
            {
                return;
            }

            Vector3 position = walker.transform.position;
            Vector3 step = position - previousPosition;
            previousPosition = position;
            step.y = 0f;
            float distance = step.magnitude;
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
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(Screen.width - 24f, 390f), 100f), GUI.skin.box);
            GUILayout.Label(ReachedDestination ? CompleteText : GoalText);
            GUILayout.Label(FormatResult());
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
                previousResult = $"Previous walk   {FormatResult()}";
            }
            ReachedDestination = false;
            previousPosition = walker.transform.position;
            startedAt = null;
            HorizontalDistance = 0f;
            ElapsedSeconds = 0;
        }

        private string FormatResult()
        {
            return $"Time {ElapsedSeconds:F1} s   Distance {HorizontalDistance:F1} m";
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
