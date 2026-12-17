using System.Collections.Generic;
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
        private GUIStyle panelSmallText;
        private PrototypeGpsWatch watch;
        private PrototypeRoute route;
        private PrototypeJournal journal;
        private PrototypeWristGps wrist;
        private PrototypeActiveTrip activeTrip;
        private PrototypeTrailSurvey trailSurvey;
        private PrototypeLookoutPhoto lookoutPhoto;
        private ValleyTrekkingPole trekkingPole;
        private ValleyPortableShelter portableShelter;
        private PrototypeValleyWeather rainShellWeather;
        private ValleyHeadlamp headlamp;
        private Rect guideHeader;
        // The player's own fold choice (H or a header click), remembered on disk. The forced collapse of a short window
        // (GuideGeometry) and the hiding behind M/C/J/G never change it.
        private bool guideFolded;
        public bool GuideFoldedPreference => guideFolded;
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

        // "La bàn" choice (top compass strip only), remembered on disk and written back with every save. Mouse-only, no key.
        private bool compassPreference = true;
        private PrototypeCompass compass;
        public bool CompassPreference => compassPreference;

        // "Chuyển động" choice (GDD §26, wrist GPS only): false "Thường" (default, the stock rise), true "Giảm" (the watch is
        // shown already raised). Remembered on disk and written back with every save. Mouse-only, no key. Handed to the
        // wrist GPS view in Start, before the first frame that can read T; the view reads it each time the wrist opens.
        private bool reducedMotionPreference;
        private PrototypeWristGpsView wristView;
        public bool ReducedMotionPreference => reducedMotionPreference;

        // "Nhạy chuột" (GDD §26 p28, PC right-mouse look only): 70, 100 (default, the stock 0.2 gain) or 140 percent.
        // Remembered on disk and written back with every save; handed to the camera only where extended controls bind.
        // Mouse-only, no key.
        private int lookSensitivityPercent = HudPreferencesStore.LookSensitivityDefaultPercent;
        public int LookSensitivityPercent => lookSensitivityPercent;

        // "Đảo trục Y" (GDD §26 p28): off by default (stock pitch sign). Remembered on disk, written back with every save, and
        // handed to the camera only where extended controls bind. Mouse-only, no key.
        private bool lookInvertYPreference;
        public bool LookInvertYPreference => lookInvertYPreference;

        // GDD §26: choose a wider view without changing mouse gain, zooming the map or moving the camera.
        private int fieldOfViewDegrees = HudPreferencesStore.DefaultFieldOfView;
        public int FieldOfViewDegrees => fieldOfViewDegrees;

        // Loads the remembered HUD size, background opacity, minimap, compass, guide fold and motion choices before the first HUD frame is drawn.
        private void Awake()
        {
            hudPreferences = new HudPreferencesStore(HudPreferencesStore.DefaultRoot);
            hudPreferences.Load(PrototypeHud.SizePresets, PrototypeHud.OpacityPresets, out int size, out int opacity, out minimapPreference,
                out compassPreference, out guideFolded, out reducedMotionPreference, out lookSensitivityPercent,
                out lookInvertYPreference);
            fieldOfViewDegrees = hudPreferences.FieldOfViewDegrees;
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
                    PrototypeHud.OpacityPresets[PrototypeHud.OpacityIndex], minimapPreference, compassPreference, guideFolded,
                    reducedMotionPreference, lookSensitivityPercent, lookInvertYPreference, fieldOfViewDegrees, out string error))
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
            compass = GetComponent<PrototypeCompass>();
            compass?.SetStripEnabled(compassPreference);
            wrist = GetComponent<PrototypeWristGps>();
            wristView = GetComponent<PrototypeWristGpsView>();
            if (wristView != null) wristView.ReducedMotion = reducedMotionPreference;
            activeTrip = GetComponent<PrototypeActiveTrip>();
            trailSurvey = GetComponent<PrototypeTrailSurvey>();
            lookoutPhoto = GetComponent<PrototypeLookoutPhoto>();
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
        // Frame whose F/hotbar press queued an ordinary outcome (GDD §17 p19): completed or dropped in this frame's LateUpdate.
        private int queuedDrinkFrame = -1;
        private PrototypeSurvival.OrdinaryDrink queuedDrink;
        private KeyControl conditionKey;
        private KeyControl guideKey;
        private KeyControl opacityKey;
        private KeyControl minimapKey;
        private KeyControl hudPanelKey;
        private KeyControl stationWaterKey;
        private KeyControl poleKey;
        private KeyControl shelterKey;
        private KeyControl rationKey;
        private KeyControl rainShellKey;
        private KeyControl crouchKey;
        private KeyControl headlampKey;
        private int rainShellInterruptedFrame = -1;
        private bool stationWaterOverlayAtFrameStart;
        // B camp meal in progress when this frame's input began. Any other gesture this frame aborts it (in Update, before
        // stock E/F/M/C/V/R/F5/F9/Esc and overlays act) and the optional toggles (Y/B/K/L/Q/X/Z) stay inert on that frame.
        private bool campMealAtFrameStart;
        private int campMealKeyFrame = -1;
        private float stationWaterConfirmUntil;
        // Last frame that began with an overlay, the wrist or the lookout photo owning input (Shift+E long rest guard).
        private int longRestOverlayFrame = -2;

        // "Tùy chỉnh HUD": small mouse panel for the size, background, minimap, compass-strip and wrist GPS motion choices, plus "Về mặc định". Closed by default;
        // U or the U cap in the H guide header opens it; U, Esc or × closes it. Never open together with M, C, G or J.
        public bool IsHudPanelOpen { get; private set; }
        public bool HudPanelKeyBound => hudPanelKey != null;
        public bool LastHudPanelTextClipped { get; private set; }

        public Vector2 Movement { get; private set; }
        public bool RunHeld { get; private set; }
        public bool SlowWalkHeld { get; private set; }
        internal bool PhysicalRunHeld { get; private set; }
        private bool freshShiftEdge;
        internal bool PoleInputAvailable => extendedControls && fieldMap != null && !stationWaterOverlayAtFrameStart
            && !OtherOverlayOpen && !IsHudPanelOpen;
        internal void SetTrekkingPole(ValleyTrekkingPole pole) => trekkingPole = pole;

        internal void SetPortableShelter(ValleyPortableShelter shelter) => portableShelter = shelter;
        internal void SetRainShellWeather(PrototypeValleyWeather weather) => rainShellWeather = weather;
        internal void SetHeadlamp(ValleyHeadlamp lamp) => headlamp = lamp;

        // Normal held sprint is unchanged. Only a rearm needs this raw Shift-group edge in an unclaimed input frame.
        // Some overlays clear motion, or handle G/J later in Update; neither can turn a held key into a new sprint.
        internal bool FreshRunPress
        {
            get
            {
                if (!freshShiftEdge || stationWaterOverlayAtFrameStart || OtherOverlayOpen || IsHudPanelOpen) return false;
                var keyboard = activeKeyboard;
                return keyboard != null && !keyboard.escapeKey.wasPressedThisFrame
                    && !keyboard.f5Key.wasPressedThisFrame && !keyboard.f9Key.wasPressedThisFrame
                    && !(keyboard.FindKeyOnCurrentKeyboardLayout("t") ?? keyboard.tKey).wasPressedThisFrame
                    && !(keyboard.FindKeyOnCurrentKeyboardLayout("g") ?? keyboard.gKey).wasPressedThisFrame
                    && !(keyboard.FindKeyOnCurrentKeyboardLayout("j") ?? keyboard.jKey).wasPressedThisFrame;
            }
        }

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
            orbitCamera?.SetLookSensitivityPercent(lookSensitivityPercent);
            orbitCamera?.SetInvertLookY(lookInvertYPreference);
            orbitCamera?.SetTraversalFov(fieldOfViewDegrees);
            fieldMap?.SetMinimapEnabled(minimapPreference);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            RefreshBindings(keyboard);
            bool shiftDown = extendedControls && keyboard != null
                && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            freshShiftEdge = shiftDown && !PhysicalRunHeld
                && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame);
            PhysicalRunHeld = shiftDown;
            stationWaterOverlayAtFrameStart = fieldMap == null || OtherOverlayOpen || IsHudPanelOpen;
            if (stationWaterOverlayAtFrameStart || PrototypeHud.NormalHudSuppressed || PrototypeHud.LookoutPhotoOwnsInput)
                longRestOverlayFrame = Time.frameCount;
            bool alreadyFiltering = survival != null && survival.IsFilteringCreekWater;
            if (alreadyFiltering && !StationaryInputAvailable(keyboard)) survival.CancelCreekFilter();
            campMealAtFrameStart = survival != null && survival.IsPreparingCampMeal;
            if (campMealAtFrameStart && !CampMealInputClear(keyboard)) survival.CancelCampMeal();

            Mouse mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 pointer = clicked ? mouse.position.ReadValue() : Vector2.zero;
            pointer.y = PrototypeHud.ScreenHeight - pointer.y;

            if (lookoutPhoto != null && lookoutPhoto.isActiveAndEnabled)
            {
                bool moving = keyboard != null && (AxisPressed(forwardKey, keyboard.upArrowKey)
                    || AxisPressed(backwardKey, keyboard.downArrowKey) || AxisPressed(leftKey, keyboard.leftArrowKey)
                    || AxisPressed(rightKey, keyboard.rightArrowKey));
                lookoutPhoto.HandleInput(keyboard, moving, stationWaterOverlayAtFrameStart, clicked);
            }

            // Wrist or lookout photo: hidden normal HUD keys/clicks wait until its owner closes.
            // Walking cancels photography; normal movement and R/Backspace are still read. R notifies the owners.
            if (PrototypeHud.NormalHudSuppressed)
            {
                IsHudPanelOpen = false;
                ClearPaintedLookSensitivity();
                if (keyboard == null)
                {
                    ClearMotionInputs();
                    return;
                }
                if (resetKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)
                {
                    Flash(1);
                    walker.ResetPosition();
                    ClearMotionInputs();
                    return;
                }
                ReadMotionInputs(keyboard);
                return;
            }

            if (keyboard != null)
            {
                HandleHudSizeKeys(keyboard);
            }

            // N: show/hide only the small minimap, remembered between launches. Not a movement key; M/Tab/R stay as they are.
            // Saves the chosen state (also while the full map hides the minimap), only when N is pressed.
            if (extendedControls && keyboard != null && minimapKey != null && minimapKey.wasPressedThisFrame && fieldMap != null)
            {
                ToggleMinimapChoice();
                survival?.ShowHudNotice(fieldMap.MinimapEnabled ? "Bản đồ nhỏ: Bật" : "Bản đồ nhỏ: Tắt · N để bật lại");
            }

            // A click used by the HUD panel (or its entry) goes no further: no guide fold, no hotbar action.
            if (extendedControls && fieldMap != null && HandleHudPanel(keyboard, clicked, pointer))
            {
                clicked = false;
            }

            // Minimap zoom +/−: mouse only, session-local, never saved. A click on the visible minimap is used there and goes
            // no further (no guide fold, no hotbar action), whether or not it changed the zoom.
            if (clicked && fieldMap != null && fieldMap.HandleMinimapClick(pointer))
            {
                clicked = false;
            }

            // A plain left click belongs to the retrace button only. Shift + click belongs to the actual map canvas
            // only. Neither can steal another key edge or a click on the guide or hotbar.
            if (clicked && FullMapClickAllowed(keyboard, mouse, shiftDown)
                && (shiftDown ? fieldMap.HandlePersonalPinClick(pointer) : fieldMap.HandleReturnTraceClick(pointer)))
            {
                clicked = false;
            }

            if (clicked && CaptureStationChoice(pointer)) clicked = false;

            // H folds the guide whenever the guide is meant to be shown (same rule as GuideGeometry), even before its first
            // repaint; a click needs the header actually drawn and still unclaimed by the HUD panel or minimap above.
            // Each fold or unfold the player makes is saved once, with the other HUD choices unchanged.
            bool guideAvailable = extendedControls && fieldMap != null && !OtherOverlayOpen;
            if (guideAvailable && ((keyboard != null && guideKey != null && guideKey.wasPressedThisFrame)
                || (clicked && guideHeader.width > 0f && guideHeader.Contains(pointer))))
            {
                guideFolded = !guideFolded;
                SaveHudPreferences();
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
                stationWaterConfirmUntil = 0f;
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
                bool restSlotClick = clicked && ButtonRect(3).Contains(pointer);
                if (survival != null && (restShortcut || restSlotClick)
                    && !walker.SurfaceSwimBlocksGroundActions)
                {
                    Flash(3);
                    // The rest/tent pose and the crouch pose do not coexist; ending an existing rest stays stock.
                    if (!survival.IsResting && walker.IsCrouched) survival.ShowHudNotice("Hãy đứng dậy để nghỉ.");
                    // Only a clean keyboard Shift+E on the fixed tent floor asks for the three-minute rest; the E slot click,
                    // a refusal and every other case are the stock E (start, or end an existing rest).
                    else if (restSlotClick || !LongTentRestKeyFrame(keyboard) || !survival.TryStartLongTentRest())
                        survival.ToggleRest();
                }

                bool drinkShortcut = keyboard != null && drinkKey != null && drinkKey.wasPressedThisFrame;
                if (survival != null && (drinkShortcut || (clicked && ButtonRect(4).Contains(pointer)))
                    && !walker.SurfaceSwimBlocksGroundActions)
                {
                    Flash(4);
                    // Repeat F/click is inert even on a frame that also cancels an existing treatment.
                    // Refill and treatment happen here as before; the ordinary sip / empty / not-thirsty outcome waits for
                    // this frame's Move.
                    if (!alreadyFiltering)
                    {
                        survival.DrinkOrRefill(StationaryInputAvailable(keyboard), true, out PrototypeSurvival.OrdinaryDrink drink);
                        if (drink != PrototypeSurvival.OrdinaryDrink.None)
                        {
                            queuedDrinkFrame = Time.frameCount;
                            queuedDrink = drink;
                        }
                    }
                }

                bool conditionShortcut = keyboard != null && conditionKey != null && conditionKey.wasPressedThisFrame;
                if (survival != null && (conditionShortcut || (clicked && ButtonRect(5).Contains(pointer))))
                {
                    Flash(5);
                    survival.ToggleConditionPanel();
                }

                TryToggleCrouch(keyboard, clicked, alreadyFiltering);
            }

            if (keyboard == null)
            {
                ClearMotionInputs();
                return;
            }

            ReadMotionInputs(keyboard);
        }

        // GDD §21 p23: Shift+E asks for the opt-in three-minute tent rest. State part, also used by the tent cue: not resting,
        // on the fixed tent's inner floor, grounded, still, upright, not airborne/skidding/swimming, nothing in progress,
        // no overlay now or on the previous frame, no pending station-water choice, simulation running.
        private bool LongTentRestAvailable =>
            extendedControls && fieldMap != null && survival != null && walker != null
            && !survival.IsResting && survival.CurrentPlaceCue == PrototypeSurvival.PlaceCue.Tent
            && walker.IsGrounded && walker.AirborneSeconds == 0f && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f
            && !walker.IsCrouched && !walker.IsWetRockSkidding && !walker.SurfaceSwimBlocksGroundActions
            && !survival.IsFilteringCreekWater && !survival.IsEatingTrailRation && !survival.IsPreparingCampMeal
            && !campMealAtFrameStart && campMealKeyFrame != Time.frameCount && Time.unscaledTime >= stationWaterConfirmUntil
            && !stationWaterOverlayAtFrameStart && !OtherOverlayOpen && !IsHudPanelOpen
            && !PrototypeHud.NormalHudSuppressed && !PrototypeHud.LookoutPhotoOwnsInput
            && Time.frameCount - longRestOverlayFrame > 1 && Time.timeScale > 0f && Time.deltaTime > 0f;

        // Key part: a fresh E with Shift (either side) held, from the active keyboard, and nothing else at all on the
        // keyboard or mouse this frame: no raw movement key (W+S or A+D held together included, whatever the net axis or
        // the last Movement vector), no Ctrl/Alt/Cmd, no C/M/Tab/U/G/T/J/H/N/F/R/V/1/2/F5/F9/Esc or other action key pressed,
        // held or released, and no mouse button. Only read on a frame whose E edge is already known.
        private bool LongTentRestKeyFrame(Keyboard keyboard)
        {
            if (keyboard == null || keyboard != activeKeyboard || restKey == null || !restKey.wasPressedThisFrame) return false;
            if (!keyboard.leftShiftKey.isPressed && !keyboard.rightShiftKey.isPressed) return false;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame
                || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return false;
            foreach (KeyControl key in keyboard.allKeys)
            {
                if (key == null || key == restKey || key == keyboard.leftShiftKey || key == keyboard.rightShiftKey) continue;
                if (key.isPressed || key.wasPressedThisFrame || key.wasReleasedThisFrame) return false;
            }
            return LongTentRestAvailable;
        }

        // Tent-only cue on the E slot while Shift+E could start the long rest; otherwise the stock tent cue.
        public const string LongTentRestCueText = "E · Shift+E";

        // Use the same pre-departure station bounds as Continue (including height and no route already started).
        // Evaluate after movement/overlay Updates and also suppress the frame in which an overlay was dismissed.
        private bool CanChooseStationWater(Keyboard keyboard) =>
            extendedControls && fieldMap != null && activeTrip != null && route != null && route.CanContinueFromStation
            && survival != null && !survival.IsResting && walker.IsGrounded && walker.AirborneSeconds == 0f
            && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f && Time.timeScale > 0f && Time.deltaTime > 0f
            && !stationWaterOverlayAtFrameStart && !OtherOverlayOpen && !IsHudPanelOpen
            && keyboard != null && keyboard == activeKeyboard && stationWaterKey != null
            && !AxisPressed(forwardKey, keyboard.upArrowKey) && !AxisPressed(backwardKey, keyboard.downArrowKey)
            && !AxisPressed(leftKey, keyboard.leftArrowKey) && !AxisPressed(rightKey, keyboard.rightArrowKey);

        private void LateUpdate()
        {
            // The queued outcome belongs to this frame only: cleared whatever happens, completed first (before any other
            // item action and before ActiveTrip's F5/F9) and only if this frame's actual Move kept stable footing.
            // Otherwise it is dropped silently (no sip, no notice); the footing warning stays the visible message.
            PrototypeSurvival.OrdinaryDrink drink = queuedDrinkFrame == Time.frameCount
                ? queuedDrink : PrototypeSurvival.OrdinaryDrink.None;
            queuedDrinkFrame = -1;
            queuedDrink = PrototypeSurvival.OrdinaryDrink.None;
            if (drink != PrototypeSurvival.OrdinaryDrink.None && survival != null && walker != null
                && walker.StableGroundMoveThisFrame && !walker.SurfaceSwimBlocksGroundActions)
                survival.CompleteQueuedDrink(drink);
            // Keep the ordinary map/view/reset/input path in Update, but never queue a land action in water.
            if (walker != null && walker.SurfaceSwimBlocksGroundActions)
            {
                CancelStationaryUse();
                return;
            }
            Keyboard keyboard = Keyboard.current;
            bool wasFiltering = survival != null && survival.IsFilteringCreekWater;
            bool wasEating = survival != null && survival.IsEatingTrailRation;
            bool preparing = campMealAtFrameStart || (survival != null && survival.IsPreparingCampMeal);
            if (!preparing) TryToggleRainShell(keyboard);
            if (wasFiltering) survival.AdvanceCreekFilter(StationaryInputAvailable(keyboard), Time.unscaledDeltaTime);
            else if (!preparing) TryToggleShelter(keyboard);
            if (!preparing) UpdateTrailRation(keyboard, wasFiltering);
            UpdateCampMeal(keyboard, wasFiltering, wasEating);
            if (!preparing) TryTogglePole(keyboard);
            TryToggleHeadlamp(keyboard, wasFiltering || wasEating || preparing);
            if (stationWaterKey == null || !stationWaterKey.wasPressedThisFrame || campMealKeyFrame == Time.frameCount
                || !CanChooseStationWater(keyboard)
                || keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed
                || keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed
                || keyboard.f5Key.wasPressedThisFrame || keyboard.f6Key.wasPressedThisFrame || keyboard.f9Key.wasPressedThisFrame
                || keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame
                || (restKey?.wasPressedThisFrame ?? false) || (drinkKey?.wasPressedThisFrame ?? false)
                || (resetKey?.wasPressedThisFrame ?? false) || (viewKey?.wasPressedThisFrame ?? false)
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false))
                return;

            // No shared statusNotice: survival, VT-01, F refill and E rest keep their warning/action precedence.
            survival.SwitchStationWaterQuantity();
            stationWaterConfirmUntil = Time.unscaledTime + 2.5f;
        }

        private bool StationaryInputAvailable(Keyboard keyboard)
        {
            if (fieldMap == null || stationWaterOverlayAtFrameStart || OtherOverlayOpen || IsHudPanelOpen
                || (walker != null && walker.SurfaceSwimBlocksGroundActions)
                || !(Time.timeScale > 0f) || !(Time.deltaTime > 0f)) return false;
            // Raw axes, including opposing keys whose net locomotion would be zero. Never defer a canceled fill.
            return keyboard == null || (!AxisPressed(forwardKey, keyboard.upArrowKey)
                && !AxisPressed(backwardKey, keyboard.downArrowKey) && !AxisPressed(leftKey, keyboard.leftArrowKey)
                && !AxisPressed(rightKey, keyboard.rightArrowKey) && !keyboard.escapeKey.wasPressedThisFrame
                && !keyboard.backspaceKey.wasPressedThisFrame && !keyboard.f5Key.wasPressedThisFrame
                && !keyboard.f9Key.wasPressedThisFrame && !(resetKey?.wasPressedThisFrame ?? false)
                && !(restKey?.wasPressedThisFrame ?? false));
        }

        private bool CanChangeRainShell(Keyboard keyboard) =>
            extendedControls && rainShellWeather != null && rainShellWeather.RainShellAvailable
            && keyboard != null && keyboard == activeKeyboard && rainShellKey != null
            && survival != null && !survival.IsResting && !survival.IsFilteringCreekWater && !survival.IsEatingTrailRation
            && !survival.IsPreparingCampMeal && walker != null && walker.IsGrounded && walker.AirborneSeconds == 0f && !walker.IsWetRockSkidding
            && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f && StationaryInputAvailable(keyboard);

        private void TryToggleRainShell(Keyboard keyboard)
        {
            // No queued change: the gesture must belong to this frame and not to another action or modal.
            if (rainShellKey == null || !rainShellKey.wasPressedThisFrame || rainShellInterruptedFrame == Time.frameCount
                || !CanChangeRainShell(keyboard) || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed
                || keyboard.altKey.isPressed || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)
                || (Mouse.current?.rightButton.isPressed ?? false)) return;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != rainShellKey && other.wasPressedThisFrame) return;
            rainShellWeather.TryToggleRainShell();
        }

        internal string RainShellCueText => CanChangeRainShell(Keyboard.current) && survival.UrgentAlert == null
            ? rainShellKey.displayName.ToUpperInvariant() + (rainShellWeather.IsRainShellWorn ? " · Cất áo" : " · Áo mưa")
            : null;

        private void UpdateTrailRation(Keyboard keyboard, bool wasFiltering)
        {
            if (survival == null) return;
            bool started = rationKey != null && rationKey.wasPressedThisFrame;
            if (!started && !survival.IsEatingTrailRation) return;
            bool clear = keyboard != null && keyboard == activeKeyboard && rationKey != null
                && !wasFiltering && StationaryInputAvailable(keyboard) && !survival.IsFilteringCreekWater
                && !keyboard.shiftKey.isPressed && !keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed
                && !keyboard.leftMetaKey.isPressed && !keyboard.rightMetaKey.isPressed
                && !(Mouse.current?.leftButton.wasPressedThisFrame ?? false)
                && !(Mouse.current?.rightButton.isPressed ?? false);
            if (clear)
            {
                foreach (KeyControl other in keyboard.allKeys)
                    if (other != rationKey && other.wasPressedThisFrame) { clear = false; break; }
            }

            if (survival.IsEatingTrailRation) survival.AdvanceTrailRation(clear, Time.unscaledDeltaTime);
            else if (clear && started) survival.TryStartTrailRation();
        }

        // Same unclaimed-frame rule as Y, keyed to B: no movement, modal, pause, modifier, click or other key edge.
        // B itself (held, or pressed again) neither restarts nor aborts the pending meal.
        private bool CampMealInputClear(Keyboard keyboard)
        {
            if (keyboard == null || keyboard != activeKeyboard || stationWaterKey == null || !StationaryInputAvailable(keyboard)
                || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)
                || (Mouse.current?.rightButton.isPressed ?? false)) return false;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != stationWaterKey && other.wasPressedThisFrame) return false;
            return true;
        }

        // B at the real VT-CAMP bench pad only. The trailhead B water choice needs the station bounds, so the two places
        // never overlap; a B used here is still marked so the station branch below cannot also read it this frame.
        private void UpdateCampMeal(Keyboard keyboard, bool wasFiltering, bool wasEating)
        {
            if (survival == null) return;
            if (survival.IsPreparingCampMeal)
            {
                survival.AdvanceCampMeal(CampMealInputClear(keyboard), Time.unscaledDeltaTime);
                return;
            }
            if (campMealAtFrameStart || stationWaterKey == null || !stationWaterKey.wasPressedThisFrame
                || !survival.IsAtCampMealPad) return;
            campMealKeyFrame = Time.frameCount;
            if (wasFiltering || wasEating || survival.IsFilteringCreekWater || survival.IsEatingTrailRation
                || !CampMealInputClear(keyboard)) return;
            survival.TryStartCampMeal(rationKey != null ? rationKey.displayName.ToUpperInvariant() : null);
        }

        private void CancelStationaryUse()
        {
            if (survival == null) return;
            survival.CancelCreekFilter();
            survival.CancelTrailRation();
            survival.CancelCampMeal();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                rainShellInterruptedFrame = Time.frameCount;
                ClearStationCard();
                CancelStationaryUse();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                rainShellInterruptedFrame = Time.frameCount;
                ClearStationCard();
                CancelStationaryUse();
            }
        }

        private void OnDisable()
        {
            ClearPaintedLookSensitivity();
            ClearStationCard();
            CancelStationaryUse();
        }

        private void TryToggleShelter(Keyboard keyboard)
        {
            if (portableShelter == null || orbitCamera == null || keyboard == null || keyboard != activeKeyboard
                || shelterKey == null || !shelterKey.wasPressedThisFrame || !StationaryInputAvailable(keyboard)
                || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) return;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != shelterKey && other.wasPressedThisFrame) return;
            portableShelter.TryToggle(orbitCamera.Heading * Vector3.forward);
        }

        // One fresh Z edge in an unclaimed frame: no modifiers, no other key or click, no movement keys, no modal,
        // no timed stationary use. Never repeated while held and never queued for a later frame.
        private void TryToggleCrouch(Keyboard keyboard, bool clicked, bool wasFiltering)
        {
            if (crouchKey == null || keyboard == null || keyboard != activeKeyboard || !crouchKey.wasPressedThisFrame
                || walker == null || survival == null || clicked || wasFiltering || survival.IsFilteringCreekWater
                || survival.IsEatingTrailRation || campMealAtFrameStart || survival.IsPreparingCampMeal
                || survival.IsResting || !StationaryInputAvailable(keyboard)
                || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)
                || (Mouse.current?.rightButton.isPressed ?? false)) return;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != crouchKey && other.wasPressedThisFrame) return;
            walker.TryToggleCrouch();
        }

        private void TryTogglePole(Keyboard keyboard)
        {
            if (trekkingPole == null || keyboard == null || walker.IsCrouched || keyboard != activeKeyboard || !PoleInputAvailable
                || poleKey == null || !poleKey.wasPressedThisFrame || Movement.sqrMagnitude > .001f
                || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) return;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != poleKey && other.wasPressedThisFrame) return;
            trekkingPole.TryToggle();
        }

        // Q: one fresh, unmodified edge with no other key or click this frame, after every Update overlay change, while no
        // map/condition/journal/watch/HUD panel, raised wrist or lookout photo owns input (nor did at frame start). Walking
        // and looking are fine; a timed filter or ration in progress keeps its own key handling. Never repeated or queued.
        private void TryToggleHeadlamp(Keyboard keyboard, bool timedUseInProgress)
        {
            if (headlamp == null || !extendedControls || fieldMap == null || keyboard == null || keyboard != activeKeyboard
                || headlampKey == null || !headlampKey.wasPressedThisFrame || timedUseInProgress
                || stationWaterOverlayAtFrameStart || OtherOverlayOpen || IsHudPanelOpen
                || !(Time.timeScale > 0f) || !(Time.deltaTime > 0f)
                || keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) return;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != headlampKey && other.wasPressedThisFrame) return;
            headlamp.Toggle();
        }

        internal string StationWaterCueText
        {
            get
            {
                if (!CanChooseStationWater(Keyboard.current)) return null;
                if (Time.unscaledTime >= stationWaterConfirmUntil)
                    return stationWaterKey.displayName.ToUpperInvariant() + " · Nước";
                return StationWaterCarryConfirmation(survival.WaterBottle, compact: false);
            }
        }

        // Display only. Use the same single moving-stamina factor as exertion; the F slot still shows the real sip count.
        private static string StationWaterCarryConfirmation(WaterBottleState bottle, bool compact)
        {
            float fullFactor = new WaterBottleState(WaterBottleState.CapacitySips).MovingStaminaFactor;
            int lighterPercent = (int)System.MathF.Round(100f * (1f - bottle.MovingStaminaFactor / fullFactor));
            if (lighterPercent == 0)
                return compact ? "Mức gốc" : "Hao sức gốc";
            return compact ? $"Ít hao {lighterPercent}%" : $"Hao sức −{lighterPercent}%";
        }

        private void ReadMotionInputs(Keyboard keyboard)
        {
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

        // Same state and save path as N.
        private void ToggleMinimapChoice()
        {
            fieldMap.ToggleMinimap();
            minimapPreference = fieldMap.MinimapEnabled;
            SaveHudPreferences();
        }

        // Panel-only: shows or hides the top compass strip. Nothing else (GPS, map, minimap) follows this choice.
        private void ToggleCompassChoice()
        {
            compassPreference = !compassPreference;
            if (compass == null) compass = GetComponent<PrototypeCompass>();
            compass?.SetStripEnabled(compassPreference);
            SaveHudPreferences();
        }

        // Panel-only: "Thường" / "Giảm" for the wrist GPS rise. The U panel is closed whenever the wrist is raised (it sets
        // NormalHudSuppressed), so the change applies from the next T; the view also latches it per raise.
        private void SetReducedMotionChoice(bool reduced)
        {
            reducedMotionPreference = reduced;
            if (wristView == null) wristView = GetComponent<PrototypeWristGpsView>();
            if (wristView != null) wristView.ReducedMotion = reduced;
            SaveHudPreferences();
        }

        // Panel-only: "Nhạy chuột" 70% / 100% / 140%. Applied to the camera at once and saved once; the current choice writes
        // nothing (the caller shows a short notice instead).
        private void SetLookSensitivityChoice(int percent)
        {
            lookSensitivityPercent = percent;
            orbitCamera?.SetLookSensitivityPercent(percent);
            SaveHudPreferences();
        }

        // Panel-only: "Đảo trục Y" Tắt / Bật. Applied to the camera at once and saved once; the current choice writes nothing.
        private void SetLookInvertYChoice(bool invert)
        {
            lookInvertYPreference = invert;
            orbitCamera?.SetInvertLookY(invert);
            SaveHudPreferences();
        }

        private void ApplyFieldOfView(int degrees)
        {
            fieldOfViewDegrees = degrees;
            orbitCamera?.SetTraversalFov(degrees);
        }

        // All eight U choices at defaults (Mặc định, Đậm, Bật, Bật, Thường, 100%, Tắt, 54°).
        public bool HudChoicesAtDefaults => PrototypeHud.IsDefaultSize && PrototypeHud.IsDefaultOpacity && minimapPreference
            && (fieldMap == null || fieldMap.MinimapEnabled) && compassPreference && !reducedMotionPreference
            && lookSensitivityPercent == HudPreferencesStore.LookSensitivityDefaultPercent && !lookInvertYPreference
            && fieldOfViewDegrees == HudPreferencesStore.DefaultFieldOfView;

        // "Về mặc định": puts the displayed HUD and camera choices back to their
        // defaults with one save. Nothing else (H guide fold, GPS watch, map, route, journal) changes: the H guide's remembered
        // fold is a separate choice that this button neither resets nor counts, and its save writes that fold back unchanged.
        // Writes nothing when the eight choices are already default.
        private bool ResetHudChoices()
        {
            bool changed = PrototypeHud.ResetSize();
            changed |= PrototypeHud.ResetOpacity();
            if (!minimapPreference || !fieldMap.MinimapEnabled)
            {
                fieldMap.SetMinimapEnabled(true);
                minimapPreference = true;
                changed = true;
            }
            if (!compassPreference)
            {
                compassPreference = true;
                if (compass == null) compass = GetComponent<PrototypeCompass>();
                compass?.SetStripEnabled(true);
                changed = true;
            }
            if (reducedMotionPreference)
            {
                reducedMotionPreference = false;
                if (wristView == null) wristView = GetComponent<PrototypeWristGpsView>();
                if (wristView != null) wristView.ReducedMotion = false;
                changed = true;
            }
            if (lookSensitivityPercent != HudPreferencesStore.LookSensitivityDefaultPercent)
            {
                lookSensitivityPercent = HudPreferencesStore.LookSensitivityDefaultPercent;
                orbitCamera?.SetLookSensitivityPercent(lookSensitivityPercent);
                changed = true;
            }
            if (lookInvertYPreference)
            {
                lookInvertYPreference = false;
                orbitCamera?.SetInvertLookY(false);
                changed = true;
            }
            if (fieldOfViewDegrees != HudPreferencesStore.DefaultFieldOfView)
            {
                ApplyFieldOfView(HudPreferencesStore.DefaultFieldOfView);
                changed = true;
            }
            if (changed)
            {
                SaveHudPreferences();
            }
            return changed;
        }

        // After the open panel moves or resizes (a size choice, "Về mặc định", - = 0, a resolution change), a click landing
        // where either the old or the new panel is, within this window, is swallowed: a quick second click aimed at the old
        // position must not press whatever control now sits there, nor fall through to the guide or hotbar.
        public const float HudPanelMoveGuardSeconds = .4f;
        private Rect lastHudPanelRect;
        private Rect hudPanelGuardRect;
        private float hudPanelGuardUntil = -1f;
        public bool HudPanelGuardActive => Time.unscaledTime < hudPanelGuardUntil;

        // Called every Update with the open panel's outer rect (Rect.zero while closed). Closing drops any pending guard,
        // so a panel reopened right away never swallows a click because of where it was before.
        private void TrackHudPanelRect(Rect now)
        {
            if (now.width <= 0f)
            {
                hudPanelGuardUntil = -1f;
            }
            else if (lastHudPanelRect.width > 0f && now.width > 0f && now != lastHudPanelRect)
            {
                hudPanelGuardRect = Rect.MinMaxRect(Mathf.Min(now.xMin, lastHudPanelRect.xMin), Mathf.Min(now.yMin, lastHudPanelRect.yMin),
                    Mathf.Max(now.xMax, lastHudPanelRect.xMax), Mathf.Max(now.yMax, lastHudPanelRect.yMax));
                hudPanelGuardUntil = Time.unscaledTime + HudPanelMoveGuardSeconds;
            }
            lastHudPanelRect = now;
        }

        // "Nhạy chuột" buttons exactly as the last repaint of the open panel drew them, with the HUD scale and screen size of
        // that repaint (zero/none otherwise). Every repaint forgets them first; opening or closing U forgets them too.
        private readonly Rect[] paintedLookSensitivity = new Rect[3];
        // "Đảo trục Y" buttons of the same repaint (same scale and screen size record).
        private readonly Rect[] paintedLookInvertY = new Rect[2];
        private readonly Rect[] paintedFieldOfView = new Rect[HudPreferencesStore.FieldOfViewPresets.Length];
        private float paintedLookScale;
        private int paintedLookWidth, paintedLookHeight;

        private void ClearPaintedLookSensitivity()
        {
            for (int i = 0; i < paintedLookSensitivity.Length; i++) paintedLookSensitivity[i] = Rect.zero;
            for (int i = 0; i < paintedLookInvertY.Length; i++) paintedLookInvertY[i] = Rect.zero;
            System.Array.Clear(paintedFieldOfView, 0, paintedFieldOfView.Length);
            paintedLookScale = 0f;
            paintedLookWidth = paintedLookHeight = 0;
        }

        private bool LookSensitivityPaintCurrent => IsHudPanelOpen && paintedLookScale > 0f && paintedLookScale == PrototypeHud.Scale
            && paintedLookWidth == PrototypeHud.ScreenWidth && paintedLookHeight == PrototypeHud.ScreenHeight;

        // Read-only (QA): the three "Nhạy chuột" button rects (70%, 100%, 140%) of the last repaint, in GUI space, only while
        // that repaint matches the current screen size and HUD scale; otherwise three empty rects. A new array per call.
        public Rect[] LookSensitivityOptions
        {
            get
            {
                var rects = new Rect[3];
                if (LookSensitivityPaintCurrent) System.Array.Copy(paintedLookSensitivity, rects, rects.Length);
                return rects;
            }
        }

        // Read-only (QA): the two "Đảo trục Y" button rects (Tắt, Bật) of the last repaint, under the same rule as
        // LookSensitivityOptions; otherwise two empty rects. A new array per call.
        public Rect[] LookInvertYOptions
        {
            get
            {
                var rects = new Rect[2];
                if (LookSensitivityPaintCurrent) System.Array.Copy(paintedLookInvertY, rects, rects.Length);
                return rects;
            }
        }

        private bool FullMapClickAllowed(Keyboard keyboard, Mouse mouse, bool personalPin)
        {
            if (!extendedControls || fieldMap == null || !fieldMap.IsOpen || PrototypeHud.NormalHudSuppressed || IsHudPanelOpen
                || (survival != null && survival.IsConditionPanelOpen) || (journal != null && journal.IsOpen)
                || (watch != null && watch.IsVisible) || mouse == null
                || mouse.rightButton.isPressed || mouse.middleButton.isPressed) return false;
            if (keyboard == null) return !personalPin;
            if (keyboard.shiftKey.isPressed != personalPin || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed) return false;
            if (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed
                || keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed
                || keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed
                || (forwardKey?.isPressed ?? false) || (backwardKey?.isPressed ?? false)
                || (leftKey?.isPressed ?? false) || (rightKey?.isPressed ?? false)) return false;
            // Same-frame map/overlay/reset/action edges still win over either click; only the pin's own Shift is allowed.
            foreach (KeyControl key in keyboard.allKeys)
                if (key.wasPressedThisFrame
                    && (!personalPin || (key != keyboard.leftShiftKey && key != keyboard.rightShiftKey))) return false;
            return true;
        }

        private bool OtherOverlayOpen => PrototypeHud.NormalHudSuppressed || fieldMap.IsOpen || (survival != null && survival.IsConditionPanelOpen)
            || (watch != null && watch.IsVisible) || (journal != null && journal.IsOpen);

        // Only the two buttons painted on the last frame are targets. The rest of the HUD stays live.
        internal Rect StationContinueRect { get; private set; }
        internal Rect StationLaterRect { get; private set; }
        private int stationPaintFrame = -1;
        private int stationChoiceFrame = -1;
        private bool stationResume;
        private Vector2Int stationScreen;
        private Mouse stationMouse;

        private void ClearStationCard()
        {
            stationPaintFrame = stationChoiceFrame = -1;
            stationMouse = null;
            StationContinueRect = StationLaterRect = Rect.zero;
        }

        private bool CanShowStationCard => activeTrip != null && activeTrip.isActiveAndEnabled && activeTrip.HasStationOffer
            && extendedControls && fieldMap != null && !OtherOverlayOpen && !IsHudPanelOpen
            && !survival.IsPreparingCampMeal && !survival.IsEatingTrailRation && !survival.IsFilteringCreekWater
            && Time.timeScale > 0f && Time.deltaTime > 0f;

        private Rect StationCardRect()
        {
            // Follow the actual left column. Wait for the route to repaint after an overlay or a layout change.
            float margin = PrototypeHud.Margin;
            Rect journey = route.JourneyRect;
            Rect elevation = route.ElevationPanelRect;
            if (journey.width <= 0f || journey.x != margin) return Rect.zero;
            bool left = fieldMap.RightRailTop > margin;
            if (left && (elevation.width <= 0f || elevation.x != margin)) return Rect.zero;
            float top = (left ? elevation.yMax : journey.yMax) + PrototypeHud.PanelGap;
            var card = new Rect(margin, top, journey.width, Mathf.Round(56f * PrototypeHud.Scale));
            return card.yMax + PrototypeHud.PanelGap <= PrototypeHud.DockTop
                && card.xMax + PrototypeHud.PanelGap <= PrototypeHud.ScreenWidth - margin - PrototypeHud.RightRailWidth
                ? card : Rect.zero;
        }

        private bool StationPressAllowed()
        {
            Mouse mouse = Mouse.current;
            if (!isActiveAndEnabled || !Application.isFocused || stationWaterOverlayAtFrameStart || !CanShowStationCard
                || stationPaintFrame < 0 || stationPaintFrame != Time.frameCount - 1
                || stationScreen.x != PrototypeHud.ScreenWidth || stationScreen.y != PrototypeHud.ScreenHeight
                || mouse == null || mouse != stationMouse || !mouse.leftButton.wasPressedThisFrame
                || mouse.rightButton.isPressed || mouse.rightButton.wasPressedThisFrame
                || mouse.middleButton.isPressed || mouse.middleButton.wasPressedThisFrame) return false;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
                foreach (KeyControl key in keyboard.allKeys)
                    if (key.isPressed || key.wasPressedThisFrame) return false;
            StationButtons(StationCardRect(), out Rect resume, out Rect later);
            return resume == StationContinueRect && later == StationLaterRect;
        }

        private bool CaptureStationChoice(Vector2 pointer)
        {
            bool resume = StationContinueRect.Contains(pointer);
            if ((!resume && !StationLaterRect.Contains(pointer)) || !StationPressAllowed()) return false;
            stationResume = resume;
            stationChoiceFrame = Time.frameCount;
            return true;
        }

        // Recheck after movement and overlay updates. Never carry a press into another frame.
        internal bool TryGetStationChoice(out bool resume)
        {
            resume = stationResume;
            return stationChoiceFrame == Time.frameCount && StationPressAllowed();
        }

        private static void StationButtons(Rect card, out Rect resume, out Rect later)
        {
            float pad = Mathf.Round(8f * PrototypeHud.Scale);
            resume = new Rect(card.x + pad, card.y + pad, Mathf.Round(card.width * .58f), card.height - 2f * pad);
            later = new Rect(resume.xMax + pad, resume.y, card.xMax - resume.xMax - 2f * pad, resume.height);
        }

        private bool DrawStationCard()
        {
            // Unfocused frames draw nothing clickable: the click that focuses the Game View must never pick a choice.
            if (!Application.isFocused || !CanShowStationCard) return false;
            Rect card = StationCardRect();
            if (card.width <= 0f) return false;
            StationButtons(card, out Rect resume, out Rect later);
            PrototypeHud.DrawRoundedPanel(card, PrototypeHud.Background, PrototypeHud.WarmBorder);
            bool clipped = DrawChoice(resume, "Tiếp tục chuyến", true);
            clipped |= DrawChoice(later, "Để sau", false);
            StationContinueRect = resume;
            StationLaterRect = later;
            stationMouse = Mouse.current;
            stationScreen = new Vector2Int(PrototypeHud.ScreenWidth, PrototypeHud.ScreenHeight);
            stationPaintFrame = Time.frameCount;
            return clipped;

            bool DrawChoice(Rect button, string text, bool primary)
            {
                var visual = PrototypeHud.ResolveActionButtonVisual(true, button.Contains(Event.current.mousePosition));
                PrototypeHud.DrawRoundedPanel(button, visual.Fill, primary ? PrototypeHud.Accent : visual.Border,
                    Mathf.Round(6f * PrototypeHud.Scale), visual.BorderWidth);
                actionLabel.normal.textColor = primary ? PrototypeHud.Accent : visual.Content;
                GUI.Label(button, text, actionLabel);
                return PrototypeHud.IsTextClipped(text, actionLabel, button.width - 4f);
            }
        }

        // Returns true when the click was used by the panel or its entry.
        private bool HandleHudPanel(Keyboard keyboard, bool clicked, Vector2 pointer)
        {
            bool blocked = OtherOverlayOpen;
            if (IsHudPanelOpen && blocked)
            {
                IsHudPanelOpen = false;
                ClearPaintedLookSensitivity();
            }
            // Only the outer rect (no allocation) is needed every frame; the full layout is built for a click inside the panel.
            TrackHudPanelRect(IsHudPanelOpen ? HudPanelOuterRect() : Rect.zero);
            bool key = keyboard != null && hudPanelKey != null && hudPanelKey.wasPressedThisFrame;
            // An Esc that just lowered the wrist GPS is used up there and closes nothing else.
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame && (wrist == null || !wrist.ConsumedEscapeThisFrame);
            bool entry = clicked && HudPanelEntryRect.Contains(pointer);
            if (IsHudPanelOpen && (key || escape || entry))
            {
                IsHudPanelOpen = false;
                ClearPaintedLookSensitivity();
                return entry;
            }
            if (!IsHudPanelOpen && (key || entry) && !blocked)
            {
                IsHudPanelOpen = true;
                ClearPaintedLookSensitivity();
                return entry;
            }
            if (!IsHudPanelOpen || !clicked)
            {
                return false;
            }

            if (HudPanelGuardActive && hudPanelGuardRect.Contains(pointer))
            {
                return true;
            }
            // A press on where a "Nhạy chuột" button was last painted, when that paint no longer matches (resize, HUD scale),
            // is swallowed even outside the current panel: it never presses the guide or hotbar beneath.
            if (!LookSensitivityPaintCurrent)
            {
                foreach (Rect old in paintedLookSensitivity)
                    if (old.width > 0f && old.Contains(pointer)) return true;
                foreach (Rect old in paintedLookInvertY)
                    if (old.width > 0f && old.Contains(pointer)) return true;
                foreach (Rect old in paintedFieldOfView)
                    if (old.width > 0f && old.Contains(pointer)) return true;
            }
            if (!HudPanelOuterRect().Contains(pointer))
            {
                return false;
            }
            HudPanelLayout layout = CurrentHudPanelLayout();
            if (layout.Close.Contains(pointer))
            {
                IsHudPanelOpen = false;
                ClearPaintedLookSensitivity();
                return true;
            }
            for (int i = 0; i < layout.Size.Length; i++)
            {
                if (layout.Size[i].Contains(pointer) && PrototypeHud.StepSize(i - PrototypeHud.SizeIndex))
                {
                    SaveHudPreferences();
                }
            }
            for (int i = 0; i < layout.Opacity.Length; i++)
            {
                if (layout.Opacity[i].Contains(pointer) && i != PrototypeHud.OpacityIndex)
                {
                    while (PrototypeHud.OpacityIndex != i) PrototypeHud.CycleOpacity();
                    SaveHudPreferences();
                }
            }
            for (int i = 0; i < layout.Minimap.Length; i++)
            {
                if (layout.Minimap[i].Contains(pointer) && fieldMap.MinimapEnabled != (i == 0))
                {
                    ToggleMinimapChoice();
                }
            }
            for (int i = 0; i < layout.Compass.Length; i++)
            {
                if (layout.Compass[i].Contains(pointer) && compassPreference != (i == 0))
                {
                    ToggleCompassChoice();
                }
            }
            for (int i = 0; i < layout.Motion.Length; i++)
            {
                if (layout.Motion[i].Contains(pointer) && reducedMotionPreference != (i == 1))
                {
                    SetReducedMotionChoice(i == 1);
                }
            }
            // Only a press on the row the last repaint drew, at this scale and screen size, can choose; any other press on the
            // row (before the first paint after opening U, or after a resize) is swallowed. The current choice writes nothing.
            for (int i = 0; i < layout.LookSensitivity.Length; i++)
            {
                if (!layout.LookSensitivity[i].Contains(pointer) || !LookSensitivityPaintCurrent
                    || paintedLookSensitivity[i] != layout.LookSensitivity[i]) continue;
                int percent = HudPreferencesStore.LookSensitivityPercents[i];
                if (percent != lookSensitivityPercent) SetLookSensitivityChoice(percent);
                else survival?.ShowHudNotice($"Nhạy chuột: {percent}% · đang dùng");
            }
            for (int i = 0; i < layout.LookInvertY.Length; i++)
            {
                if (!layout.LookInvertY[i].Contains(pointer) || !LookSensitivityPaintCurrent
                    || paintedLookInvertY[i] != layout.LookInvertY[i]) continue;
                bool invert = i == 1;
                if (invert != lookInvertYPreference) SetLookInvertYChoice(invert);
                else survival?.ShowHudNotice($"Đảo trục Y: {LookInvertYChoiceNames[i]} · đang dùng");
            }
            for (int i = 0; i < layout.FieldOfView.Length; i++)
            {
                if (!layout.FieldOfView[i].Contains(pointer) || !LookSensitivityPaintCurrent
                    || paintedFieldOfView[i] != layout.FieldOfView[i]) continue;
                int degrees = HudPreferencesStore.FieldOfViewPresets[i];
                if (degrees == fieldOfViewDegrees) survival?.ShowHudNotice($"Góc nhìn: {degrees}° · đang dùng");
                else
                {
                    ApplyFieldOfView(degrees);
                    SaveHudPreferences();
                }
            }
            if (layout.Reset.Contains(pointer))
            {
                bool changed = ResetHudChoices();
                survival?.ShowHudNotice(changed ? "Tùy chỉnh HUD: đã về mặc định" : "Tùy chỉnh HUD: đang ở mặc định");
            }
            TrackHudPanelRect(HudPanelOuterRect());
            return true;
        }

        public sealed class HudPanelLayout
        {
            // Reset is the "Về mặc định" button, on the footer row under the right-hand Bật/Tắt/Giảm column.
            public Rect Panel, Header, Close, Footer, Reset;
            public Rect[] Size, Opacity, Minimap, Compass, Motion, LookSensitivity, LookInvertY, FieldOfView;
            // Non-button text: (rect, text, font size at 1080p). Buttons use 14 bold, the title 18 bold.
            public readonly List<(Rect rect, string text, int fontAt1080)> Texts = new();
        }

        public static readonly string[] MinimapChoiceNames = { "Bật", "Tắt" };
        public static readonly string[] CompassChoiceNames = { "Bật", "Tắt" };
        // Index 0 "Thường" (default, stock rise), 1 "Giảm" (reduced motion).
        public static readonly string[] MotionChoiceNames = { "Thường", "Giảm" };
        // Index i is HudPreferencesStore.LookSensitivityPercents[i]: 70%, 100% (default), 140%.
        public static readonly string[] LookSensitivityChoiceNames = { "70%", "100%", "140%" };
        // Index 0 = Tắt (default, stock pitch sign), 1 = Bật.
        public static readonly string[] LookInvertYChoiceNames = { "Tắt", "Bật" };
        private static readonly string[] FieldOfViewNames =
            System.Array.ConvertAll(HudPreferencesStore.FieldOfViewPresets, degrees => $"{degrees}°");
        public const string ResetLabel = "Về mặc định";
        private const int HudPanelRows = 8;
        // Rows of the panel before "Chuyển động" was added. The panel top is still placed for this height, so the first
        // four rows (and the header and ×) keep their exact screen positions; the new row and the footer extend downward.
        private const int AnchorHudPanelRows = 4;

        // Outer panel rect only, allocation-free: used every Update for the move guard and hit test, and by CurrentHudPanelLayout.
        // Centred above the bottom cluster and its warning banner, clear of the minimap and the right rail.
        public static Rect HudPanelOuterRect()
        {
            float s = PrototypeHud.Scale;
            float w = Mathf.Round(392f * s), headerH = Mathf.Round(44f * s), rowH = Mathf.Round(50f * s), gap = Mathf.Round(6f * s);
            // The footer row is as tall as a choice row so "Về mặc định" gets the same button height as Bật/Tắt.
            float h = headerH + rowH * HudPanelRows + rowH + gap;
            float anchorH = h - rowH * (HudPanelRows - AnchorHudPanelRows);
            float lowest = PrototypeHud.DockTop - Mathf.Round(36f * s) - PrototypeHud.PanelGap * 3f;
            // Centred as the four-row panel was; lifted only as far as the full panel must to stay clear of the dock banner.
            float y = Mathf.Round(Mathf.Max(PrototypeHud.Margin, Mathf.Min((PrototypeHud.ScreenHeight - anchorH) * .5f, lowest - h)));
            return new Rect(Mathf.Round((PrototypeHud.ScreenWidth - w) * .5f), y, w, h);
        }

        public HudPanelLayout CurrentHudPanelLayout()
        {
            float s = PrototypeHud.Scale;
            var layout = new HudPanelLayout { Panel = HudPanelOuterRect() };
            Rect p = layout.Panel;
            float w = p.width, pad = Mathf.Round(14f * s), headerH = Mathf.Round(44f * s);
            float rowH = Mathf.Round(50f * s), footerH = rowH, labelW = Mathf.Round(104f * s);
            float gap = Mathf.Round(6f * s), buttonH = Mathf.Round(34f * s);
            layout.Header = new Rect(p.x, p.y, w, headerH);
            float closeSize = Mathf.Round(28f * s);
            layout.Close = new Rect(p.xMax - pad - closeSize + Mathf.Round(4f * s), p.y + Mathf.Round((headerH - closeSize) * .5f), closeSize, closeSize);
            layout.Texts.Add((new Rect(p.x + pad, p.y, w - 2f * pad - closeSize, headerH), "Tùy chỉnh HUD", 18));

            int size = PrototypeHud.SizePresets[PrototypeHud.SizeIndex], effective = PrototypeHud.EffectiveSizePercent;
            string sizeValue = effective == size ? $"{effective}%" : $"{size}% → {effective}%";
            string opacityValue = $"{PrototypeHud.OpacityPresets[PrototypeHud.OpacityIndex]}%";
            string minimapValue = minimapKey != null ? "phím N" : "chỉ bằng chuột";
            layout.Size = Row(0, "Cỡ HUD", sizeValue, PrototypeHud.SizeNames.Length);
            layout.Opacity = Row(1, "Nền HUD", opacityValue, PrototypeHud.OpacityNames.Length);
            layout.Minimap = Row(2, "Bản đồ nhỏ", minimapValue, MinimapChoiceNames.Length);
            layout.Compass = Row(3, "La bàn", "dải trên cùng", CompassChoiceNames.Length);
            layout.Motion = Row(4, "Chuyển động", "đồng hồ GPS", MotionChoiceNames.Length);
            layout.LookSensitivity = Row(5, "Nhạy chuột", "Xoay góc nhìn", LookSensitivityChoiceNames.Length);
            layout.LookInvertY = Row(6, "Đảo trục Y", "Kéo chuột dọc", LookInvertYChoiceNames.Length);
            layout.FieldOfView = Row(7, "Góc nhìn", "FOV dọc", FieldOfViewNames.Length);
            float footerTop = p.y + headerH + rowH * HudPanelRows;
            // Still the column of the two-button rows' right-hand button, as before the three-button row was added.
            Rect right = layout.Motion[layout.Motion.Length - 1];
            layout.Reset = new Rect(right.x, Mathf.Round(footerTop + (footerH - buttonH) * .5f), right.width, buttonH);
            layout.Footer = new Rect(p.x + pad, footerTop, layout.Reset.x - gap - p.x - pad, footerH);
            layout.Texts.Add((layout.Footer, hudPanelKey != null ? "U hoặc Esc: đóng · tự lưu" : "Esc: đóng · tự lưu", 12));
            return layout;

            Rect[] Row(int index, string label, string value, int count)
            {
                float top = p.y + headerH + index * rowH;
                float half = Mathf.Round(rowH * .5f);
                layout.Texts.Add((new Rect(p.x + pad, top + Mathf.Round(4f * s), labelW, half - Mathf.Round(4f * s)), label, 16));
                layout.Texts.Add((new Rect(p.x + pad, top + half, labelW, half - Mathf.Round(6f * s)), value, 12));
                float left = p.x + pad + labelW, area = w - 2f * pad - labelW;
                float bw = Mathf.Floor((area - gap * (count - 1)) / count);
                var rects = new Rect[count];
                for (int i = 0; i < count; i++)
                    rects[i] = new Rect(left + i * (bw + gap), Mathf.Round(top + (rowH - buttonH) * .5f), bw, buttonH);
                return rects;
            }
        }

        public Rect HudPanelRect => IsHudPanelOpen ? HudPanelOuterRect() : Rect.zero;

        // U cap in the H guide header, left of H. Present whenever the guide is.
        public Rect HudPanelEntryRect
        {
            get
            {
                if (!GuideGeometry(out _, out Rect header, out _, out _, out _)) return Rect.zero;
                float s = PrototypeHud.Scale, keyH = Mathf.Round(23f * s), padding = Mathf.Round(14f * s);
                return new Rect(header.xMax - padding - keyH * 2f - Mathf.Round(6f * s), header.center.y - keyH * .5f, keyH, keyH);
            }
        }

        internal PrototypeHud.ActionButtonVisual ResolveResetButtonVisual(Rect resetRect, Vector2 mouse)
        {
            return PrototypeHud.ResolveActionButtonVisual(!HudChoicesAtDefaults, resetRect.Contains(mouse));
        }

        private bool DrawHudPanel()
        {
            if (!IsHudPanelOpen || OtherOverlayOpen)
            {
                return false;
            }
            HudPanelLayout layout = CurrentHudPanelLayout();
            float s = PrototypeHud.Scale;
            PrototypeHud.DrawRoundedPanel(layout.Panel, PrototypeHud.Background, PrototypeHud.WarmBorder);
            PrototypeHud.Fill(new Rect(layout.Panel.x + Mathf.Round(14f * s), layout.Header.yMax - 4f * s, layout.Panel.width - Mathf.Round(28f * s), 1), PrototypeHud.Divider);
            bool clipped = false;
            foreach (var (rect, text, font) in layout.Texts)
            {
                GUIStyle style = font == 18 ? guideHeading : font == 16 ? guideText : panelSmallText;
                GUI.Label(rect, text, style);
                clipped |= PrototypeHud.IsTextClipped(text, style, rect.width);
            }

            Vector2 mouse = Event.current.mousePosition;
            bool closeHover = layout.Close.Contains(mouse);
            PrototypeHud.DrawRoundedPanel(layout.Close, closeHover ? PrototypeHud.PanelHeader : PrototypeHud.BackgroundDeep,
                closeHover ? PrototypeHud.WarmBorderStrong : PrototypeHud.WarmBorder, 4f * s);
            shortcutLabel.normal.textColor = PrototypeHud.Cream;
            GUI.Label(layout.Close, "×", shortcutLabel);
            clipped |= Buttons(layout.Size, PrototypeHud.SizeNames, PrototypeHud.SizeIndex);
            clipped |= Buttons(layout.Opacity, PrototypeHud.OpacityNames, PrototypeHud.OpacityIndex);
            clipped |= Buttons(layout.Minimap, MinimapChoiceNames, fieldMap.MinimapEnabled ? 0 : 1);
            clipped |= Buttons(layout.Compass, CompassChoiceNames, compassPreference ? 0 : 1);
            clipped |= Buttons(layout.Motion, MotionChoiceNames, reducedMotionPreference ? 1 : 0);
            clipped |= Buttons(layout.LookSensitivity, LookSensitivityChoiceNames,
                System.Array.IndexOf(HudPreferencesStore.LookSensitivityPercents, lookSensitivityPercent));
            clipped |= Buttons(layout.LookInvertY, LookInvertYChoiceNames, lookInvertYPreference ? 1 : 0);
            clipped |= Buttons(layout.FieldOfView, FieldOfViewNames,
                System.Array.IndexOf(HudPreferencesStore.FieldOfViewPresets, fieldOfViewDegrees));
            System.Array.Copy(layout.FieldOfView, paintedFieldOfView, paintedFieldOfView.Length);
            System.Array.Copy(layout.LookSensitivity, paintedLookSensitivity, paintedLookSensitivity.Length);
            System.Array.Copy(layout.LookInvertY, paintedLookInvertY, paintedLookInvertY.Length);
            paintedLookScale = s;
            paintedLookWidth = PrototypeHud.ScreenWidth;
            paintedLookHeight = PrototypeHud.ScreenHeight;

            // "Về mặc định" is an action, not a choice: never drawn as selected. Uses the shared recessed disabled visual when already default.
            PrototypeHud.ActionButtonVisual resetVisual = ResolveResetButtonVisual(layout.Reset, mouse);
            PrototypeHud.DrawRoundedPanel(layout.Reset, resetVisual.Fill, resetVisual.Border, Mathf.Round(6f * s), resetVisual.BorderWidth);
            actionLabel.normal.textColor = resetVisual.Content;
            GUI.Label(layout.Reset, ResetLabel, actionLabel);
            clipped |= PrototypeHud.IsTextClipped(ResetLabel, actionLabel, layout.Reset.width - 4f);
            LastHudPanelTextClipped = clipped;
            return clipped;

            bool Buttons(Rect[] rects, string[] names, int selected)
            {
                bool any = false;
                for (int i = 0; i < rects.Length; i++)
                {
                    bool active = i == selected, hover = rects[i].Contains(mouse);
                    Color fill = active ? new Color(.125f, .073f, .008f, .97f) : hover ? PrototypeHud.PanelHeader : PrototypeHud.PanelInner;
                    Color border = active ? PrototypeHud.Accent : hover ? PrototypeHud.WarmBorderStrong : PrototypeHud.WarmBorder;
                    PrototypeHud.DrawRoundedPanel(rects[i], fill, border, Mathf.Round(6f * s), active ? 2f : 1f);
                    actionLabel.normal.textColor = active ? PrototypeHud.Accent : PrototypeHud.Cream;
                    GUI.Label(rects[i], names[i], actionLabel);
                    any |= PrototypeHud.IsTextClipped(names[i], actionLabel, rects[i].width - 4f);
                }
                return any;
            }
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
            shelterKey = ResolveShelterKey(keyboard);
            rationKey = ResolveTrailRationKey(keyboard);
            rainShellKey = rainShellWeather != null ? ResolveRainShellKey(keyboard) : null;
            crouchKey = ResolveCrouchKey(keyboard);
            headlampKey = ResolveHeadlampKey(keyboard);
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
            hudPanelKey = keyboard.FindKeyOnCurrentKeyboardLayout("u") ?? keyboard.uKey;
            if (hudPanelKey == mapKey || hudPanelKey == resetKey || hudPanelKey == viewKey || hudPanelKey == restKey
                || hudPanelKey == drinkKey || hudPanelKey == conditionKey || hudPanelKey == forwardKey || hudPanelKey == guideKey
                || hudPanelKey == backwardKey || hudPanelKey == leftKey || hudPanelKey == rightKey || hudPanelKey == opacityKey
                || hudPanelKey == minimapKey || hudPanelKey == keyboard.jKey || hudPanelKey == keyboard.gKey
                || hudPanelKey == keyboard.tabKey || hudPanelKey == keyboard.escapeKey)
                hudPanelKey = null;

            stationWaterKey = keyboard.FindKeyOnCurrentKeyboardLayout("b") ?? keyboard.bKey;
            if (stationWaterKey == mapKey || stationWaterKey == resetKey || stationWaterKey == viewKey
                || stationWaterKey == restKey || stationWaterKey == drinkKey || stationWaterKey == conditionKey
                || stationWaterKey == forwardKey || stationWaterKey == backwardKey || stationWaterKey == leftKey
                || stationWaterKey == rightKey || stationWaterKey == guideKey || stationWaterKey == opacityKey
                || stationWaterKey == minimapKey || stationWaterKey == hudPanelKey
                || stationWaterKey == keyboard.tKey || stationWaterKey == keyboard.FindKeyOnCurrentKeyboardLayout("t")
                || stationWaterKey == keyboard.jKey || stationWaterKey == keyboard.FindKeyOnCurrentKeyboardLayout("j")
                || stationWaterKey == keyboard.gKey || stationWaterKey == keyboard.FindKeyOnCurrentKeyboardLayout("g")
                || stationWaterKey == keyboard.tabKey || stationWaterKey == keyboard.escapeKey
                || stationWaterKey == keyboard.backspaceKey || stationWaterKey == keyboard.f5Key
                || stationWaterKey == keyboard.f6Key || stationWaterKey == keyboard.f9Key
                || stationWaterKey == keyboard.digit1Key || stationWaterKey == keyboard.digit2Key)
                stationWaterKey = null;

            poleKey = keyboard.FindKeyOnCurrentKeyboardLayout("k") ?? keyboard.kKey;
            if (poleKey == null || poleKey.keyCode < Key.A || poleKey.keyCode > Key.Z) { poleKey = null; return; }
            // Never steal another action via a keyboard layout's physical alias, including the optional photo P.
            const string reserved = "wasdmrvefcgjhnoutbp";
            foreach (char letter in reserved)
            {
                var physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (poleKey == physical || poleKey == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString()))
                {
                    poleKey = null;
                    return;
                }
            }
        }

        private static KeyControl ResolveShelterKey(Keyboard keyboard)
        {
            if (keyboard == null) return null;
            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("x") ?? keyboard.xKey;
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return null;
            // Yield to both physical and displayed aliases of existing actions, including optional P and K.
            const string reserved = "wasdmrvefcgjhnoutbpk";
            foreach (char letter in reserved)
            {
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString())) return null;
            }
            return candidate;
        }

        private static KeyControl ResolveTrailRationKey(Keyboard keyboard)
        {
            if (keyboard == null) return null;
            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("y") ?? keyboard.yKey;
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return null;
            // Optional ration never owns a stock layout/fallback or the portable tarp, camera or pole key.
            const string reserved = "wasdmrvefcgjhnoutbpkx";
            foreach (char letter in reserved)
            {
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString())) return null;
            }
            return candidate;
        }

        // Z yields to the physical and displayed alias of every stock or optional letter action. AZERTY (Z on W) and
        // QWERTZ (Z on Y, the ration key) therefore get no crouch key rather than a shared one.
        private static KeyControl ResolveCrouchKey(Keyboard keyboard)
        {
            if (keyboard == null) return null;
            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("z") ?? keyboard.zKey;
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return null;
            const string reserved = "wasdmrvefcgjhnoutbpkxyl";
            foreach (char letter in reserved)
            {
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString())) return null;
            }
            return candidate;
        }

        // Q yields to the physical and displayed alias of every stock or optional letter action, so AZERTY (Q on the A key)
        // gets no headlamp key rather than a shared one.
        private static KeyControl ResolveHeadlampKey(Keyboard keyboard)
        {
            if (keyboard == null) return null;
            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("q") ?? keyboard.qKey;
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return null;
            const string reserved = "wasdmrvefcgjhnoutbpkxylz";
            foreach (char letter in reserved)
            {
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString())) return null;
            }
            return candidate;
        }

        private static KeyControl ResolveRainShellKey(Keyboard keyboard)
        {
            if (keyboard == null) return null;
            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("l") ?? keyboard.lKey;
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return null;
            const string reserved = "wasdmrvefcgjhnoutbpkxy";
            foreach (char letter in reserved)
            {
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(letter.ToString())) return null;
            }
            return candidate;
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
            // Every genuine repaint first forgets the painted "Nhạy chuột" row; only a repaint that draws the open U panel
            // records it again.
            ClearPaintedLookSensitivity();
            ClearStationCard();
            if (PrototypeHud.NormalHudSuppressed)
            {
                DockRect = GuideRect = guideHeader = RestCueRect = Rect.zero;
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
                string shellCue = RainShellCueText;
                if (shellCue != null)
                    clipped |= DrawPlaceCue(ButtonRect(1), shellCue, strong: false, selected: false, out _);
                if (orbitCamera != null)
                {
                    clipped |= DrawAction(2, orbitCamera.IsFirstPerson ? "Góc 1" : "Góc 3", "V", HudIcon.Camera, orbitCamera.IsFirstPerson);
                    if (lookoutPhoto != null && lookoutPhoto.isActiveAndEnabled && lookoutPhoto.OfferShortcut
                        && !OtherOverlayOpen && !IsHudPanelOpen)
                        clipped |= DrawPlaceCue(ButtonRect(2), "P · Ảnh", strong: false, selected: false, out _);
                    else if (trekkingPole != null && poleKey != null && PoleInputAvailable)
                    {
                        string poleCue = trekkingPole.IsEquipped
                            ? trekkingPole.IsPoleVisible ? "Gậy trên tay"
                                : trekkingPole.OfferOnSlope ? "K · Cất gậy" : "Gậy đã cất"
                            : trekkingPole.OfferOnSlope ? "K · Gậy" : null;
                        if (poleCue != null) clipped |= DrawPlaceCue(ButtonRect(2), poleCue, strong: false, selected: false, out _);
                    }
                }
                if (survival != null)
                {
                    clipped |= DrawAction(3, survival.IsResting ? "Đứng" : "Nghỉ", "E", HudIcon.Rest, survival.IsResting);
                    clipped |= DrawRestCue(ButtonRect(3));
                    if (RestCueText == null && portableShelter != null && orbitCamera != null && shelterKey != null
                        && !OtherOverlayOpen && !IsHudPanelOpen && !survival.IsFilteringCreekWater)
                    {
                        string tarpCue = portableShelter.CueText(shelterKey.displayName.ToUpperInvariant(),
                            orbitCamera.Heading * Vector3.forward);
                        if (tarpCue != null) clipped |= DrawPlaceCue(ButtonRect(3), tarpCue, strong: false, selected: false, out _);
                    }
                    WaterBottleState bottle = survival.WaterBottle;
                    bool refillReady = survival.WaterRefillAvailable;
                    bool creekAction = refillReady && survival.CreekWaterNearby;
                    string drinkLabel = creekAction ? "Lọc" : refillReady ? "Lấy" : "Uống";
                    clipped |= DrawAction(4, drinkLabel, "F", HudIcon.Water, refillReady,
                        badgeCount: bottle.RemainingSips.ToString(),
                        iconAccent: !bottle.IsEmpty ? new Color(0.32f, 0.72f, 0.90f, 1f) : PrototypeHud.FlagRed);
                    string stationCue = StationWaterCueText;
                    if (stationCue != null)
                    {
                        Rect waterSlot = ButtonRect(4);
                        bool confirming = Time.unscaledTime < stationWaterConfirmUntil;
                        // Keep the original one-slot tab: some Game View sizes/fonts fit only the short confirmation.
                        if (confirming && cueStyle.CalcSize(new GUIContent(stationCue)).x + 2f > waterSlot.width)
                            stationCue = StationWaterCarryConfirmation(bottle, compact: true);
                        clipped |= DrawPlaceCue(waterSlot, stationCue, strong: true, selected: confirming, out _);
                    }
                    else if (stationWaterKey != null && !OtherOverlayOpen && !IsHudPanelOpen
                        && survival.CampMealCueText(stationWaterKey.displayName.ToUpperInvariant()) is string mealCue)
                        clipped |= DrawPlaceCue(ButtonRect(4), mealCue, strong: true,
                            selected: survival.IsPreparingCampMeal, out _);
                    else if (!OtherOverlayOpen && !IsHudPanelOpen)
                    {
                        string creekCue = survival.CreekFilterCueText;
                        if (creekCue != null)
                            clipped |= DrawPlaceCue(ButtonRect(4), creekCue, strong: true,
                                selected: survival.IsFilteringCreekWater, out _);
                    }
                    clipped |= DrawAction(5, survival.IsConditionPanelOpen ? "Đóng" : "Chỉ số", "C", HudIcon.Condition, survival.IsConditionPanelOpen);
                    if (rationKey != null && !OtherOverlayOpen && !IsHudPanelOpen && !survival.IsFilteringCreekWater
                        && !survival.IsPreparingCampMeal)
                    {
                        string rationCue = survival.TrailRationCueText(rationKey.displayName.ToUpperInvariant());
                        if (rationCue != null) clipped |= DrawPlaceCue(ButtonRect(5), rationCue, strong: false,
                            selected: survival.IsEatingTrailRation, out _);
                    }
                }
            }

            clipped |= DrawGuide();
            clipped |= DrawStationCard();
            LastHotbarTextClipped = clipped;
            DrawHudPanel();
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
            panelSmallText = new GUIStyle(guideText)
            {
                fontSize = PrototypeHud.FontSize(12), normal = { textColor = PrototypeHud.CreamMuted }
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

        // Compact layout only: these GuideRows share their line with the next row (Shift | Ctrl, C | J).
        private static bool PairsWithNextWhenCompact(int i) => i == 1 || i == 8;
        private const int CompactPairedRows = 2;

        // ValleyTrail rows after the HUD rows, each shown only while its key really works: T while the wrist GPS holds its
        // layout-aware key (it stays unbound where T would clash), F6 with the VT-01 trail survey (it also reads any sign),
        // F5/F9 with active trip save and resume (fixed function keys).
        private bool WristGuideShown => wrist != null && wrist.isActiveAndEnabled && wrist.ToggleKeyBound;
        private bool SurveyGuideShown => trailSurvey != null && trailSurvey.isActiveAndEnabled;
        private bool SaveResumeGuideShown => activeTrip != null && activeTrip.isActiveAndEnabled;

        // One line each; compact puts T | F6 on one line. F5 F9 always has its own line.
        private int TripGuideLines(bool compact)
        {
            bool wristRow = WristGuideShown, surveyRow = SurveyGuideShown;
            int lines = SaveResumeGuideShown ? 1 : 0;
            if (compact) return lines + (wristRow || surveyRow ? 1 : 0);
            return lines + (wristRow ? 1 : 0) + (surveyRow ? 1 : 0);
        }

        private static string HudSizeGuideText => $"Cỡ HUD {PrototypeHud.EffectiveSizePercent}%";

        // Guide rect, header, row height and layout; false when the guide is hidden (another overlay open). One row per line
        // while that fits at the comfortable row height. Where the ValleyTrail rows would not fit (720p), the compact layout
        // pairs Shift | Ctrl, C | J and T | F6, so it never needs more lines than the 13 HUD rows alone: wherever the guide
        // used to unfold, it still unfolds. Without ValleyTrail rows the layout is unchanged.
        private bool GuideGeometry(out Rect rect, out Rect header, out bool expanded, out float row, out bool compact)
        {
            rect = header = Rect.zero;
            expanded = compact = false;
            row = 0f;
            if (!extendedControls || fieldMap == null || OtherOverlayOpen) return false;

            float s = PrototypeHud.Scale;
            float w = PrototypeHud.GuideWidth;
            float bottom = PrototypeHud.ScreenHeight - PrototypeHud.Margin - PrototypeHud.GpsHintHeight - PrototypeHud.PanelGap;
            float headerH = Mathf.Round(46f * s);
            float padding = Mathf.Round(14f * s);
            float available = bottom - (route != null ? route.PanelRect.yMax : 0f) - PrototypeHud.PanelGap;
            float minRow = Mathf.Round(24f * s);
            int tripLines = TripGuideLines(false);
            int lines = GuideRows.Length + tripLines;
            row = Mathf.Min(Mathf.Round(32f * s), Mathf.Floor((available - headerH - padding) / lines));
            if (row < minRow && tripLines > 0)
            {
                compact = true;
                lines = GuideRows.Length - CompactPairedRows + TripGuideLines(true);
                row = Mathf.Min(Mathf.Round(32f * s), Mathf.Floor((available - headerH - padding) / lines));
            }
            expanded = !guideFolded && row >= minRow;
            float h = headerH + (expanded ? row * lines + padding : 0f);
            float x = PrototypeHud.ScreenWidth - PrototypeHud.Margin - w;
            rect = new Rect(x, bottom - h, w, h);
            header = new Rect(x, rect.y, w, headerH);
            return true;
        }

        private bool DrawGuide()
        {
            GuideRect = guideHeader = Rect.zero;
            if (!GuideGeometry(out Rect guide, out Rect headerRect, out bool expanded, out float row, out bool compact)) return false;

            float s = PrototypeHud.Scale;
            float w = PrototypeHud.GuideWidth;
            float header = headerRect.height;
            float padding = Mathf.Round(14f * s);
            float x = guide.x;
            GuideRect = guide;
            guideHeader = headerRect;
            PrototypeHud.DrawRoundedPanel(GuideRect, PrototypeHud.Background, PrototypeHud.WarmBorder);
            float keyH = Mathf.Round(23f * s);
            float left = x + padding;
            // The title stops before the U cap (HUD panel entry) that sits left of H.
            Rect entry = HudPanelEntryRect;
            Rect title = new(left, guideHeader.y, entry.x - Mathf.Round(4f * s) - left, header);
            string titleText = expanded ? "Phím điều khiển" : "Hiện hướng dẫn";
            GUI.Label(title, titleText, guideHeading);
            bool clipped = PrototypeHud.IsTextClipped(titleText, guideHeading, title.width);
            clipped |= DrawKey(new Rect(guideHeader.xMax - padding - keyH, guideHeader.center.y - keyH * .5f, keyH, keyH), "H", true);
            clipped |= DrawKey(entry, hudPanelKey != null ? "U" : "...", IsHudPanelOpen);
            if (!expanded) return clipped;

            PrototypeHud.Fill(new Rect(left, guideHeader.yMax - 4f * s, w - 2f * padding, 1), PrototypeHud.Divider);
            float col = Mathf.Round(106f * s);
            float inner = w - 2f * padding;
            // Compact halves: the left one at the text edge, the right one ending at it, a small gap between them.
            float half = Mathf.Floor((inner - Mathf.Round(4f * s)) * .5f);
            float rightHalf = left + inner - half;
            int line = 0;
            for (int i = 0; i < GuideRows.Length; i++, line++)
            {
                var (keys, action) = GuideRows[i];
                float y = LineTop(line, row, s);
                if (compact && PairsWithNextWhenCompact(i))
                {
                    clipped |= DrawGuideEntry(keys, null, action, left, y, half, row, keyH, 0f);
                    var (nextKeys, nextAction) = GuideRows[++i];
                    clipped |= DrawGuideEntry(nextKeys, null, nextAction, rightHalf, y, half, row, keyH, 0f);
                    continue;
                }
                bool sizeRow = action == null;
                action ??= HudSizeGuideText;
                if (keys == "O") action = $"Nền HUD {PrototypeHud.OpacityName}";
                if (keys == "M N" && minimapKey == null)
                {
                    // N unavailable on this layout: keep the original single-key map row.
                    keys = "M";
                    action = "Bản đồ";
                }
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
                    clipped |= DrawGuideEntry(keys, null, action, left, y, inner, row, keyH, col);
                    continue;
                }
                Rect label = new(left + col, y, inner - col, row);
                GUI.Label(label, action, guideText);
                clipped |= PrototypeHud.IsTextClipped(action, guideText, label.width);
            }

            bool wristRow = WristGuideShown, surveyRow = SurveyGuideShown;
            if (wristRow)
            {
                clipped |= compact
                    ? DrawGuideEntry("T", null, "GPS cổ tay", left, LineTop(line, row, s), half, row, keyH, 0f)
                    : DrawGuideEntry("T", null, "GPS cổ tay", left, LineTop(line++, row, s), inner, row, keyH, col);
            }
            if (surveyRow)
            {
                clipped |= compact
                    ? DrawGuideEntry("F6", null, "VT-01", wristRow ? rightHalf : left, LineTop(line, row, s), half, row, keyH, 0f)
                    : DrawGuideEntry("F6", null, "Biển / VT-01", left, LineTop(line++, row, s), inner, row, keyH, col);
            }
            if (compact && (wristRow || surveyRow)) line++;
            if (SaveResumeGuideShown)
                clipped |= DrawGuideEntry("F5", "F9", "Lưu / Tiếp tục", left, LineTop(line, row, s), inner, row, keyH, col);
            return clipped;
        }

        private float LineTop(int line, float row, float s) => guideHeader.yMax + line * row + 2f * s;

        // Key cap(s) and action in one cell. labelColumn > 0 aligns the action to the shared label column (one row per line);
        // 0 puts it just right of the caps (compact halves). secondKey adds a second cap, as in "F5 F9".
        private bool DrawGuideEntry(string keys, string secondKey, string action, float x, float y, float width, float row,
            float keyH, float labelColumn)
        {
            float s = PrototypeHud.Scale;
            float top = Mathf.Round(y + (row - keyH) * .5f);
            float keyW = Mathf.Max(keyH, shortcutLabel.CalcSize(new GUIContent(keys)).x + 11f * s);
            bool clipped = DrawKey(new Rect(x, top, keyW, keyH), keys, false);
            float capsRight = x + keyW;
            if (secondKey != null)
            {
                float secondX = capsRight + Mathf.Round(3f * s);
                float secondW = Mathf.Max(keyH, shortcutLabel.CalcSize(new GUIContent(secondKey)).x + 11f * s);
                clipped |= DrawKey(new Rect(secondX, top, secondW, keyH), secondKey, false);
                capsRight = secondX + secondW;
            }
            float labelX = labelColumn > 0f ? x + labelColumn : capsRight + Mathf.Round(6f * s);
            Rect label = new(labelX, y, x + width - labelX, row);
            GUI.Label(label, action, guideText);
            clipped |= PrototypeHud.IsTextClipped(action, guideText, label.width);
            // Caps must end before the label column, or they would sit under the action text.
            return clipped | (labelColumn > 0f && capsRight > labelX - Mathf.Round(4f * s));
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
            string text = cue == PrototypeSurvival.PlaceCue.Tent
                ? (!resting && LongTentRestAvailable ? LongTentRestCueText : survival.TentRestCueText)
                : cue == PrototypeSurvival.PlaceCue.Here ? (resting ? "Đang nghỉ" : "Ghế · E")
                : cue == PrototypeSurvival.PlaceCue.Nearby && !resting ? "Ghế gần" : null;
            RestCueText = text;
            if (text == null)
            {
                RestCueRect = Rect.zero;
                return false;
            }

            bool strong = cue == PrototypeSurvival.PlaceCue.Here || cue == PrototypeSurvival.PlaceCue.Tent;
            bool clipped = DrawPlaceCue(slot, text, strong, resting, out Rect rect);
            RestCueRect = rect;
            return clipped;
        }

        private bool DrawPlaceCue(Rect slot, string text, bool strong, bool selected, out Rect tab)
        {
            float scale = PrototypeHud.Scale;
            float textW = cueStyle.CalcSize(new GUIContent(text)).x;
            float h = Mathf.Round(20f * scale);
            // Stays within the slot's width and sits on the dock's top edge, clear of the key badge and neighbours.
            float w = Mathf.Min(Mathf.Round(textW + 14f * scale), slot.width);
            tab = new Rect(Mathf.Round(slot.center.x - w * .5f), Mathf.Round(DockRect.y - h + 1f), w, h);
            Color fill = strong && selected ? new Color(.125f, .073f, .008f, .97f) : PrototypeHud.BackgroundDeep;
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
