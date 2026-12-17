using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    // Raised-wrist GPS (T). Raising the left wrist forces the first-person view without turning the camera, hides the
    // normal HUD (urgent condition warnings and the close hint stay) and shows the same readings as the G watch: one
    // GPS, one active route, one World Clock, read from PrototypeGpsWatch, never recalculated here.
    // T or Esc lowers the wrist and puts back the view the player had: 1P or 3P, heading and pitch. Nothing here changes
    // or saves the N minimap, compass, H fold or G choices, so they come back exactly as they were (N off included).
    // Opening is refused, and an open wrist is lowered, while the hiker is falling (no ground contact for
    // FallSecondsThreshold). There is no climb state in the prototype yet, so climbing is not handled.
    // What is drawn is a replaceable temporary view (PrototypeWristGpsView); a 3D wrist asset can listen to OpenChanged
    // and read the same properties instead.
    [DefaultExecutionOrder(-30)]
    public sealed class PrototypeWristGps : MonoBehaviour
    {
        public const float FallSecondsThreshold = .25f;
        public const string FallingRefusedNotice = "Đang rơi, chưa xem đồng hồ được";
        public const string FallingClosedNotice = "Đang rơi, đã hạ tay";

        public enum CloseReason
        {
            None,
            ToggleKey,
            Escape,
            Falling,
            Respawn,
            Disabled
        }

        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeGpsWatch watch;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;

        private Keyboard activeKeyboard;
        private string keyboardLayout;
        private KeyControl toggleKey;

        private bool savedFirstPerson;
        private float savedYaw;
        private float savedPitch;
        private int escapeConsumedFrame = -1;

        public bool IsOpen { get; private set; }
        public bool ToggleKeyBound => toggleKey != null;
        public CloseReason LastCloseReason { get; private set; }
        public int OpenCount { get; private set; }
        public int RefusedCount { get; private set; }
        // The view that will be put back on close (valid while open).
        public bool SavedFirstPerson => savedFirstPerson;
        public float SavedYaw => savedYaw;
        // True during the frame in which Esc lowered the wrist; no other Esc handler (U panel, a future pause) may act on it.
        public bool ConsumedEscapeThisFrame => escapeConsumedFrame == Time.frameCount;

        public event Action<bool> OpenChanged;

        // Shared readings for whichever view is shown (temporary IMGUI or a later 3D wrist asset).
        public PrototypeGpsWatch Watch => watch;
        public Camera ViewCamera => orbitCamera != null ? orbitCamera.GetComponent<Camera>() : null;
        public PrototypeSurvival Survival => survival;
        public string UrgentAlert => survival != null ? survival.UrgentAlert : null;

        public void Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeGpsWatch gpsWatch,
            PrototypeFieldMap map, PrototypeSurvival survivalSystem)
        {
            if (walker != null)
            {
                walker.Respawned -= HandleRespawned;
            }
            walker = player;
            orbitCamera = camera;
            watch = gpsWatch;
            fieldMap = map;
            survival = survivalSystem;
            if (walker != null)
            {
                walker.Respawned += HandleRespawned;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            RefreshBinding(keyboard);
            if (walker == null || orbitCamera == null)
            {
                return;
            }

            bool toggle = toggleKey != null && toggleKey.wasPressedThisFrame;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;

            if (IsOpen)
            {
                // Falling takes precedence over any key this frame; then Esc, then T. One press closes once.
                if (walker.AirborneSeconds >= FallSecondsThreshold)
                {
                    Close(CloseReason.Falling, restoreView: true);
                    survival?.ShowHudNotice(FallingClosedNotice);
                    return;
                }
                if (escape)
                {
                    escapeConsumedFrame = Time.frameCount;
                    Close(CloseReason.Escape, restoreView: true);
                }
                else if (toggle)
                {
                    Close(CloseReason.ToggleKey, restoreView: true);
                }
                return;
            }

            // T together with Esc does not raise the wrist: Esc is left to whatever else it closes.
            if (toggle && !escape)
            {
                TryOpen();
            }
        }

        public bool TryOpen()
        {
            if (IsOpen || walker == null || orbitCamera == null || PrototypeHud.LookoutPhotoOwnsInput)
            {
                return false;
            }
            if (walker.AirborneSeconds >= FallSecondsThreshold)
            {
                RefusedCount++;
                survival?.ShowHudNotice(FallingRefusedNotice);
                return false;
            }

            savedFirstPerson = orbitCamera.IsFirstPerson;
            savedYaw = orbitCamera.Yaw;
            savedPitch = orbitCamera.Pitch;

            // Transient overlays step aside (as J does for M and C). The journal and U panel close themselves on the flag.
            if (fieldMap != null && fieldMap.IsOpen) fieldMap.Toggle();
            if (survival != null && survival.IsConditionPanelOpen) survival.ToggleConditionPanel();

            IsOpen = true;
            OpenCount++;
            LastCloseReason = CloseReason.None;
            PrototypeHud.NormalHudSuppressed = true;
            if (watch != null) watch.ExternalReadoutActive = true;
            orbitCamera.SetWristView(true);
            // Perspective only: SetFirstPerson keeps yaw, so the heading does not change.
            orbitCamera.SetFirstPerson(true);
            OpenChanged?.Invoke(true);
            return true;
        }

        public void Close(CloseReason reason, bool restoreView)
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;
            LastCloseReason = reason;
            PrototypeHud.NormalHudSuppressed = false;
            if (watch != null) watch.ExternalReadoutActive = false;
            if (orbitCamera != null)
            {
                orbitCamera.SetWristView(false);
                if (restoreView)
                {
                    orbitCamera.RestoreView(savedFirstPerson, savedYaw, savedPitch);
                }
                else
                {
                    orbitCamera.SetFirstPerson(savedFirstPerson);
                }
            }
            OpenChanged?.Invoke(false);
        }

        // R: the respawn already recentred the camera; keep that heading and only put back 1P/3P.
        private void HandleRespawned()
        {
            Close(CloseReason.Respawn, restoreView: false);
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

            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("t") ?? keyboard.tKey;
            // Never bind T over an existing movement, HUD or system key (same guard style as G, J, N, U).
            KeyControl[] taken =
            {
                Find("w", keyboard.wKey), Find("a", keyboard.aKey), Find("s", keyboard.sKey), Find("d", keyboard.dKey),
                Find("m", keyboard.mKey), Find("r", keyboard.rKey), Find("v", keyboard.vKey), Find("e", keyboard.eKey),
                Find("f", keyboard.fKey), Find("c", keyboard.cKey), Find("g", keyboard.gKey), Find("j", keyboard.jKey),
                Find("h", keyboard.hKey), Find("n", keyboard.nKey), Find("o", keyboard.oKey), Find("u", keyboard.uKey),
                keyboard.tabKey, keyboard.escapeKey, keyboard.backspaceKey
            };
            toggleKey = candidate;
            foreach (KeyControl key in taken)
            {
                if (candidate == null || candidate == key)
                {
                    toggleKey = null;
                    break;
                }
            }

            KeyControl Find(string character, KeyControl fallback) => keyboard.FindKeyOnCurrentKeyboardLayout(character) ?? fallback;
        }

        private void OnDisable()
        {
            Close(CloseReason.Disabled, restoreView: true);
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
