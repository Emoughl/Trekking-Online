using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-20)]
    public sealed class PrototypeControls : MonoBehaviour
    {
        private const float Width = 120f;
        private const float Height = 32f;
        private const float Margin = 12f;

        private PrototypeWalker walker;
        private PrototypeFieldMap fieldMap;
        private Keyboard activeKeyboard;
        private string keyboardLayout;
        private KeyControl mapKey;
        private KeyControl resetKey;
        private KeyControl forwardKey;
        private KeyControl backwardKey;
        private KeyControl leftKey;
        private KeyControl rightKey;

        public Vector2 Movement { get; private set; }

        public void Initialize(PrototypeWalker player, PrototypeFieldMap map)
        {
            walker = player;
            fieldMap = map;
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
            if (mapShortcut || (clicked && MapButton.Contains(pointer)))
            {
                fieldMap.Toggle();
                Movement = Vector2.zero;
                return;
            }
            if (resetShortcut || (clicked && ResetButton.Contains(pointer)))
            {
                walker.ResetPosition();
                Movement = Vector2.zero;
                return;
            }

            Movement = keyboard == null ? Vector2.zero : ReadMovement(keyboard);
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
            return key != mapKey && key != resetKey && key.isPressed;
        }

        private static Rect MapButton => new(Margin, Screen.height - Height - Margin, Width, Height);
        private static Rect ResetButton => new(Margin + Width + 6f, Screen.height - Height - Margin, Width, Height);

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || fieldMap == null)
            {
                return;
            }
            GUI.Box(MapButton, fieldMap.IsOpen ? "Close map  M / Tab" : "Map  M / Tab", GUI.skin.button);
            GUI.Box(ResetButton, "Reset  R", GUI.skin.button);
        }
    }
}
