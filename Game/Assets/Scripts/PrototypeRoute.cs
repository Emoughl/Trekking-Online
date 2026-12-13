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

        public bool ReachedDestination { get; private set; }

        public void Initialize(PrototypeWalker player, Vector3 destinationCenter)
        {
            walker = player;
            destination = new Bounds(destinationCenter + Vector3.up * 0.2f, new Vector3(2.4f, 0.8f, 2.4f));
            walker.Respawned += ResetRoute;
        }

        private void Update()
        {
            if (!ReachedDestination && walker != null && destination.Contains(walker.transform.position))
            {
                ReachedDestination = true;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(Screen.width - 24f, 390f), 72f), GUI.skin.box);
            GUILayout.Label(ReachedDestination ? CompleteText : GoalText);
            GUILayout.Label(ControlsText);
            GUILayout.EndArea();
        }

        private void ResetRoute()
        {
            ReachedDestination = false;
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
