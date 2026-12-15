using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    [DefaultExecutionOrder(-20)]
    public sealed class PrototypeControls : MonoBehaviour
    {
        private GUIStyle actionLabel;
        private GUIStyle shortcutLabel;
        private GUIStyle countBadgeStyle;
        private GUIStyle cueStyle;
        private int cachedScaleKey;
        private GUIStyle guideHeading;
        private GUIStyle guideText;
        private PrototypeGpsWatch watch;
        private PrototypeRoute route;
        private PrototypeJournal journal;
        private Rect guideHeader;
        private bool guideFolded;
        private int flashedSlot = -1;
        private float flashUntil;
        public Rect GuideRect { get; private set; }

        private HudPreferencesStore hudPreferences;

        public string HudPreferencesPath => hudPreferences?.FilePath;
        public string HudPreferencesLoadStatus => hudPreferences?.LastLoadStatus;
        public int HudPreferencesSaveCount { get; private set; }
        public string LastHudPreferencesError { get; private set; }

        // N choice as remembered on disk and written back with every save. Applied to the field map only where N exists
        // (EnableExtendedControls), so a course without N never starts with a minimap it cannot bring back.
        private bool minimapPreference = true;

        // Loads the remembered HUD size, background opacity and minimap choice before the first HUD frame is drawn.
        private void Awake()
        {
            hudPreferences = new HudPreferencesStore(HudPreferencesStore.DefaultRoot);
            hudPreferences.Load(PrototypeHud.SizePresets, PrototypeHud.OpacityPresets, out int size, out int opacity, out minimapPreference);
            PrototypeHud.ApplySavedPresets(size, opacity);
            if (hudPreferences.LastLoadStatus == "unreadable" || hudPreferences.LastLoadStatus == "invalid"
                || hudPreferences.LastLoadStatus == "partial")
            {
                Debug.LogWarning($"HUD preferences: saved file was {hudPreferences.LastLoadStatus}; invalid values use defaults.");
            }
        }

        // Called only after the player actually changed a preset, never from drawing.
        private void SaveHudPreferences()
        {
            if (hudPreferences == null)
            {
                return;
            }
            if (hudPreferences.TrySave(PrototypeHud.SizePresets[PrototypeHud.SizeIndex],
                    PrototypeHud.OpacityPresets[PrototypeHud.OpacityIndex], minimapPreference, out string error))
            {
                HudPreferencesSaveCount++;
                LastHudPreferencesError = null;
            }
            else
            {
                LastHudPreferencesError = error;
                Debug.LogWarning($"HUD preferences could not be saved ({error}); the choice applies to this session only.");
            }
        }

        private void Start()
        {
            watch = GetComponent<PrototypeGpsWatch>();
            route = GetComponent<PrototypeRoute>();
            journal = GetComponent<PrototypeJournal>();
        }

        private void Flash(int index)
        {
            flashedSlot = index;
            flashUntil = Time.unscaledTime + .23f;
        }

        private PrototypeWalker walker;
        private PrototypeFieldMap fieldMap;
        private PrototypeOrbitCamera orbitCamera;
        private PrototypeSurvival survival;
        private bool extendedControls;

        public Rect DockRect { get; private set; }
        public bool LastHotbarTextClipped { get; private set; }
        public Rect RestCueRect { get; private set; }
        public string RestCueText { get; private set; }
        public int ActiveActionCount => extendedControls ? PrototypeHud.ActionCount : 2;
        public Rect GetActionSlotRect(int index) => ButtonRect(index);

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
        private KeyControl guideKey;
        private KeyControl opacityKey;
        private KeyControl minimapKey;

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
            fieldMap?.SetMinimapEnabled(minimapPreference);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            RefreshBindings(keyboard);

            Mouse mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 pointer = clicked ? mouse.position.ReadValue() : Vector2.zero;
            pointer.y = Screen.height - pointer.y;

            if (keyboard != null)
            {
                HandleHudSizeKeys(keyboard);
            }

            // N: show/hide only the small minimap, remembered between launches. Not a movement key; M/Tab/R stay as they are.
            // Saves the chosen state (also while the full map hides the minimap), only when N is pressed.
            if (extendedControls && keyboard != null && minimapKey != null && minimapKey.wasPressedThisFrame && fieldMap != null)
            {
                fieldMap.ToggleMinimap();
                minimapPreference = fieldMap.MinimapEnabled;
                SaveHudPreferences();
                survival?.ShowHudNotice(fieldMap.MinimapEnabled ? "Bản đồ nhỏ: Bật" : "Bản đồ nhỏ: Tắt · N để bật lại");
            }

            if (extendedControls && guideHeader.width > 0f && ((keyboard != null && guideKey != null && guideKey.wasPressedThisFrame)
                || (clicked && guideHeader.Contains(pointer))))
            {
                guideFolded = !guideFolded;
            }

            bool mapShortcut = keyboard != null && (mapKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame);
            bool resetShortcut = keyboard != null && (resetKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame);
            if (mapShortcut || (clicked && ButtonRect(0).Contains(pointer)))
            {
                Flash(0);
                fieldMap.Toggle();
                ClearMotionInputs();
                return;
            }
            if (resetShortcut || (clicked && ButtonRect(1).Contains(pointer)))
            {
                Flash(1);
                walker.ResetPosition();
                ClearMotionInputs();
                return;
            }

            if (extendedControls)
            {
                bool viewShortcut = keyboard != null && viewKey != null && viewKey.wasPressedThisFrame;
                if (orbitCamera != null && (viewShortcut || (clicked && ButtonRect(2).Contains(pointer))))
                {
                    Flash(2);
                    orbitCamera.TogglePerspective();
                }

                bool restShortcut = keyboard != null && restKey != null && restKey.wasPressedThisFrame;
                if (survival != null && (restShortcut || (clicked && ButtonRect(3).Contains(pointer))))
                {
                    Flash(3);
                    survival.ToggleRest();
                }

                bool drinkShortcut = keyboard != null && drinkKey != null && drinkKey.wasPressedThisFrame;
                if (survival != null && (drinkShortcut || (clicked && ButtonRect(4).Contains(pointer))))
                {
                    Flash(4);
                    survival.DrinkOrRefill();
                }

                bool conditionShortcut = keyboard != null && conditionKey != null && conditionKey.wasPressedThisFrame;
                if (survival != null && (conditionShortcut || (clicked && ButtonRect(5).Contains(pointer))))
                {
                    Flash(5);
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

        // HUD settings: O cycles panel background opacity; - smaller, = / + larger, 0 back to default size.
        private void HandleHudSizeKeys(Keyboard keyboard)
        {
            if (opacityKey != null && opacityKey.wasPressedThisFrame)
            {
                PrototypeHud.CycleOpacity();
                SaveHudPreferences();
                string hint = PrototypeHud.IsDefaultOpacity ? " (mặc định)" : " · O đổi tiếp, Đậm là mặc định";
                survival?.ShowHudNotice($"Nền HUD: {PrototypeHud.OpacityName} {PrototypeHud.OpacityPresets[PrototypeHud.OpacityIndex]}%{hint}");
            }

            bool smaller = keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame;
            bool larger = keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame;
            bool reset = keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame;
            if (!smaller && !larger && !reset)
            {
                return;
            }

            bool changed = reset ? PrototypeHud.ResetSize() : PrototypeHud.StepSize(larger ? 1 : -1);
            if (changed)
            {
                SaveHudPreferences();
            }
            if (survival == null)
            {
                return;
            }
            string limit = changed || reset ? "" : (larger ? " (lớn nhất)" : " (nhỏ nhất)");
            string back = PrototypeHud.IsDefaultSize ? "" : " · 0 về mặc định";
            survival.ShowHudNotice($"Cỡ HUD: {PrototypeHud.SizeName} {PrototypeHud.EffectiveSizePercent}%{limit}{back}");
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
            guideKey = keyboard.FindKeyOnCurrentKeyboardLayout("h") ?? keyboard.hKey;
            opacityKey = keyboard.FindKeyOnCurrentKeyboardLayout("o") ?? keyboard.oKey;
            if (opacityKey == mapKey || opacityKey == resetKey || opacityKey == viewKey || opacityKey == restKey
                || opacityKey == drinkKey || opacityKey == conditionKey || opacityKey == forwardKey || opacityKey == guideKey
                || opacityKey == backwardKey || opacityKey == leftKey || opacityKey == rightKey
                || opacityKey == keyboard.jKey || opacityKey == keyboard.gKey)
                opacityKey = null;
            minimapKey = keyboard.FindKeyOnCurrentKeyboardLayout("n") ?? keyboard.nKey;
            if (minimapKey == mapKey || minimapKey == resetKey || minimapKey == viewKey || minimapKey == restKey
                || minimapKey == drinkKey || minimapKey == conditionKey || minimapKey == forwardKey || minimapKey == guideKey
                || minimapKey == backwardKey || minimapKey == leftKey || minimapKey == rightKey || minimapKey == opacityKey
                || minimapKey == keyboard.jKey || minimapKey == keyboard.gKey || minimapKey == keyboard.tabKey)
                minimapKey = null;
            if (guideKey == mapKey || guideKey == resetKey || guideKey == viewKey || guideKey == restKey
                || guideKey == drinkKey || guideKey == conditionKey || guideKey == forwardKey
                || guideKey == backwardKey || guideKey == leftKey || guideKey == rightKey)
                guideKey = null;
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
            return PrototypeHud.HotbarSlotRect(index, ActiveActionCount);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || fieldMap == null)
            {
                return;
            }

            EnsureStyles();

            int count = ActiveActionCount;
            Rect dock = PrototypeHud.HotbarDockRect(count);
            DockRect = dock;

            int previousDepth = GUI.depth;
            GUI.depth = -4;
            PrototypeHud.DrawRoundedPanel(dock, PrototypeHud.Background, PrototypeHud.WarmBorder);
            if (!PrototypeHud.IsDefaultOpacity)
            {
                // Only the padding and gaps follow the opacity preset; tiles keep the original composition.
                Color topUp = PrototypeHud.TileBackingTopUp;
                for (int i = 0; i < count; i++) PrototypeHud.Fill(ButtonRect(i), topUp);
            }

            bool clipped = false;
            if (!extendedControls)
            {
                clipped |= DrawAction(0, fieldMap.IsOpen ? "Đóng" : "Bản đồ", "M", HudIcon.Map, fieldMap.IsOpen);
                clipped |= DrawAction(1, "Đặt lại", "R", HudIcon.Reset);
            }
            else
            {
                clipped |= DrawAction(0, fieldMap.IsOpen ? "Đóng" : "Bản đồ", "M", HudIcon.Map, fieldMap.IsOpen);
                clipped |= DrawAction(1, "Đặt lại", "R", HudIcon.Reset);
                if (orbitCamera != null)
                {
                    clipped |= DrawAction(2, orbitCamera.IsFirstPerson ? "Góc 1" : "Góc 3", "V", HudIcon.Camera, orbitCamera.IsFirstPerson);
                }
                if (survival != null)
                {
                    clipped |= DrawAction(3, survival.IsResting ? "Đứng" : "Nghỉ", "E", HudIcon.Rest, survival.IsResting);
                    clipped |= DrawRestCue(ButtonRect(3));
                    bool refillReady = survival.CanRefillWater && survival.WaterSips < PrototypeSurvival.MaxWaterSips;
                    string drinkLabel = refillReady ? "Lấy" : "Uống";
                    clipped |= DrawAction(4, drinkLabel, "F", HudIcon.Water, refillReady,
                        badgeCount: survival.WaterSips.ToString(),
                        iconAccent: survival.WaterSips > 0 ? new Color(0.32f, 0.72f, 0.90f, 1f) : PrototypeHud.FlagRed);
                    clipped |= DrawAction(5, survival.IsConditionPanelOpen ? "Đóng" : "Chỉ số", "C", HudIcon.Condition, survival.IsConditionPanelOpen);
                }
            }

            clipped |= DrawGuide();
            LastHotbarTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (actionLabel != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            actionLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            shortcutLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                normal = { textColor = PrototypeHud.Cream }
            };
            guideHeading = new GUIStyle(actionLabel)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = PrototypeHud.FontSize(18),
                normal = { textColor = PrototypeHud.Cream }
            };
            guideText = new GUIStyle(guideHeading)
            {
                fontStyle = FontStyle.Normal, fontSize = PrototypeHud.FontSize(16)
            };
            countBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = PrototypeHud.FontSize(14),
                fontStyle = FontStyle.Bold,
                normal = { textColor = PrototypeHud.Cream }
            };
            cueStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = PrototypeHud.FontSize(12),
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = PrototypeHud.Cream }
            };
        }

        private static readonly (string keys, string action)[] GuideRows =
        {
            ("WASD", "Di chuyển"), ("Shift", "Chạy"), ("Ctrl", "Đi chậm"),
            ("Chuột phải", "Xoay góc nhìn"), ("V", "Đổi góc nhìn"),
            ("E", "Nghỉ / Đứng"), ("F", "Uống / Lấy nước"), ("M N", "Bản đồ lớn / nhỏ"),
            ("C", "Tình trạng"), ("J", "Nhật ký"), ("R", "Bắt đầu lại"),
            ("O", "Nền HUD"), ("- + 0", null)
        };

        private static string HudSizeGuideText => $"Cỡ HUD {PrototypeHud.EffectiveSizePercent}%";

        private bool DrawGuide()
        {
            GuideRect = guideHeader = Rect.zero;
            if (!extendedControls || fieldMap.IsOpen || survival.IsConditionPanelOpen ||
                (watch != null && watch.IsVisible) || (journal != null && journal.IsOpen)) return false;

            float s = PrototypeHud.Scale;
            float w = PrototypeHud.GuideWidth;
            float bottom = Screen.height - PrototypeHud.Margin - PrototypeHud.GpsHintHeight - PrototypeHud.PanelGap;
            float header = Mathf.Round(46f * s);
            float padding = Mathf.Round(14f * s);
            float available = bottom - (route != null ? route.PanelRect.yMax : 0f) - PrototypeHud.PanelGap;
            float row = Mathf.Min(Mathf.Round(32f * s), Mathf.Floor((available - header - padding) / GuideRows.Length));
            bool expanded = !guideFolded && row >= Mathf.Round(24f * s);
            float h = header + (expanded ? row * GuideRows.Length + padding : 0f);
            float x = Screen.width - PrototypeHud.Margin - w;
            GuideRect = new Rect(x, bottom - h, w, h);
            guideHeader = new Rect(x, GuideRect.y, w, header);
            PrototypeHud.DrawRoundedPanel(GuideRect, PrototypeHud.Background, PrototypeHud.WarmBorder);
            float keyH = Mathf.Round(23f * s);
            float left = x + padding;
            Rect title = new(left, guideHeader.y, w - padding * 2f - 40f * s, header);
            string titleText = expanded ? "Phím điều khiển" : "Hiện hướng dẫn";
            GUI.Label(title, titleText, guideHeading);
            bool clipped = PrototypeHud.IsTextClipped(titleText, guideHeading, title.width);
            clipped |= DrawKey(new Rect(guideHeader.xMax - padding - keyH, guideHeader.center.y - keyH * .5f, keyH, keyH), "H", true);
            if (!expanded) return clipped;

            PrototypeHud.Fill(new Rect(left, guideHeader.yMax - 4f * s, w - 2f * padding, 1), PrototypeHud.Divider);
            float col = Mathf.Round(106f * s);
            for (int i = 0; i < GuideRows.Length; i++)
            {
                var (keys, action) = GuideRows[i];
                bool sizeRow = action == null;
                action ??= HudSizeGuideText;
                if (keys == "O") action = $"Nền HUD {PrototypeHud.OpacityName}";
                if (keys == "M N" && minimapKey == null)
                {
                    // N unavailable on this layout: keep the original single-key map row.
                    keys = "M";
                    action = "Bản đồ";
                }
                float y = guideHeader.yMax + i * row + 2f * s;
                float top = Mathf.Round(y + (row - keyH) * .5f);
                if (i == 0)
                {
                    for (int k = 0; k < 4; k++)
                        clipped |= DrawKey(new Rect(left + k * 25f * s, top, 22f * s, keyH), keys[k].ToString(), false);
                }
                else if (sizeRow || keys == "M N")
                {
                    string[] caps = keys.Split(' ');
                    for (int k = 0; k < caps.Length; k++)
                        clipped |= DrawKey(new Rect(left + k * 25f * s, top, 22f * s, keyH), caps[k], false);
                }
                else
                {
                    float keyW = Mathf.Max(keyH, shortcutLabel.CalcSize(new GUIContent(keys)).x + 11f * s);
                    clipped |= DrawKey(new Rect(left, top, keyW, keyH), keys, false);
                }
                Rect label = new(left + col, y, w - 2f * padding - col, row);
                GUI.Label(label, action, guideText);
                clipped |= PrototypeHud.IsTextClipped(action, guideText, label.width);
            }
            return clipped;
        }

        private bool DrawKey(Rect key, string text, bool highlighted)
        {
            PrototypeHud.DrawRoundedPanel(key, PrototypeHud.BackgroundDeep,
                highlighted ? PrototypeHud.Accent : PrototypeHud.WarmBorderStrong, 4f * PrototypeHud.Scale);
            shortcutLabel.normal.textColor = highlighted ? PrototypeHud.Accent : PrototypeHud.Cream;
            GUI.Label(key, text, shortcutLabel);
            return PrototypeHud.IsTextClipped(text, shortcutLabel, key.width);
        }

        // Compact tab on the top edge of the E slot: discovery near a rest place, eligibility at it, confirmation while resting.
        private bool DrawRestCue(Rect slot)
        {
            PrototypeSurvival.PlaceCue cue = survival.CurrentPlaceCue;
            bool resting = survival.IsResting;
            string text = cue == PrototypeSurvival.PlaceCue.Here ? (resting ? "Đang nghỉ" : "Ghế · E")
                : cue == PrototypeSurvival.PlaceCue.Nearby && !resting ? "Ghế gần" : null;
            RestCueText = text;
            if (text == null)
            {
                RestCueRect = Rect.zero;
                return false;
            }

            float scale = PrototypeHud.Scale;
            float textW = cueStyle.CalcSize(new GUIContent(text)).x;
            float h = Mathf.Round(20f * scale);
            // Stays within the slot's width and sits on the dock's top edge, clear of the key badge and neighbours.
            float w = Mathf.Min(Mathf.Round(textW + 14f * scale), slot.width);
            Rect tab = new(Mathf.Round(slot.center.x - w * .5f), Mathf.Round(DockRect.y - h + 1f), w, h);
            RestCueRect = tab;
            bool strong = cue == PrototypeSurvival.PlaceCue.Here;
            Color fill = strong && resting ? new Color(.125f, .073f, .008f, .97f) : PrototypeHud.BackgroundDeep;
            Color border = strong ? PrototypeHud.Accent : PrototypeHud.WarmBorderStrong;
            PrototypeHud.DrawRoundedPanel(tab, fill, border, Mathf.Round(h * .5f), strong ? 1.4f : 1f);
            cueStyle.normal.textColor = strong ? PrototypeHud.Accent : PrototypeHud.Cream;
            GUI.Label(tab, text, cueStyle);
            return PrototypeHud.IsTextClipped(text, cueStyle, tab.width);
        }

        private bool DrawAction(
            int index,
            string label,
            string key,
            HudIcon icon,
            bool active = false,
            string badgeCount = null,
            Color? iconAccent = null)
        {
            float scale = PrototypeHud.Scale;
            Rect slot = ButtonRect(index);
            bool hover = slot.Contains(Event.current.mousePosition);
            float radius = Mathf.Round(6f * scale);

            bool pressed = index == flashedSlot && Time.unscaledTime < flashUntil;
            active |= pressed;
            Color fill = active ? new Color(.125f, .073f, .008f, .97f)
                : hover ? PrototypeHud.PanelHeader : PrototypeHud.PanelInner;
            Color border = active ? PrototypeHud.Accent
                : hover ? PrototypeHud.WarmBorderStrong : PrototypeHud.WarmBorder;
            PrototypeHud.DrawRoundedPanel(slot, fill, border, radius, active ? 2f : 1f);

            float iconSize = Mathf.Round(46f * scale);
            Rect iconRect = new(slot.center.x - iconSize * .5f, slot.y + 8f * scale, iconSize, iconSize);
            PrototypeGearIcons.Draw(iconRect, icon);

            float keySize = Mathf.Round(19f * scale);
            Rect keyRect = new(slot.x + 3f * scale, slot.y + 3f * scale, keySize, keySize);
            bool clipped = DrawKey(keyRect, key, active);
            if (!string.IsNullOrEmpty(badgeCount))
            {
                Rect countRect = new(slot.xMax - keySize - 3f * scale, iconRect.yMax - keySize, keySize, keySize);
                countBadgeStyle.normal.textColor = iconAccent ?? PrototypeHud.Cream;
                PrototypeHud.DrawShadowLabel(countRect, badgeCount, countBadgeStyle);
            }

            float labelH = Mathf.Round(20f * scale);
            Rect labelRect = new(slot.x + 1f, slot.yMax - labelH - 3f * scale, slot.width - 2f, labelH);
            actionLabel.normal.textColor = active ? PrototypeHud.Accent : PrototypeHud.Cream;
            GUI.Label(labelRect, label, actionLabel);
            return clipped || PrototypeHud.IsTextClipped(label, actionLabel, labelRect.width);
        }
    }
}
