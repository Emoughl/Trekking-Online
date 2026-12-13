using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-20)]
    public sealed class PrototypeControls : MonoBehaviour
    {
        private const float DefaultButtonWidth = 120f;
        private const float CompactButtonWidth = 104f;
        private const float Height = 32f;
        private const float Margin = 12f;
        private const float Gap = 6f;

        private PrototypeWalker walker;
        private PrototypeFieldMap fieldMap;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeSurvival survival;
        private bool extendedControls;

        private Keyboard activeKeyboard;
        private string keyboardLayout;
        private KeyControl mapKey;
        private KeyControl resetKey;
        private KeyControl forwardKey;
        private KeyControl backwardKey;
        private KeyControl leftKey;
        private KeyControl rightKey;
        private KeyControl viewKey;
        private KeyControl restKey;
        private KeyControl drinkKey;
        private KeyControl conditionKey;

        public Vector2 Movement { get; private set; }
        public bool RunHeld { get; private set; }
        public bool SlowWalkHeld { get; private set; }

        public void Initialize(PrototypeWalker player, PrototypeFieldMap map)
        {
            walker = player;
            fieldMap = map;
        }

        public void EnableExtendedControls(PrototypeOrbitCamera camera, PrototypeSurvival survivalSystem)
        {
            orbitCamera = camera;
            survival = survivalSystem;
            extendedControls = true;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            RefreshBindings(keyboard);

            Mouse mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 pointer = clicked ? mouse.position.ReadValue() : Vector2.zero;
            pointer.y = Screen.height - pointer.y;

            bool mapShortcut = keyboard != null && (mapKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame);
            bool resetShortcut = keyboard != null && (resetKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame);
            if (mapShortcut || (clicked && ButtonRect(0).Contains(pointer)))
            {
                fieldMap.Toggle();
                ClearMotionInputs();
                return;
            }
            if (resetShortcut || (clicked && ButtonRect(1).Contains(pointer)))
            {
                walker.ResetPosition();
                ClearMotionInputs();
                return;
            }

            if (extendedControls)
            {
                bool viewShortcut = keyboard != null && viewKey != null && viewKey.wasPressedThisFrame;
                if (orbitCamera != null && (viewShortcut || (clicked && ButtonRect(2).Contains(pointer))))
                {
                    orbitCamera.TogglePerspective();
                }

                bool restShortcut = keyboard != null && restKey != null && restKey.wasPressedThisFrame;
                if (survival != null && (restShortcut || (clicked && ButtonRect(3).Contains(pointer))))
                {
                    survival.ToggleRest();
                }

                bool drinkShortcut = keyboard != null && drinkKey != null && drinkKey.wasPressedThisFrame;
                if (survival != null && (drinkShortcut || (clicked && ButtonRect(4).Contains(pointer))))
                {
                    survival.DrinkOrRefill();
                }

                bool conditionShortcut = keyboard != null && conditionKey != null && conditionKey.wasPressedThisFrame;
                if (survival != null && (conditionShortcut || (clicked && ButtonRect(5).Contains(pointer))))
                {
                    survival.ToggleConditionPanel();
                }
            }

            if (keyboard == null)
            {
                ClearMotionInputs();
                return;
            }

            Movement = ReadMovement(keyboard);
            RunHeld = extendedControls && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            SlowWalkHeld = extendedControls && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
        }

        private void ClearMotionInputs()
        {
            Movement = Vector2.zero;
            RunHeld = false;
            SlowWalkHeld = false;
        }

        private void RefreshBindings(Keyboard keyboard)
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
                return;
            }

            mapKey = keyboard.FindKeyOnCurrentKeyboardLayout("m") ?? keyboard.mKey;
            resetKey = keyboard.FindKeyOnCurrentKeyboardLayout("r") ?? keyboard.rKey;
            forwardKey = keyboard.FindKeyOnCurrentKeyboardLayout("w") ?? keyboard.wKey;
            backwardKey = keyboard.FindKeyOnCurrentKeyboardLayout("s") ?? keyboard.sKey;
            leftKey = keyboard.FindKeyOnCurrentKeyboardLayout("a") ?? keyboard.aKey;
            rightKey = keyboard.FindKeyOnCurrentKeyboardLayout("d") ?? keyboard.dKey;
            viewKey = keyboard.FindKeyOnCurrentKeyboardLayout("v") ?? keyboard.vKey;
            restKey = keyboard.FindKeyOnCurrentKeyboardLayout("e") ?? keyboard.eKey;
            drinkKey = keyboard.FindKeyOnCurrentKeyboardLayout("f") ?? keyboard.fKey;
            conditionKey = keyboard.FindKeyOnCurrentKeyboardLayout("c") ?? keyboard.cKey;
        }

        private Vector2 ReadMovement(Keyboard keyboard)
        {
            bool right = AxisPressed(rightKey, keyboard.rightArrowKey);
            bool left = AxisPressed(leftKey, keyboard.leftArrowKey);
            bool forward = AxisPressed(forwardKey, keyboard.upArrowKey);
            bool backward = AxisPressed(backwardKey, keyboard.downArrowKey);
            return Vector2.ClampMagnitude(new Vector2((right ? 1 : 0) - (left ? 1 : 0), (forward ? 1 : 0) - (backward ? 1 : 0)), 1f);
        }

        private bool AxisPressed(KeyControl letter, KeyControl arrow)
        {
            return IsMovementKeyDown(letter) || IsMovementKeyDown(arrow);
        }

        private bool IsMovementKeyDown(KeyControl key)
        {
            if (key == null || key == mapKey || key == resetKey)
            {
                return false;
            }
            if (extendedControls && (key == viewKey || key == restKey || key == drinkKey || key == conditionKey))
            {
                return false;
            }
            return key.isPressed;
        }

        private Rect ButtonRect(int index)
        {
            float width = extendedControls ? CompactButtonWidth : DefaultButtonWidth;
            return new Rect(Margin + index * (width + Gap), Screen.height - Height - Margin, width, Height);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || fieldMap == null)
            {
                return;
            }

            GUI.Box(ButtonRect(0), fieldMap.IsOpen ? "Close map  M" : (extendedControls ? "Map  M / Tab" : "Map  M / Tab"), GUI.skin.button);
            GUI.Box(ButtonRect(1), "Reset  R", GUI.skin.button);

            if (!extendedControls)
            {
                return;
            }

            if (orbitCamera != null)
            {
                GUI.Box(ButtonRect(2), orbitCamera.IsFirstPerson ? "3rd View  V" : "1st View  V", GUI.skin.button);
            }
            if (survival != null)
            {
                GUI.Box(ButtonRect(3), survival.IsResting ? "Stand  E" : "Rest  E", GUI.skin.button);
                string drinkLabel = survival.CanRefillWater ? "Refill  F" : $"Drink ({survival.WaterSips}) F";
                GUI.Box(ButtonRect(4), drinkLabel, GUI.skin.button);
                GUI.Box(ButtonRect(5), survival.IsConditionPanelOpen ? "Hide  C" : "Status  C", GUI.skin.button);
            }
        }
    }
}
