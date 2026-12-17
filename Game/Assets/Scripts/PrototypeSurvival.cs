using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeSurvival : MonoBehaviour
    {
        private static readonly Color FatigueCapColor = new(0.32f, 0.19f, 0.18f, 0.92f);
        private static readonly Color StaminaColor = new(0.46f, 0.69f, 0.33f, 1f);
        private static readonly Color StaminaLowColor = new(0.94f, 0.62f, 0.20f, 1f);
        private static readonly Color FatigueColor = new(0.84f, 0.46f, 0.24f, 1f);
        private static readonly Color HydrationColor = new(0.30f, 0.69f, 0.88f, 1f);
        private static readonly Color HydrationLowColor = new(0.89f, 0.28f, 0.24f, 1f);

        private readonly ExpeditionInventory inventory = new();
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private Func<Vector3, bool> restSpotCheck;
        private Func<Vector3, bool> waterRefillCheck;
        private Func<Vector3, PlaceCue> placeCue;
        private Func<Vector3, string> restPlaceName;
        private Func<Vector3, bool> tentFloor;
        private WorldClock tentClock;
        private TentRestInterval tentInterval;
        private float tentStartStamina;

        internal TentRestResult? LastTentRest { get; private set; }
        internal bool IsTrackingTentRest => tentInterval.Active;
        internal double TentRestElapsedWorldSeconds => tentInterval.ElapsedWorldSeconds;
        // Target of the tracked interval: the stock 60 world seconds, or 180 for the opt-in long rest. Never anything else.
        internal double TentRestTargetWorldSeconds => tentInterval.TargetWorldSeconds;

        internal void SetTentRest(WorldClock clock, Func<Vector3, bool> isTentFloor)
        {
            tentClock = clock;
            tentFloor = isTentFloor;
        }

        // Session scenery listens only when a real reset/accepted restore has committed a new ground pose.
        internal event Action ExpeditionRepositioned;

        public const float TrailRationBoost = 18f;
        public const float TrailRationMinimumDeficit = 8f;
        private Func<bool> dryRationSupport;
        private RationEatingAction rationEating;
        private string rationCue;
        private double rationCueUntil;

        public int TrailRationsRemaining => inventory.TrailRationsRemaining;
        public bool IsEatingTrailRation => rationEating.Active;
        public float TrailRationProgress01 => (float)rationEating.Progress;
        public int TrailRationConsumedCount { get; private set; }

        internal void SetTrailRationSupport(Func<bool> drySupport) => dryRationSupport = drySupport;
        internal void CancelTrailRation() => rationEating = default;

        // Sustained food reserve, separate from stamina and fatigue. ValleyTrail only (the same dry-ration opt-in);
        // every other course keeps 100 and the stock cap. Drains only from the Walker's accepted grounded metres.
        public const float TrailEnergyMax = 100f;
        public const float TrailEnergyPerMetre = .075f;
        public const float TrailEnergyCapThreshold = 45f;
        public const float TrailEnergyMinCapFactor = .80f;
        public const float TrailRationEnergy = 50f;
        public const float TrailRationEnergyMinimumDeficit = 10f;
        private const string TrailEnergyLowNoticeText = "Năng lượng thấp. Thể lực tối đa giảm.";
        private bool trailEnergyNoticeArmed = true;

        public bool TrailEnergyEnabled => dryRationSupport != null;
        public float TrailEnergy { get; private set; } = TrailEnergyMax;
        // Round to the nearest centi-unit: repeated loading and saving the same reserve must be stable.
        internal int TrailEnergyCenti => Mathf.Clamp(Mathf.RoundToInt(TrailEnergy * 100f), 0, ActiveTripSnapshot.FullTrailEnergyCenti);

        // 1 at or above the threshold, linear to .80 at an empty reserve. Applied on top of the stock fatigue cap.
        internal static float TrailEnergyCapFactor(float energy) =>
            !(energy < TrailEnergyCapThreshold) ? 1f
            : Mathf.Lerp(TrailEnergyMinCapFactor, 1f, Mathf.Clamp01(energy / TrailEnergyCapThreshold));

        // The single Walker call after its own CharacterController.Move. No clock or command drain.
        internal void ApplyTrailDistance(float metres)
        {
            if (!TrailEnergyEnabled || !(metres > 0f) || !float.IsFinite(metres)) return;
            TrailEnergy = Mathf.Max(0f, TrailEnergy - metres * TrailEnergyPerMetre);
            Stamina = Mathf.Min(Stamina, EffectiveMaxStamina);
            if (!trailEnergyNoticeArmed || TrailEnergy >= TrailEnergyCapThreshold) return;
            trailEnergyNoticeArmed = false;
            // Brief, once per crossing; never replaces an action confirmation or an urgent body warning.
            if (statusNotice == null && UrgentAlert == null)
                ShowNotice(TrailEnergyLowNoticeText);
        }

        private void ResetTrailEnergy(float value)
        {
            TrailEnergy = value;
            trailEnergyNoticeArmed = value >= TrailEnergyCapThreshold;
        }

        // Either the stock short-term deficit, or (ValleyTrail) a reserve missing at least 10 even at full stamina.
        private bool TrailRationNeeded => EffectiveMaxStamina - Stamina >= TrailRationMinimumDeficit
            || (TrailEnergyEnabled && TrailEnergyMax - TrailEnergy >= TrailRationEnergyMinimumDeficit);

        private void ClearTrailRationAction()
        {
            CancelTrailRation();
            rationCue = null;
            rationCueUntil = 0d;
        }

        private bool CanEatOnCurrentGround() =>
            walker != null && walker.IsGrounded && walker.AirborneSeconds == 0f && !walker.IsWetRockSkidding
            && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f && !IsResting && !creekFilter.Active
            && dryRationSupport != null && dryRationSupport();

        private void ShowRationCue(string cue, double seconds)
        {
            rationCue = cue;
            rationCueUntil = Time.unscaledTimeAsDouble + seconds;
        }

        internal void TryStartTrailRation()
        {
            if (TrailRationsRemaining != 1 || rationEating.Active || campMeal.Active) return;
            if (!CanEatOnCurrentGround()) { ShowRationCue("Đứng yên", 1.3d); return; }
            if (!TrailRationNeeded)
            { ShowRationCue("Chưa cần", 1.3d); return; }
            rationCue = null;
            rationEating.Start(Time.frameCount);
        }

        internal void AdvanceTrailRation(bool inputAvailable, float realDeltaTime)
        {
            if (!rationEating.Active) return;
            if (!rationEating.Advance(Time.frameCount, realDeltaTime,
                inputAvailable && TrailRationsRemaining == 1 && CanEatOnCurrentGround())) return;
            // The existing standing recovery kept running. Do not spend the ration if little need remains now.
            if (!TrailRationNeeded) { ShowRationCue("Chưa cần", 1.3d); return; }
            if (!inventory.TryConsumeTrailRation()) return;
            // One atomic commit: reserve first, then the original +18 up to the cap that reserve now allows.
            if (TrailEnergyEnabled)
            {
                TrailEnergy = Mathf.Min(TrailEnergyMax, TrailEnergy + TrailRationEnergy);
                if (TrailEnergy >= TrailEnergyCapThreshold) trailEnergyNoticeArmed = true;
            }
            Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + TrailRationBoost);
            TrailRationConsumedCount++;
            ShowRationCue("Đã ăn · 0", 2d);
        }

        internal string TrailRationCueText(string key) => rationEating.Active
            ? $"Ăn {Mathf.FloorToInt(TrailRationProgress01 * 100f)}%"
            : rationCue != null && Time.unscaledTimeAsDouble < rationCueUntil ? rationCue
            : TrailRationsRemaining == 1 ? key + " · Ăn 1" : null;

        // ValleyTrail camp meal: an optional, slower use of the same single ration at the real VT-CAMP bench dry pad.
        // Costs that ration plus one sip of drinking water already in the bottle (station water, or any F fill), and
        // gives only the existing reserve and the same +18 stamina clamp. No hydration, item, field or save of its own.
        // Offered only where it beats Y by at least 10 reserve: min(100, r+70) - min(100, r+50) >= 10  <=>  r <= 40.
        public const float CampMealEnergy = 70f;
        public const float CampMealMinimumAdvantage = 10f;
        public const float CampMealMaxReserve = TrailEnergyMax - TrailRationEnergy - CampMealMinimumAdvantage;
        private Func<Vector3, bool> campMealPad;
        private CampMealAction campMeal;
        private string campMealCue;
        private double campMealCueUntil;

        public bool IsPreparingCampMeal => campMeal.Active;
        public float CampMealProgress01 => (float)campMeal.Progress;
        public int CampMealCompletedCount { get; private set; }

        // Wired by ValleyTrail only, together with the camp scenery; null everywhere else (no B meal there).
        internal void SetCampMealPad(Func<Vector3, bool> benchDryPad) => campMealPad = benchDryPad;
        private const string CampMealStartedText = "Soạn bữa · 1 lương khô + 1 ngụm nước uống · 3,5s";

        // Abort without spending; the start line leaves the alert slot with it (another action's own notice stays).
        internal void CancelCampMeal()
        {
            if (!campMeal.Active) return;
            if (ReferenceEquals(statusNotice, CampMealStartedText)) { statusNotice = null; noticeTimer = 0f; }
            campMeal = default;
            ShowCampMealCue("Đã dừng", 1.5d);
        }

        private void ClearCampMealAction()
        {
            campMeal = default;
            campMealCue = null;
            campMealCueUntil = 0d;
        }

        // The bench pad itself: never the tent, a water source, or any place without the ValleyTrail reserve.
        internal bool IsAtCampMealPad =>
            TrailEnergyEnabled && campMealPad != null && walker != null && CurrentPlaceCue != PlaceCue.Tent
            && !CanRefillWater && campMealPad(walker.transform.position);

        // Same still, grounded, dry footing as Y (which already excludes E rest), standing upright on the bench pad.
        private bool CanPrepareCampMealHere() =>
            IsAtCampMealPad && CanEatOnCurrentGround() && !walker.IsCrouched && !rationEating.Active;

        private bool CampMealWorthwhile => TrailEnergy <= CampMealMaxReserve;

        private void ShowCampMealCue(string cue, double seconds)
        {
            campMealCue = cue;
            campMealCueUntil = Time.unscaledTimeAsDouble + seconds;
        }

        // Hint for the quick Y ration only where Y itself would actually be accepted now.
        private string QuickRationHint(string rationKey) =>
            rationKey != null && TrailRationsRemaining == 1 && TrailRationNeeded ? $" · {rationKey} ăn nhanh" : "";

        // One fresh B at the pad. Refusals only explain; nothing is spent, started or written.
        internal void TryStartCampMeal(string rationKey)
        {
            if (campMeal.Active || rationEating.Active || creekFilter.Active || !IsAtCampMealPad) return;
            if (IsResting) { ShowCampMealCue("Đứng dậy (E)", 1.3d); return; }
            if (walker.IsCrouched) { ShowCampMealCue("Đứng dậy", 1.3d); return; }
            if (!CanPrepareCampMealHere()) { ShowCampMealCue("Đứng yên", 1.3d); return; }
            if (TrailRationsRemaining != 1) { ShowNotice("Bữa trại cần 1 lương khô"); return; }
            if (!CampMealWorthwhile) { ShowNotice("Chưa cần bữa trại" + QuickRationHint(rationKey)); return; }
            if (WaterBottle.IsEmpty) { ShowNotice("Bữa trại cần 1 ngụm nước uống (F)" + QuickRationHint(rationKey)); return; }
            campMealCue = null;
            campMeal.Start(Time.frameCount);
            ShowNotice(CampMealStartedText);
        }

        internal void AdvanceCampMeal(bool inputAvailable, float realDeltaTime)
        {
            if (!campMeal.Active) return;
            bool eligible = inputAvailable && CanPrepareCampMealHere();
            if (!eligible) { CancelCampMeal(); return; }
            if (!campMeal.Advance(Time.frameCount, realDeltaTime, true)) return;
            // Re-check on the completing frame; if anything changed, keep every item and the reserve untouched.
            if (!CampMealWorthwhile) { ShowNotice("Chưa cần bữa trại"); return; }
            if (!inventory.TryConsumeCampMealSupplies()) { ShowCampMealCue("Thiếu đồ", 1.3d); return; }
            // One commit, same order as Y: reserve first, then the original +18 up to the cap that reserve now allows.
            float reserveBefore = TrailEnergy;
            TrailEnergy = Mathf.Min(TrailEnergyMax, TrailEnergy + CampMealEnergy);
            if (TrailEnergy >= TrailEnergyCapThreshold) trailEnergyNoticeArmed = true;
            Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + TrailRationBoost);
            TrailRationConsumedCount++;
            CampMealCompletedCount++;
            ShowCampMealCue("Đã ăn", 2d);
            // Report the rounded amount the clamp actually added (under +70 once the reserve is above 30), not the nominal +70.
            ShowNotice($"Đã ăn bữa trại · +{CampMealAddedReserve(reserveBefore, TrailEnergy)} năng lượng");
        }

        internal static int CampMealAddedReserve(float before, float after) => Mathf.RoundToInt(Mathf.Max(0f, after - before));

        // Situational cue on the F slot, only at the pad while the meal is still possible (or just resolved).
        internal string CampMealCueText(string key) => campMeal.Active
            ? $"Soạn bữa {Mathf.FloorToInt(CampMealProgress01 * 100f)}%"
            : campMealCue != null && Time.unscaledTimeAsDouble < campMealCueUntil ? campMealCue
            : IsAtCampMealPad && !IsResting && TrailRationsRemaining == 1 ? key + " · Bữa trại" : null;

        private Func<Vector3, bool> creekRefillSource;
        private Func<bool> dryCreekBankSupport;
        private CreekFilterAction creekFilter;
        private string creekFilterResult;
        private double creekFilterResultUntil;

        public bool IsFilteringCreekWater => creekFilter.Active;
        public float CreekFilterProgress01 => (float)creekFilter.Progress;
        public int CreekFilterCompletedCount { get; private set; }
        public bool CreekWaterNearby { get; private set; }

        internal string CreekFilterCueText => creekFilter.Active
            ? $"Lọc {Mathf.FloorToInt(CreekFilterProgress01 * 100f)}%"
            : creekFilterResult != null && Time.unscaledTimeAsDouble < creekFilterResultUntil ? creekFilterResult
            : CreekWaterNearby && !WaterBottle.IsFull ? "Nước suối" : null;

        internal void SetCreekFilterSource(Func<Vector3, bool> creekSource, Func<bool> bankSupport)
        {
            creekRefillSource = creekSource;
            dryCreekBankSupport = bankSupport;
            ClearCreekFilter();
        }

        internal void CancelCreekFilter() => creekFilter = default;

        private void ClearCreekFilter()
        {
            CancelCreekFilter();
            CreekWaterNearby = false;
            creekFilterResult = null;
            creekFilterResultUntil = 0d;
        }

        private void ShowCreekFilterCue(string text, double seconds)
        {
            creekFilterResult = text;
            creekFilterResultUntil = Time.unscaledTimeAsDouble + seconds;
        }

        private bool StillAtDryCreekBank()
        {
            return walker != null && walker.IsGrounded && walker.AirborneSeconds == 0f
                && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f && !IsResting && !WaterBottle.IsFull
                && creekRefillSource != null && creekRefillSource(walker.transform.position)
                && dryCreekBankSupport != null && dryCreekBankSupport();
        }

        internal void AdvanceCreekFilter(bool inputAvailable, float realDeltaTime)
        {
            if (!creekFilter.Active) return;
            // Resolve after the real movement and overlay ticks; abort wins even on the final frame.
            if (!creekFilter.Advance(Time.frameCount, realDeltaTime, inputAvailable && StillAtDryCreekBank())) return;
            if (!inventory.TryRefillWaterBottle()) return;
            CreekFilterCompletedCount++;
            ShowCreekFilterCue("Đã lọc", 2d);
        }

        private void RefreshWaterSource(Vector3 position)
        {
            CanRefillWater = waterRefillCheck != null && waterRefillCheck(position);
            CreekWaterNearby = CanRefillWater && creekRefillSource != null && creekRefillSource(position);
        }

        private string statusNotice;
        private float noticeTimer;
        private PrototypeFieldMap fieldMap;
        private PrototypeActiveTrip activeTrip;
        private PrototypeTrailSurvey survey;

        internal void SetTrailSurvey(PrototypeTrailSurvey quest) => survey = quest;

        internal void SetActiveTripHelp(PrototypeActiveTrip trip) => activeTrip = trip;
        private GUIStyle tileValueStyle;
        private GUIStyle tileCaptionStyle;
        private GUIStyle valueLabel;
        private GUIStyle boldLabel;
        private GUIStyle smallLabel;
        private GUIStyle alertStyle;
        private GUIStyle telemetryStyle;
        private int cachedScaleKey;

        // Compact horizontal bottom strip rect (always visible) + optional lower-right C details panel & warning pill.
        public Rect PanelRect { get; private set; }
        public Rect ConditionDetailRect { get; private set; }
        public Rect AlertBannerRect { get; private set; }
        public bool LastSurvivalTextClipped { get; private set; }

        public float Stamina { get; private set; } = 100f;
        public float Fatigue { get; private set; }
        public float Hydration { get; private set; } = 100f;
        public WaterBottleState WaterBottle => inventory.WaterBottle;
        internal void SwitchStationWaterQuantity() => inventory.SwitchStationWaterQuantity();
        public bool IsResting { get; private set; }
        public bool IsConditionPanelOpen { get; private set; }
        public bool IsAtRestSpot { get; private set; }
        public bool CanRefillWater { get; private set; }
        public bool WaterRefillAvailable => CanRefillWater && !WaterBottle.IsFull;

        // Stock fatigue cap, then the low-reserve factor (x1 off ValleyTrail or at >= 45); never below the stock 25 floor.
        public float EffectiveMaxStamina =>
            Mathf.Max(25f, Mathf.Clamp(100f - Fatigue * 0.65f, 25f, 100f) * TrailEnergyCapFactor(TrailEnergy));
        public bool IsExhausted => Stamina < 18f;
        public bool IsDehydrated => Hydration < 35f;

        // Body-condition warnings that must stay on screen even when the normal HUD is hidden (raised wrist GPS view).
        // Same text and order as the HUD warning banner; null when neither applies. Off-trail and water hints are not urgent.
        public const string ExhaustedAlertText = "Sắp kiệt sức. Đi chậm hoặc nghỉ (E).";
        private const string SwimExhaustedAlertText = "Sắp kiệt sức · Bơi về bờ";
        public const string DehydratedAlertText = "Đang khát. Uống nước (F).";
        public string UrgentAlert => IsExhausted
            ? (walker != null && walker.IsSurfaceSwimming ? SwimExhaustedAlertText : ExhaustedAlertText)
            : IsDehydrated ? DehydratedAlertText : null;
        public bool CanRun => Stamina > SprintRearm.Stop && !IsResting && (walker == null || !walker.SprintRearmRequired);
        public float MovementSpeedMultiplier => IsExhausted ? 0.65f : (Stamina < 32f ? 0.85f : 1f);
        public float HydrationRecoveryMultiplier => IsDehydrated ? 0.55f : 1f;

        // GDD §06 / §28 QA-02: an exposed soaked outer coat slows stamina recovery (E rest, standing, Ctrl slow walk) only.
        // Neutral through .35 wetness, smoothstep down to x.80 at .75 and beyond. Neutral in real shelter (same roof/tent
        // check the weather uses, from the current pose and seated state), with no weather in the scene, or invalid
        // wetness. Shelter restores the rate at once; the coat itself dries only by the weather model. Depends on wetness,
        // not on whether it is still raining, so the slowdown stays after the shower while the coat is wet and exposed.
        public const float WetCoatNeutralThrough = .35f;
        public const float WetCoatFullAt = .75f;
        public const float WetCoatMinMultiplier = .80f;
        public const string WetCoatAdviceText = "Áo ướt, hồi sức chậm hơn · Vào chỗ trú";
        public const string WetCoatNoShelterText = "Áo ướt, hồi sức chậm hơn";
        public const string WaterRefillPromptText = "Gần nguồn nước. Nhấn F để lấy thêm.";
        private Func<double> coatWetness;
        private Func<Vector3, bool, bool> rainCover;
        private Func<bool> coldExposureWarning;
        // Read only for where the open C sheet may grow (the route card's last drawn rect); never drives the route.
        private PrototypeRoute route;

        // GDD v0.3 §20 p22: coexisting body warnings read together in the open C sheet. The banner keeps showing only the
        // single most urgent one, unchanged. Same stock conditions, no new thresholds: exhausted, dehydrated, and the
        // course's latched cold exposure while really outside rain cover. Always this order; each at most once.
        internal enum ConditionWarning { Exhausted, Dehydrated, ColdExposed }
        internal enum ConditionWarningLayout { None, Rows, Combined, Title }
        internal const int MaxConditionWarnings = 3;
        internal const string ConditionWarningCombinedPrefix = "Cảnh báo";
        private readonly ConditionWarning[] conditionWarnings = new ConditionWarning[MaxConditionWarnings];
        private readonly Rect[] conditionWarningRects = new Rect[MaxConditionWarnings];
        // Read-only observation of the last C repaint (QA): the layout used, how many warnings it showed, and their rects.
        internal ConditionWarningLayout LastConditionWarningLayout { get; private set; }
        internal int LastConditionWarningCount { get; private set; }
        internal ConditionWarning GetLastConditionWarning(int index) => conditionWarnings[index];
        internal Rect GetLastConditionWarningRect(int index) => conditionWarningRects[index];

        // Live list in priority order; returns the count. Allocation-free.
        internal int CollectConditionWarnings(ConditionWarning[] into)
        {
            int count = 0;
            if (IsExhausted) into[count++] = ConditionWarning.Exhausted;
            if (IsDehydrated) into[count++] = ConditionWarning.Dehydrated;
            if (coldExposureWarning != null && coldExposureWarning() && !IsUnderRainCover) into[count++] = ConditionWarning.ColdExposed;
            return count;
        }

        // Row label and the stock advice, shortened.
        internal static string ConditionWarningLabel(ConditionWarning warning) => warning switch
        {
            ConditionWarning.Exhausted => "Sắp kiệt sức",
            ConditionWarning.Dehydrated => "Đang khát",
            _ => "Lạnh ướt lâu"
        };

        internal static string ConditionWarningAdvice(ConditionWarning warning, bool swimming) => warning switch
        {
            ConditionWarning.Exhausted => swimming ? "Bơi về bờ" : "Đi chậm · Nghỉ E",
            ConditionWarning.Dehydrated => "Uống nước · F",
            _ => "Tìm chỗ trú"
        };

        internal static string ConditionWarningShort(ConditionWarning warning) => warning switch
        {
            ConditionWarning.Exhausted => "Kiệt sức",
            ConditionWarning.Dehydrated => "Khát",
            _ => "Lạnh ướt"
        };

        // "Cảnh báo · Kiệt sức · Khát · Lạnh ướt" for the first count entries, in order.
        internal static string ConditionWarningSummary(ConditionWarning[] warnings, int count)
        {
            string text = ConditionWarningCombinedPrefix;
            for (int i = 0; i < count; i++) text += " · " + ConditionWarningShort(warnings[i]);
            return text;
        }

        // Highest y the open C sheet may reach: under the route card as last drawn, else under the minimap/clock block.
        private float ConditionSheetCeiling()
        {
            if (route != null && route.PanelRect.width > 0f) return route.PanelRect.yMax + PrototypeHud.PanelGap;
            return fieldMap != null ? fieldMap.RightRailTop : PrototypeHud.Margin;
        }

        // The layout that fits above the stock sheet (whose top is stockTop): one row each, else one combined row, else
        // the list in the header line (no growth). None when there is no warning, so the panel stays exactly stock.
        internal static ConditionWarningLayout ChooseConditionWarningLayout(int count, float stockTop, float ceiling,
            float detailH, float gap)
        {
            if (count <= 0) return ConditionWarningLayout.None;
            if (stockTop - (count * detailH + gap) >= ceiling) return ConditionWarningLayout.Rows;
            if (count > 1 && stockTop - (detailH + gap) >= ceiling) return ConditionWarningLayout.Combined;
            return ConditionWarningLayout.Title;
        }

        // The course already owns the latched exposure warning and its clearing thresholds.
        internal void SetColdExposureWarning(Func<bool> latched) => coldExposureWarning = latched;

        // Wired by the course that also wires the weather. Not called: this scene has no coat weather (always x1).
        internal void SetWetCoatRecovery(Func<double> outerWetness01, Func<Vector3, bool, bool> isCovered)
        {
            coatWetness = outerWetness01;
            rainCover = isCovered;
        }

        internal static float WetCoatRecoveryFactor(double wetness01, bool sheltered)
        {
            if (sheltered || double.IsNaN(wetness01) || wetness01 < 0d || wetness01 > 1d) return 1f;
            if (wetness01 <= WetCoatNeutralThrough) return 1f;
            double t = Math.Min(1d, (wetness01 - WetCoatNeutralThrough) / (WetCoatFullAt - WetCoatNeutralThrough));
            t = t * t * (3d - 2d * t);
            return (float)(1d - (1d - WetCoatMinMultiplier) * t);
        }

        public bool IsUnderRainCover =>
            rainCover != null && walker != null && rainCover(walker.transform.position, IsResting);

        // Read live (no cache): right after an F9 restore or a shelter step, the very next recovery tick and the C panel
        // see the restored coat and the current cover.
        public float WetCoatRecoveryMultiplier =>
            coatWetness == null ? 1f : SampleWetCoatRecovery(IsUnderRainCover);

        private float SampleWetCoatRecovery(bool covered) =>
            coatWetness == null ? 1f : WetCoatRecoveryFactor(coatWetness(), covered);

        // This prototype affects only how quickly accumulated fatigue eases during deliberate E rest.
        // No new body state: the existing warning's wet/cold exposure timing and hysteresis remain authoritative.
        internal const float ColdExposedRestFatigueFactor = .70f;

        internal static float RestFatigueRecoveryRate(bool namedRestSpot, bool coldWetWarning, bool covered) =>
            (namedRestSpot ? 11f : 5.5f) * (coldWetWarning && !covered ? ColdExposedRestFatigueFactor : 1f);

        public bool WetCoatSlowsRecovery => WetCoatRecoveryMultiplier < .9995f;
        public float StaminaRecoveryMultiplier => HydrationRecoveryMultiplier * WetCoatRecoveryMultiplier;

        public void Initialize(
            PrototypeWalker player,
            PrototypeOrbitCamera camera,
            Func<Vector3, bool> isAtRestSpot = null,
            Func<Vector3, bool> isAtWaterSource = null)
        {
            fieldMap = GetComponent<PrototypeFieldMap>();
            route = GetComponent<PrototypeRoute>();
            walker = player;
            orbitCamera = camera;
            restSpotCheck = isAtRestSpot;
            waterRefillCheck = isAtWaterSource;
            walker.Respawned += ResetCondition;
            ResetCondition();
        }

        // Discovery cue for a named rest place, shown on the E hotbar slot (never in the warning banner).
        public enum PlaceCue { None, Nearby, Here, Tent }

        public PlaceCue CurrentPlaceCue { get; private set; }

        // Optional place-specific cue and the name used in the rest confirmation.
        public void SetPlaceHints(Func<Vector3, PlaceCue> cue, Func<Vector3, string> restPlace)
        {
            placeCue = cue;
            restPlaceName = restPlace;
        }

        public void ToggleRest()
        {
            if (IsResting)
            {
                bool stoppedTracking = tentInterval.Active;
                StopResting();
                ShowNotice(stoppedTracking ? "Dừng nghỉ lều · Xem C" : "Tiếp tục hành trình");
                return;
            }

            ClearTentRest();
            IsResting = true;
            Vector3 position = walker.transform.position;
            RefreshRestPlace(position);
            if (CurrentPlaceCue == PlaceCue.Tent && walker.CurrentSpeed <= .15f && tentClock != null
                && tentInterval.Start(tentClock.TotalWorldSeconds))
            {
                tentStartStamina = Stamina;
                ShowNotice("Nghỉ trong lều · 1 phút trong game");
                return;
            }
            string place = IsAtRestSpot && restPlaceName != null ? restPlaceName(position) : null;
            ShowNotice(CurrentPlaceCue == PlaceCue.Tent ? "Đang trú trong lều"
                : !string.IsNullOrEmpty(place) ? $"Đang nghỉ tại {place}, hồi sức nhanh"
                : IsAtRestSpot ? "Đang nghỉ, hồi sức nhanh" : "Đang nghỉ ven đường");
        }

        // GDD §21 p23 opt-in long rest: a 180-world-second tracked interval, only when a fresh E would already start the
        // stock tracked minute (grounded on the fixed tent's inner floor, still, a live world clock) and nothing else is
        // in progress. Otherwise returns false and changes nothing: no seat, no timer, no notice, nothing armed for later.
        // Everything after the start is the stock rest: same recovery, cover and coat rules, real world time only, no
        // forced stand, time jump or pause; E or movement ends it early and reports only the elapsed part. The plain E
        // path (ToggleRest) is unchanged and still tracks 60 world seconds.
        internal bool TryStartLongTentRest()
        {
            if (IsResting || walker == null || tentClock == null || tentFloor == null) return false;
            if (!walker.IsGrounded || walker.CurrentSpeed < 0f || walker.CurrentSpeed > .15f || walker.SurfaceSwimBlocksGroundActions)
                return false;
            if (creekFilter.Active || rationEating.Active || campMeal.Active) return false;
            Vector3 position = walker.transform.position;
            if (!tentFloor(position)) return false;
            var interval = default(TentRestInterval);
            if (!interval.Start(tentClock.TotalWorldSeconds, TentRestInterval.LongDuration)) return false;

            ClearTentRest();
            IsResting = true;
            RefreshRestPlace(position);
            tentInterval = interval;
            tentStartStamina = Stamina;
            ShowNotice("Nghỉ trong lều · 3 phút trong game");
            return true;
        }

        public void StopResting()
        {
            if (!IsResting) return;
            FinishTentRest(completed: false);
            IsResting = false;
            if (walker != null) RefreshRestPlace(walker.transform.position);
        }

        private void RefreshRestPlace(Vector3 position)
        {
            bool tent = walker.IsGrounded && tentFloor != null && tentFloor(position);
            IsAtRestSpot = (restSpotCheck != null && restSpotCheck(position)) || (tent && IsResting);
            CurrentPlaceCue = tent ? PlaceCue.Tent : placeCue != null ? placeCue(position) : PlaceCue.None;
        }

        private void ClearTentRest()
        {
            tentInterval = default;
            LastTentRest = null;
        }

        private void FinishTentRest(bool completed)
        {
            if (!tentInterval.Active) return;
            int gain = Mathf.RoundToInt(Mathf.Max(0f, Stamina - tentStartStamina));
            double wetness = coatWetness?.Invoke() ?? 0d;
            LastTentRest = new TentRestResult(completed, tentInterval.ElapsedWorldSeconds, gain,
                wetness >= ValleyRainModel.DryThreshold, tentInterval.TargetWorldSeconds);
            tentInterval = default;
        }

        internal string TentRestCueText => !IsResting ? "Lều · E" : LastTentRest?.Completed == true
            ? "Đủ phút · C" : tentInterval.Active ? "Trú lều · C" : "Trú lều";

        internal (string Label, string Value) RestDetail()
        {
            if (tentInterval.Active)
                return ("Nghỉ trong lều", $"{Math.Ceiling(tentInterval.TargetWorldSeconds - tentInterval.ElapsedWorldSeconds):0}s game");
            if (LastTentRest is TentRestResult last && (CurrentPlaceCue == PlaceCue.Tent || !IsResting))
                return (!last.Completed ? EarlyTentRestLabel(last)
                    : last.TargetWorldSeconds == TentRestInterval.LongDuration ? "Nghỉ lều · đủ 3 phút" : "Nghỉ lều · đủ 1 phút",
                    $"+{last.StaminaGained} lực · {(last.CoatWet ? "Áo ướt" : "Áo khô")}");
            if (IsResting && coldExposureWarning?.Invoke() == true && !IsUnderRainCover)
                return ("Nghỉ · lạnh ướt", "Hồi mệt chậm");
            return ("Nơi nghỉ", CurrentPlaceCue == PlaceCue.Tent && IsResting ? "Trú trong lều"
                : IsAtRestSpot ? "Hồi sức nhanh" : "Ven đường");
        }

        internal const string EarlyTentRestFallbackLabel = "Nghỉ lều · dừng sớm";

        // GDD §21 p23: an interrupted fixed-tent rest reads its whole elapsed game seconds against its own 60/180 target,
        // e.g. "Nghỉ lều · 8/180s". Floored, so it never rounds up into a false full interval; a non-finite, negative or
        // not-actually-short elapsed keeps the old short label. Presentation only.
        internal static string EarlyTentRestLabel(in TentRestResult last)
        {
            double elapsed = last.ElapsedWorldSeconds;
            double target = last.TargetWorldSeconds;
            if (!double.IsFinite(elapsed) || elapsed < 0d || elapsed >= target) return EarlyTentRestFallbackLabel;
            return $"Nghỉ lều · {(long)Math.Floor(elapsed)}/{(long)target}s";
        }

        public void ToggleConditionPanel()
        {
            IsConditionPanelOpen = !IsConditionPanelOpen;
        }

        public bool DrinkOrRefill() => DrinkOrRefill(allowCreekFilter: true);

        internal bool DrinkOrRefill(bool allowCreekFilter) => DrinkOrRefill(allowCreekFilter, false, out _);

        // The ordinary (non-source) outcomes of F, decided from the bottle and hydration at input time.
        internal enum OrdinaryDrink { None, Sip, Empty, NotThirsty }

        // GDD §17 p19 / §19 p21: with deferOrdinary, station refill, creek treatment and its own safety cue are decided and
        // shown here exactly as before. The ordinary outcome (sip, empty, not thirsty; same thresholds, read now) is only
        // classified: the caller completes it with CompleteQueuedDrink this same frame once the footing is known, so neither
        // a sip nor its notice happens on an unstable frame (the notice would otherwise suppress the wet-rock cue).
        internal bool DrinkOrRefill(bool allowCreekFilter, bool deferOrdinary, out OrdinaryDrink queued)
        {
            queued = OrdinaryDrink.None;
            if (creekFilter.Active) return false; // a second F or click cannot restart the action or sip from it
            // F is processed before this component's Update, so validate current position, not the HUD's last sample.
            if (!WaterBottle.IsFull && walker != null && waterRefillCheck != null
                && waterRefillCheck(walker.transform.position))
            {
                if (creekRefillSource != null && creekRefillSource(walker.transform.position))
                {
                    if (!allowCreekFilter) return false;
                    if (!StillAtDryCreekBank())
                    {
                        ShowCreekFilterCue("Đứng ở bờ", 1.7d);
                        return false; // never fall through to instant top-up or a sip in an unsafe creek pose
                    }

                    creekFilterResult = null;
                    return creekFilter.Start(Time.frameCount);
                }

                if (inventory.TryRefillWaterBottle())
                {
                    ShowNotice($"Đã lấy đầy nước ({WaterBottle.RemainingSips}/{WaterBottleState.CapacitySips} ngụm)");
                    return true;
                }
            }

            OrdinaryDrink outcome = WaterBottle.IsEmpty ? OrdinaryDrink.Empty
                : Hydration >= 99f ? OrdinaryDrink.NotThirsty : OrdinaryDrink.Sip;
            if (deferOrdinary)
            {
                queued = outcome;
                return outcome == OrdinaryDrink.Sip;
            }
            return CompleteOrdinaryDrink(outcome);
        }

        // Completes an outcome queued by DrinkOrRefill(…, true, …) without re-reading thirst: the one atomic bottle deduction
        // and +32 with its notice, or the stock refusal notice. A sip does nothing if a treatment started meanwhile.
        internal bool CompleteQueuedDrink(OrdinaryDrink queued) =>
            (queued != OrdinaryDrink.Sip || !creekFilter.Active) && CompleteOrdinaryDrink(queued);

        private bool CompleteOrdinaryDrink(OrdinaryDrink outcome)
        {
            switch (outcome)
            {
                case OrdinaryDrink.Empty:
                    ShowNotice("Hết nước. Lấy thêm ở trạm hoặc suối.");
                    return false;
                case OrdinaryDrink.NotThirsty:
                    ShowNotice("Bạn chưa khát");
                    return false;
                case OrdinaryDrink.Sip:
                    return TakeOrdinarySip();
                default:
                    return false;
            }
        }

        private bool TakeOrdinarySip()
        {
            if (!inventory.TryConsumeWaterSip())
            {
                return false;
            }

            Hydration = Mathf.Min(100f, Hydration + 32f);
            ShowNotice($"Đã uống nước. Còn {WaterBottle.RemainingSips}/{WaterBottleState.CapacitySips} ngụm.");
            return true;
        }

        internal void ApplyRestoredCondition(ActiveTripSnapshot trip)
        {
            // A save carries actual body/inventory and the physical seated posture, not local scenery or treatment.
            ExpeditionRepositioned?.Invoke();
            ClearTentRest();
            ClearCreekFilter();
            Stamina = trip.stamina;
            Fatigue = trip.fatigue;
            Hydration = trip.hydration;
            inventory.ApplyValidatedWaterBottle(new WaterBottleState(trip.remainingWaterSips));
            ClearTrailRationAction();
            ClearCampMealAction();
            inventory.RestoreTrailRation(dryRationSupport != null && trip.hasTrailRation);
            // The snapshot already passed the original invariants (stamina 0..100); only then clamp to the reduced cap.
            ResetTrailEnergy(TrailEnergyEnabled ? trip.trailEnergyCenti / 100f : TrailEnergyMax);
            Stamina = Mathf.Min(Stamina, EffectiveMaxStamina);
            IsResting = trip.activity == TripActivity.Resting;
            Vector3 pos = walker.transform.position;
            RefreshRestPlace(pos);
            RefreshWaterSource(pos);
        }

        public void ResetCondition()
        {
            ExpeditionRepositioned?.Invoke();
            ClearTentRest();
            ClearCreekFilter();
            Stamina = 100f;
            Fatigue = 0f;
            Hydration = 100f;
            ResetTrailEnergy(TrailEnergyMax);
            ClearTrailRationAction();
            ClearCampMealAction();
            inventory.ResetForNewExpedition(suppliesTrailRation: dryRationSupport != null);
            IsResting = false;
            statusNotice = null;
            noticeTimer = 0f;
        }

        private void Update()
        {
            if (walker == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (noticeTimer > 0f)
            {
                noticeTimer = Mathf.Max(0f, noticeTimer - dt);
                if (noticeTimer == 0f)
                {
                    statusNotice = null;
                }
            }

            Vector3 pos = walker.transform.position;
            RefreshRestPlace(pos);
            RefreshWaterSource(pos);

            // Swim and its compact handoff are separate from the standing idle/rest/travel formulas.
            // Earliest eligibility is sampled even if this component's Update happens before Walker's.
            if (walker.SurfaceSwimBlocksGroundActions) return;

            float uphillDeg = walker.SignedTravelGrade > 0.02f
                ? Mathf.Asin(Mathf.Clamp01(walker.SignedTravelGrade)) * Mathf.Rad2Deg
                : 0f;

            // Movement already cancels as soon as the Walker sees input. Also end the tracked rest if the real floor
            // disappears; pause/restore never awards elapsed time. Ordinary roadside and outdoor bench E are unchanged.
            if (tentInterval.Active && CurrentPlaceCue != PlaceCue.Tent)
                StopResting();

            // The recovery multiplier (and its shelter check) is read only on the gain branches below, never on drain frames.
            if (IsResting)
            {
                // Both recovery formulas see exactly the same present roof/ground support, not last-frame weather.
                bool covered = IsUnderRainCover;
                float staminaRecover = (IsAtRestSpot ? 26f : 19f)
                    * (HydrationRecoveryMultiplier * SampleWetCoatRecovery(covered));
                float fatigueRecover = RestFatigueRecoveryRate(IsAtRestSpot, coldExposureWarning?.Invoke() == true, covered);
                Fatigue = Mathf.Max(0f, Fatigue - fatigueRecover * dt);
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + staminaRecover * dt);
                Hydration = Mathf.Max(0f, Hydration - 0.02f * dt);
                // Only a report ends here. Stay seated/sheltered until the player moves or presses E; never auto-stand
                // inside the low tent, skip world time, or add any extra recovery when the minute finishes.
                if (tentInterval.Active && tentInterval.Advance(tentClock.TotalWorldSeconds, dt > 0f))
                    FinishTentRest(completed: true);
                return;
            }

            bool moving = walker.CurrentSpeed > 0.15f;
            if (!moving)
            {
                float idleRecover = (IsAtRestSpot ? 14f : 10f) * StaminaRecoveryMultiplier;
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + idleRecover * dt);
                Hydration = Mathf.Max(0f, Hydration - 0.025f * dt);
                return;
            }

            // Slow walking on flat or gentle terrain allows light stamina recovery.
            if (walker.CurrentPace == PrototypeWalker.MovementPace.SlowWalk && uphillDeg < 8f && !walker.IsOffTrail)
            {
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + 2.5f * StaminaRecoveryMultiplier * dt);
                Hydration = Mathf.Max(0f, Hydration - 0.12f * dt);
                return;
            }

            float uphillExertion = uphillDeg > 2f
                ? Mathf.Pow(uphillDeg / 10f, 1.8f) * 1.25f
                : 0f;

            float baseExertion = walker.CurrentPace switch
            {
                PrototypeWalker.MovementPace.Run => 5.5f + uphillExertion * 1.8f,
                PrototypeWalker.MovementPace.SlowWalk => 0.25f + uphillExertion * 0.55f,
                _ => 0.42f + uphillExertion
            };

            float exertion = baseExertion * walker.CurrentSurfaceExertion;
            // Weight of the real remaining water only affects the stamina cost of moving. Full x1 keeps the original
            // calculation; fatigue, water loss, recovery, movement speed and terrain handling keep their existing inputs.
            float staminaExertion = ValleyTrekkingPole.ReducedStaminaEffort(exertion, uphillExertion,
                walker.CurrentSurfaceExertion, walker.PoleSupportsMovingEffort);
            Stamina = Mathf.Max(0f, Stamina - (staminaExertion * WaterBottle.MovingStaminaFactor) * dt);
            float fatigueScale = IsExhausted ? 0.24f : 0.16f;
            Fatigue = Mathf.Min(100f, Fatigue + exertion * fatigueScale * dt);
            float hydrationDrain = 0.20f + exertion * 0.08f;
            Hydration = Mathf.Max(0f, Hydration - hydrationDrain * dt);
        }

        // Swimming only spends the existing reserve. An empty bar must never prevent egress.
        private const float SwimStaminaPerMetre = .8f;

        internal void ApplySwimDistance(float metres)
        {
            if (metres > 0f && float.IsFinite(metres))
                Stamina = Mathf.Max(0f, Stamina - metres * SwimStaminaPerMetre);
        }

        // ValleyTrail: the Walker's single call per confirmed native wet-rock slip. Same 100 saturation as the moving
        // drain; stamina only comes down to the cap that fatigue now allows (never below 25, so never into exhaustion).
        // No notice: a status notice would hide the wet-rock cue and cut the skid. E, F5 and F9 already handle fatigue.
        internal const float WetRockSlipFatigue = 5f;
        internal const string WetRockSlipChargedText = "Trượt đá ướt · Mệt hơn";

        internal void ApplyWetRockSlipFatigue()
        {
            Fatigue = Mathf.Min(100f, Fatigue + WetRockSlipFatigue);
            Stamina = Mathf.Min(Stamina, EffectiveMaxStamina);
        }

        // Short confirmation for HUD settings, shown in the same just-performed slot as other actions.
        public void ShowHudNotice(string text) => ShowNotice(text);

        private void ShowNotice(string text)
        {
            statusNotice = text;
            noticeTimer = 3.5f;
        }

        private void OnGUI()
        {
            // The raised wrist GPS view draws UrgentAlert itself; the strip, banner and C panel stay hidden meanwhile.
            if (Event.current.type != EventType.Repaint || walker == null || PrototypeHud.NormalHudSuppressed)
            {
                return;
            }

            EnsureStyles();

            int previousDepth = GUI.depth;
            GUI.depth = -4;

            bool clipped = DrawCompactBottomStrip();
            clipped |= DrawPriorityWarningBanner();

            if (IsConditionPanelOpen)
            {
                clipped |= DrawExpandedConditionDetails();
            }
            else
            {
                ConditionDetailRect = Rect.zero;
                ClearConditionWarningObservation();
            }

            LastSurvivalTextClipped = clipped;
            GUI.depth = previousDepth;
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (boldLabel != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            tileValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(19),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            tileCaptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            boldLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(15),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            smallLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.Cream }
            };
            valueLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = PrototypeHud.Cream }
            };
            telemetryStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(12),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = PrototypeHud.CreamMuted }
            };
            alertStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = PrototypeHud.Accent }
            };
        }

        private bool DrawCompactBottomStrip()
        {
            float scale = PrototypeHud.Scale;
            Rect strip = PrototypeHud.SurvivalStripRect();
            PanelRect = strip;

            PrototypeHud.DrawRoundedPanel(strip, PrototypeHud.Background, PrototypeHud.WarmBorder);

            float padX = Mathf.Round(8f * scale);
            float innerW = strip.width - padX * 2f;
            float tileW = innerW / 3f;
            bool clipped = false;

            clipped |= DrawCompactTile(
                new Rect(strip.x + padX, strip.y, tileW, strip.height),
                HudIcon.Stamina,
                IsExhausted ? StaminaLowColor : StaminaColor,
                "Thể lực",
                $"{Stamina:F0}%",
                Stamina / 100f,
                EffectiveMaxStamina / 100f);

            PrototypeHud.Fill(new Rect(strip.x + padX + tileW, strip.y + Mathf.Round(8f * scale), 1f, strip.height - Mathf.Round(16f * scale)),
                PrototypeHud.Divider);

            clipped |= DrawCompactTile(
                new Rect(strip.x + padX + tileW, strip.y, tileW, strip.height),
                HudIcon.Fatigue,
                FatigueColor,
                "Mệt mỏi",
                $"{Fatigue:F0}%",
                Fatigue / 100f,
                1f);

            PrototypeHud.Fill(new Rect(strip.x + padX + tileW * 2f, strip.y + Mathf.Round(8f * scale), 1f, strip.height - Mathf.Round(16f * scale)),
                PrototypeHud.Divider);

            clipped |= DrawCompactTile(
                new Rect(strip.x + padX + tileW * 2f, strip.y, tileW, strip.height),
                HudIcon.Droplet,
                IsDehydrated ? HydrationLowColor : HydrationColor,
                "Nước",
                $"{Hydration:F0}%",
                Hydration / 100f,
                1f);

            return clipped;
        }

        private bool DrawCompactTile(
            Rect tile,
            HudIcon icon,
            Color meterColor,
            string caption,
            string valueText,
            float fillRatio,
            float capRatio)
        {
            float scale = PrototypeHud.Scale;
            float insetX = Mathf.Round(11f * scale);
            float x = tile.x + insetX;
            float w = tile.width - insetX * 2f;

            // Row 1: Icon + bold cream value.
            float topY = tile.y + Mathf.Round(8f * scale);
            float iconSize = Mathf.Round(21f * scale);
            float valH = Mathf.Round(26f * scale);
            Rect iconRect = new(x, topY + (valH - iconSize) * 0.5f, iconSize, iconSize);
            PrototypeHud.DrawIcon(icon, iconRect, meterColor, PrototypeHud.Accent);

            Rect valRect = new(x + iconSize + Mathf.Round(8f * scale), topY, w - iconSize - Mathf.Round(8f * scale), valH);
            PrototypeHud.DrawShadowLabel(valRect, valueText, tileValueStyle);

            // Row 2: Concise Vietnamese micro-label.
            float capH = Mathf.Round(20f * scale);
            float capY = topY + valH + Mathf.Round(1f * scale);
            Rect capRect = new(x, capY, w, capH);
            GUI.Label(capRect, caption, tileCaptionStyle);

            // Row 3: Slim dark-olive meter bar.
            float barH = Mathf.Round(8f * scale);
            float barY = tile.yMax - barH - Mathf.Round(8f * scale);
            float barR = barH * 0.5f;
            Rect bar = new(x, barY, w, barH);
            PrototypeHud.DrawRoundedRect(bar, PrototypeHud.PanelInner, barR);
            PrototypeHud.DrawRoundedBorder(bar, PrototypeHud.WarmBorder, barR, 0.85f);

            if (capRatio < 0.995f)
            {
                Rect blocked = new(bar.x + bar.width * capRatio, bar.y, bar.width * (1f - capRatio), bar.height);
                PrototypeHud.DrawRoundedRect(blocked, FatigueCapColor, barR);
            }
            float clamped = Mathf.Clamp01(fillRatio);
            if (clamped > 0.01f)
            {
                PrototypeHud.DrawRoundedRect(new Rect(bar.x, bar.y, bar.width * clamped, bar.height), meterColor, barR);
            }

            return PrototypeHud.IsTextClipped(valueText, tileValueStyle, valRect.width)
                || PrototypeHud.IsTextClipped(caption, tileCaptionStyle, capRect.width);
        }

        private bool DrawPriorityWarningBanner()
        {
            string alert = GetPriorityAlert();
            if (string.IsNullOrEmpty(alert))
            {
                AlertBannerRect = Rect.zero;
                return false;
            }

            float scale = PrototypeHud.Scale;
            float textW = alertStyle.CalcSize(new GUIContent(alert)).x;
            float bannerW = Mathf.Clamp(textW + Mathf.Round(24f * scale), Mathf.Round(220f * scale), PanelRect.width + Mathf.Round(120f * scale));
            float bannerH = Mathf.Round(36f * scale);
            float x = Mathf.Clamp(PanelRect.x, PrototypeHud.Margin, Screen.width - PrototypeHud.Margin - bannerW);
            float y = Mathf.Min(PanelRect.y, PrototypeHud.DockTop) - bannerH - PrototypeHud.PanelGap;
            Rect banner = new(Mathf.Round(x), y, Mathf.Round(bannerW), bannerH);
            AlertBannerRect = banner;

            PrototypeHud.DrawRoundedPanel(banner, PrototypeHud.BackgroundDeep, PrototypeHud.Accent, Mathf.Round(6f * scale), 1.2f);
            Rect labelRect = new(banner.x + 8f, banner.y, banner.width - 16f, banner.height);
            PrototypeHud.DrawShadowLabel(labelRect, alert, alertStyle);
            return PrototypeHud.IsTextClipped(alert, alertStyle, labelRect.width);
        }

        private bool DrawExpandedConditionDetails()
        {
            float scale = PrototypeHud.Scale;
            float margin = PrototypeHud.Margin;
            float width = PrototypeHud.RightRailWidth;
            float pad = Mathf.Round(10f * scale);
            float headerH = Mathf.Round(24f * scale);
            float rowH = Mathf.Round(21f * scale);
            float detailH = Mathf.Round(19f * scale);
            float telemetryH = Mathf.Round(19f * scale);

            float height = pad * 2f + headerH + Mathf.Round(6f * scale) + rowH * 3f
                + Mathf.Round(6f * scale) + telemetryH + Mathf.Round(10f * scale) + detailH * (TrailEnergyEnabled ? 7f : 6f);
            // Warnings go between the header and the meters and the sheet grows upward by exactly that block, so every stock
            // row below keeps its screen position. Nothing changes when there is no warning.
            int warningCount = CollectConditionWarnings(conditionWarnings);
            float warningGap = Mathf.Round(4f * scale);
            ConditionWarningLayout warningLayout = ChooseConditionWarningLayout(warningCount,
                Screen.height - margin - height, ConditionSheetCeiling(), detailH, warningGap);
            float warningBlock = warningLayout == ConditionWarningLayout.Rows ? warningCount * detailH + warningGap
                : warningLayout == ConditionWarningLayout.Combined ? detailH + warningGap : 0f;
            height += warningBlock;
            ClearConditionWarningObservation();
            LastConditionWarningLayout = warningLayout;
            LastConditionWarningCount = warningCount;
            Rect panel = new(Screen.width - margin - width, Screen.height - margin - height, width, height);
            ConditionDetailRect = panel;

            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.Background, PrototypeHud.WarmBorderStrong);

            float x = panel.x + pad;
            float y = panel.y + pad;
            float innerW = width - pad * 2f;
            bool clipped = false;

            string title = warningLayout == ConditionWarningLayout.Title
                ? ConditionWarningSummary(conditionWarnings, warningCount) : "Tình trạng cơ thể";
            const string closeHint = "[C] Đóng";
            float closeW = Mathf.Round(66f * scale);
            Rect titleRect = new(x, y, innerW - closeW, headerH);
            Rect closeRect = new(x + innerW - closeW, y, closeW, headerH);
            PrototypeHud.DrawShadowLabel(titleRect, title, boldLabel);
            GUI.Label(closeRect, closeHint, valueLabel);
            clipped |= PrototypeHud.IsTextClipped(title, boldLabel, titleRect.width);
            y += headerH + Mathf.Round(2f * scale);
            PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
            y += Mathf.Round(4f * scale);

            if (warningLayout == ConditionWarningLayout.Rows)
            {
                bool swimming = walker.IsSurfaceSwimming;
                for (int i = 0; i < warningCount; i++)
                {
                    conditionWarningRects[i] = new Rect(x, y, innerW, detailH);
                    clipped |= Detail(ConditionWarningLabel(conditionWarnings[i]), ConditionWarningAdvice(conditionWarnings[i], swimming));
                }
            }
            else if (warningLayout == ConditionWarningLayout.Combined)
            {
                string summary = ConditionWarningSummary(conditionWarnings, warningCount);
                Rect summaryRect = new(x, y, innerW, detailH);
                for (int i = 0; i < warningCount; i++) conditionWarningRects[i] = summaryRect;
                GUI.Label(summaryRect, summary, valueLabel);
                clipped |= PrototypeHud.IsTextClipped(summary, valueLabel, summaryRect.width);
                y += detailH;
            }
            else if (warningLayout == ConditionWarningLayout.Title)
            {
                for (int i = 0; i < warningCount; i++) conditionWarningRects[i] = titleRect;
            }
            if (warningBlock > 0f)
            {
                PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
                y += warningGap;
            }

            clipped |= DrawStaminaBar(x, y, innerW, rowH);
            y += rowH;
            clipped |= DrawMeter(x, y, innerW, rowH, "Mệt mỏi", Fatigue, 100f, FatigueColor, $"{Fatigue:F0}%");
            y += rowH;
            clipped |= DrawMeter(x, y, innerW, rowH, "Nước", Hydration, 100f,
                IsDehydrated ? HydrationLowColor : HydrationColor, $"{Hydration:F0}% ({WaterBottle.RemainingSips}/{WaterBottleState.CapacitySips})");
            y += rowH + Mathf.Round(4f * scale);

            string pace = walker.CurrentPace switch
            {
                PrototypeWalker.MovementPace.Run => "Chạy",
                PrototypeWalker.MovementPace.Swimming => "Bơi",
                PrototypeWalker.MovementPace.SlowWalk => "Đi chậm",
                PrototypeWalker.MovementPace.Walk => "Đi bộ",
                PrototypeWalker.MovementPace.Resting => "Nghỉ",
                _ => "Đứng yên"
            };
            string viewTag = orbitCamera != null && orbitCamera.IsFirstPerson ? "Góc 1" : "Góc 3";
            string telemetry = $"{walker.CurrentSurface} · {walker.CurrentSlopeDegrees:F0}° · {pace} · {viewTag}";
            Rect telRect = new(x, y, innerW, telemetryH);
            GUI.Label(telRect, telemetry, telemetryStyle);
            clipped |= PrototypeHud.IsTextClipped(telemetry, telemetryStyle, telRect.width);
            y += telemetryH + Mathf.Round(4f * scale);

            PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
            y += Mathf.Round(6f * scale);

            clipped |= Detail("Tốc độ", $"{walker.CurrentSpeed:F1} m/s");
            clipped |= Detail("Tốc độ theo dốc", $"{walker.CurrentSlopeSpeedFactor * 100f:F0}%");
            clipped |= Detail(WetCoatSlowsRecovery ? "Hồi thể lực · áo ướt" : "Hồi thể lực", $"{StaminaRecoveryMultiplier * 100f:F0}%");
            if (TrailEnergyEnabled)
            {
                int reserve = Mathf.FloorToInt(TrailEnergy);
                clipped |= Detail("Năng lượng đường dài", TrailEnergy < TrailEnergyCapThreshold ? $"{reserve}% · thấp" : $"{reserve}%");
            }
            var rest = RestDetail();
            clipped |= Detail(rest.Label, rest.Value);
            clipped |= Detail("Nguồn nước", CanRefillWater ? "Nhấn F lấy nước" : "Trạm hoặc suối");
            string keys = activeTrip != null ? PrototypeActiveTrip.ShortcutHint : "Shift Chạy · Ctrl Chậm · E Nghỉ · F Uống";
            Rect keysRect = new(x, y, innerW, detailH);
            GUI.Label(keysRect, keys, telemetryStyle);
            clipped |= PrototypeHud.IsTextClipped(keys, telemetryStyle, keysRect.width);

            return clipped;

            bool Detail(string name, string value)
            {
                float valW = Mathf.Round(124f * scale);
                Rect leftRect = new(x, y, innerW - valW, detailH);
                Rect rightRect = new(x + innerW - valW, y, valW, detailH);
                GUI.Label(leftRect, name, telemetryStyle);
                GUI.Label(rightRect, value, valueLabel);
                y += detailH;
                return PrototypeHud.IsTextClipped(name, telemetryStyle, leftRect.width)
                    || PrototypeHud.IsTextClipped(value, valueLabel, rightRect.width);
            }
        }

        private void ClearConditionWarningObservation()
        {
            LastConditionWarningLayout = ConditionWarningLayout.None;
            LastConditionWarningCount = 0;
            for (int i = 0; i < MaxConditionWarnings; i++) conditionWarningRects[i] = Rect.zero;
        }

        private bool DrawStaminaBar(float x, float y, float width, float rowH)
        {
            float scale = PrototypeHud.Scale;
            float labelW = Mathf.Round(64f * scale);
            float readW = Mathf.Round(76f * scale);
            float barH = Mathf.Round(9f * scale);
            float barR = barH * 0.5f;

            Rect labelRect = new(x, y, labelW, rowH);
            GUI.Label(labelRect, "Thể lực", smallLabel);
            Rect bar = new(x + labelW, y + Mathf.Round((rowH - barH) * 0.5f), width - labelW - readW - 6f, barH);
            PrototypeHud.DrawRoundedRect(bar, PrototypeHud.PanelInner, barR);
            PrototypeHud.DrawRoundedBorder(bar, PrototypeHud.WarmBorder, barR, 1f);

            float capRatio = Mathf.Clamp01(EffectiveMaxStamina / 100f);
            if (capRatio < 0.995f)
            {
                Rect blocked = new(bar.x + bar.width * capRatio, bar.y, bar.width * (1f - capRatio), bar.height);
                PrototypeHud.DrawRoundedRect(blocked, FatigueCapColor, barR);
            }

            float fillRatio = Mathf.Clamp01(Stamina / 100f);
            if (fillRatio > 0.01f)
            {
                PrototypeHud.DrawRoundedRect(new Rect(bar.x, bar.y, bar.width * fillRatio, bar.height),
                    IsExhausted ? StaminaLowColor : StaminaColor, barR);
            }

            string readout = $"{Stamina:F0}/{EffectiveMaxStamina:F0}";
            Rect readRect = new(x + width - readW, y, readW, rowH);
            GUI.Label(readRect, readout, valueLabel);
            return PrototypeHud.IsTextClipped("Thể lực", smallLabel, labelRect.width)
                || PrototypeHud.IsTextClipped(readout, valueLabel, readRect.width);
        }

        private bool DrawMeter(float x, float y, float width, float rowH, string label, float value, float max, Color fill, string readout)
        {
            float scale = PrototypeHud.Scale;
            float labelW = Mathf.Round(64f * scale);
            float readW = Mathf.Round(76f * scale);
            float barH = Mathf.Round(9f * scale);
            float barR = barH * 0.5f;

            Rect labelRect = new(x, y, labelW, rowH);
            GUI.Label(labelRect, label, smallLabel);
            Rect bar = new(x + labelW, y + Mathf.Round((rowH - barH) * 0.5f), width - labelW - readW - 6f, barH);
            PrototypeHud.DrawRoundedRect(bar, PrototypeHud.PanelInner, barR);
            PrototypeHud.DrawRoundedBorder(bar, PrototypeHud.WarmBorder, barR, 1f);
            float ratio = Mathf.Clamp01(value / max);
            if (ratio > 0.01f)
            {
                PrototypeHud.DrawRoundedRect(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), fill, barR);
            }
            Rect readRect = new(x + width - readW, y, readW, rowH);
            GUI.Label(readRect, readout, valueLabel);
            return PrototypeHud.IsTextClipped(label, smallLabel, labelRect.width)
                || PrototypeHud.IsTextClipped(readout, valueLabel, readRect.width);
        }

        // Same branches as Update's stamina gains: E rest, standing still, or Ctrl slow walk on easy on-trail ground.
        private bool IsRecoveringStamina => IsResting || walker.CurrentSpeed <= 0.15f
            || (walker.CurrentPace == PrototypeWalker.MovementPace.SlowWalk && !walker.IsOffTrail
                && (walker.SignedTravelGrade <= 0.02f || Mathf.Asin(Mathf.Clamp01(walker.SignedTravelGrade)) * Mathf.Rad2Deg < 8f));

        // While a higher-priority cue or the full map occupies the HUD, the hiker won't start a hidden skid.
        internal bool CanShowWetRockCue => (fieldMap == null || !fieldMap.IsOpen) && ActionOrBodyAlert() == null;

        private string ActionOrBodyAlert()
        {
            string urgent = UrgentAlert;
            // The low-reserve crossing notice is informational: urgent fatigue/thirst always wins over it.
            if (!string.IsNullOrEmpty(statusNotice)
                && (urgent == null || !ReferenceEquals(statusNotice, TrailEnergyLowNoticeText))) return statusNotice;
            if (urgent != null) return urgent;
            return survey != null && !string.IsNullOrEmpty(survey.ContextHint) ? survey.ContextHint : null;
        }

        private string GetPriorityAlert()
        {
            string priority = ActionOrBodyAlert();
            if (priority != null) return priority;
            if (walker.WetRockWarning && (fieldMap == null || !fieldMap.IsOpen))
            {
                if (walker.IsWetRockSkidding) return "Trượt nhẹ · Nhả Shift";
                // The existing short feedback window; urgent/action alerts above still win.
                if (walker.RecentWetRockSkid)
                    return walker.WetRockSlipCharged ? WetRockSlipChargedText : "Vừa trượt · Đi chậm (Ctrl)";
                return "Đá trơn · Đi chậm (Ctrl)";
            }
            if (walker.IsOffTrail)
            {
                return "Ngoài đường mòn, di chuyển chậm hơn";
            }
            if (WaterRefillAvailable && !CreekWaterNearby)
            {
                return WaterRefillPromptText;
            }
            // Advice only while stamina is actually recovering and the coat slows it; below every existing cue (action,
            // body, survey, wet-rock, off-trail, water refill) and above only the survey progress hint. Gone once stamina
            // reaches its cap, under cover, or when the coat is dry enough. The C detail row explains it at any time.
            if (IsRecoveringStamina && Stamina < EffectiveMaxStamina - .5f && WetCoatSlowsRecovery)
            {
                return rainCover != null ? WetCoatAdviceText : WetCoatNoShelterText;
            }
            if (walker.SprintRearmHintRequested && !walker.IsSurfaceSwimming && !IsResting && (fieldMap == null || !fieldMap.IsOpen))
                return Stamina < SprintRearm.Restart ? "Chưa đủ sức chạy · Nghỉ (E)" : "Nhả rồi nhấn Shift để chạy";
            // Keep urgent/action/risk prompts ahead of cold; don't bury it under a standing progress counter.
            if (coldExposureWarning != null && coldExposureWarning() && !IsUnderRainCover)
                return ValleyColdExposure.WarningHint;
            return survey != null ? survey.ProgressHint : null;
        }

        private void OnDestroy()
        {
            if (walker != null)
            {
                walker.Respawned -= ResetCondition;
            }
        }
    }

    // Just the in-progress treatment, never an inventory item, grant, or durable save field.
    internal struct CreekFilterAction
    {
        internal const double Duration = 1.4d;
        private int lastFrame;
        private double elapsed;

        internal bool Active { get; private set; }
        internal double Progress => Active ? elapsed / Duration : 0d;

        internal bool Start(int frame)
        {
            if (Active) return false;
            Active = true;
            elapsed = 0d;
            lastFrame = frame;
            return true;
        }

        internal bool Advance(int frame, float realDelta, bool eligible)
        {
            if (!Active) return false;
            if (!eligible || !float.IsFinite(realDelta) || realDelta <= 0f)
            {
                this = default;
                return false;
            }
            if (frame == lastFrame) return false; // neither the F frame nor re-entry consumes time
            lastFrame = frame;
            elapsed += Math.Min(realDelta, .1f); // no extra treatment time from an app hitch
            if (elapsed + .000001d < Duration) return false;
            this = default;
            return true;
        }
    }

    // A brief session action only; it has no serialized progress or pending inventory writes.
    internal struct RationEatingAction
    {
        internal const double Duration = 1.2d;
        private int lastFrame;
        private double elapsed;
        internal bool Active { get; private set; }
        internal double Progress => Active ? elapsed / Duration : 0d;

        internal void Start(int frame)
        {
            if (Active) return;
            Active = true;
            elapsed = 0d;
            lastFrame = frame;
        }

        internal bool Advance(int frame, float realDelta, bool eligible)
        {
            if (!Active) return false;
            if (!eligible || !float.IsFinite(realDelta) || realDelta <= 0f)
            {
                this = default;
                return false;
            }
            if (frame == lastFrame) return false;
            lastFrame = frame;
            elapsed += Math.Min(realDelta, .1f);
            if (elapsed + .000001d < Duration) return false;
            this = default;
            return true;
        }
    }

    // The camp meal's ~3.5 s of real, unpaused, eligible time. Session-only; nothing is held or written while pending.
    internal struct CampMealAction
    {
        internal const double Duration = 3.5d;
        private int lastFrame;
        private double elapsed;
        internal bool Active { get; private set; }
        internal double Progress => Active ? elapsed / Duration : 0d;

        internal void Start(int frame)
        {
            if (Active) return;
            Active = true;
            elapsed = 0d;
            lastFrame = frame;
        }

        internal bool Advance(int frame, float realDelta, bool eligible)
        {
            if (!Active) return false;
            if (!eligible || !float.IsFinite(realDelta) || realDelta <= 0f)
            {
                this = default;
                return false;
            }
            if (frame == lastFrame) return false; // the B frame itself never counts
            lastFrame = frame;
            elapsed += Math.Min(realDelta, .1f); // no free preparation time from an app hitch
            if (elapsed + .000001d < Duration) return false;
            this = default;
            return true;
        }
    }

    internal readonly struct TentRestResult
    {
        public readonly bool Completed;
        public readonly double ElapsedWorldSeconds;
        public readonly int StaminaGained;
        public readonly bool CoatWet;
        private readonly double target;
        // The interval this result belongs to: TentRestInterval.Duration (60) or LongDuration (180).
        public double TargetWorldSeconds => TentRestInterval.ClampTarget(target);

        public TentRestResult(bool completed, double elapsed, int gained, bool coatWet)
            : this(completed, elapsed, gained, coatWet, TentRestInterval.Duration)
        {
        }

        public TentRestResult(bool completed, double elapsed, int gained, bool coatWet, double targetWorldSeconds)
        {
            Completed = completed;
            ElapsedWorldSeconds = elapsed;
            StaminaGained = gained;
            CoatWet = coatWet;
            target = TentRestInterval.ClampTarget(targetWorldSeconds);
        }
    }

    // Track live time only; no serialization, advancing the clock, coast accumulation, or recovered resources.
    internal struct TentRestInterval
    {
        public const double Duration = 60d;
        // The only other length (GDD §21 p23 opt-in long tent rest). Targets are one of these two, never arbitrary.
        public const double LongDuration = 180d;
        public bool Active { get; private set; }
        public double ElapsedWorldSeconds { get; private set; }
        private double lastClock;
        private double target;
        // 0 (a default or stock Start) and any unknown value mean the stock minute.
        public double TargetWorldSeconds => ClampTarget(target);

        public static double ClampTarget(double requested) => requested == LongDuration ? LongDuration : Duration;

        public bool Start(double now) => Start(now, Duration);

        public bool Start(double now, double targetWorldSeconds)
        {
            if (!double.IsFinite(now) || now < 0d) return false;
            lastClock = now;
            ElapsedWorldSeconds = 0d;
            target = ClampTarget(targetWorldSeconds);
            Active = true;
            return true;
        }

        // Keep the interval active until its caller has collected a result this frame.
        public bool Advance(double now, bool simulationRunning)
        {
            if (!Active || !double.IsFinite(now) || now < 0d) return false;
            double delta = now - lastClock;
            lastClock = now;
            if (!simulationRunning || delta <= 0d || delta > ValleyRainModel.MaxStepWorldSeconds) return false;
            double goal = TargetWorldSeconds;
            ElapsedWorldSeconds = Math.Min(goal, ElapsedWorldSeconds + delta);
            return ElapsedWorldSeconds >= goal;
        }
    }
}
