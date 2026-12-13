using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeSurvival : MonoBehaviour
    {
        public const int MaxWaterSips = 3;

        private static readonly Color PanelBg = new(0.10f, 0.14f, 0.13f, 0.90f);
        private static readonly Color BarTrack = new(0.18f, 0.21f, 0.20f, 0.95f);
        private static readonly Color FatigueCapColor = new(0.32f, 0.22f, 0.22f, 0.95f);
        private static readonly Color StaminaColor = new(0.28f, 0.80f, 0.48f);
        private static readonly Color StaminaLowColor = new(0.92f, 0.56f, 0.18f);
        private static readonly Color FatigueColor = new(0.84f, 0.42f, 0.26f);
        private static readonly Color HydrationColor = new(0.26f, 0.67f, 0.90f);
        private static readonly Color HydrationLowColor = new(0.92f, 0.34f, 0.30f);

        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbitCamera;
        private Func<Vector3, bool> restSpotCheck;
        private Func<Vector3, bool> waterRefillCheck;

        private string statusNotice;
        private float noticeTimer;
        private GUIStyle boldLabel;
        private GUIStyle smallLabel;

        public float Stamina { get; private set; } = 100f;
        public float Fatigue { get; private set; }
        public float Hydration { get; private set; } = 100f;
        public int WaterSips { get; private set; } = MaxWaterSips;
        public bool IsResting { get; private set; }
        public bool IsConditionPanelOpen { get; private set; }
        public bool IsAtRestSpot { get; private set; }
        public bool CanRefillWater { get; private set; }

        public float EffectiveMaxStamina => Mathf.Clamp(100f - Fatigue * 0.65f, 25f, 100f);
        public bool IsExhausted => Stamina < 18f;
        public bool IsDehydrated => Hydration < 35f;
        public bool CanRun => Stamina > 12f && !IsResting;
        public float MovementSpeedMultiplier => IsExhausted ? 0.65f : (Stamina < 32f ? 0.85f : 1f);
        public float HydrationRecoveryMultiplier => IsDehydrated ? 0.55f : 1f;

        public void Initialize(
            PrototypeWalker player,
            PrototypeOrbitCamera camera,
            Func<Vector3, bool> isAtRestSpot = null,
            Func<Vector3, bool> isAtWaterSource = null)
        {
            walker = player;
            orbitCamera = camera;
            restSpotCheck = isAtRestSpot;
            waterRefillCheck = isAtWaterSource;
            walker.Respawned += ResetCondition;
            ResetCondition();
        }

        public void ToggleRest()
        {
            IsResting = !IsResting;
            ShowNotice(IsResting
                ? (IsAtRestSpot ? "Resting at shelter/lookout (fast recovery)" : "Resting on trail")
                : "Resumed trek");
        }

        public void StopResting()
        {
            if (IsResting)
            {
                IsResting = false;
            }
        }

        public void ToggleConditionPanel()
        {
            IsConditionPanelOpen = !IsConditionPanelOpen;
        }

        public bool DrinkOrRefill()
        {
            if (CanRefillWater && WaterSips < MaxWaterSips)
            {
                WaterSips = MaxWaterSips;
                ShowNotice("Water bottle refilled (3/3 sips)");
                return true;
            }

            if (WaterSips <= 0)
            {
                ShowNotice("Bottle empty — refill at Shelter or Mountain Creek");
                return false;
            }

            if (Hydration >= 99f)
            {
                ShowNotice("Hydration already full");
                return false;
            }

            WaterSips--;
            Hydration = Mathf.Min(100f, Hydration + 32f);
            ShowNotice($"Drank water (+32% hydration, {WaterSips}/{MaxWaterSips} sips left)");
            return true;
        }

        public void ResetCondition()
        {
            Stamina = 100f;
            Fatigue = 0f;
            Hydration = 100f;
            WaterSips = MaxWaterSips;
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
            IsAtRestSpot = restSpotCheck != null && restSpotCheck(pos);
            CanRefillWater = waterRefillCheck != null && waterRefillCheck(pos);

            float uphillDeg = walker.SignedTravelGrade > 0.02f
                ? Mathf.Asin(Mathf.Clamp01(walker.SignedTravelGrade)) * Mathf.Rad2Deg
                : 0f;

            if (IsResting)
            {
                float staminaRecover = (IsAtRestSpot ? 26f : 19f) * HydrationRecoveryMultiplier;
                float fatigueRecover = IsAtRestSpot ? 11f : 5.5f;
                Fatigue = Mathf.Max(0f, Fatigue - fatigueRecover * dt);
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + staminaRecover * dt);
                Hydration = Mathf.Max(0f, Hydration - 0.02f * dt);
                return;
            }

            bool moving = walker.CurrentSpeed > 0.15f;
            if (!moving)
            {
                float idleRecover = (IsAtRestSpot ? 14f : 10f) * HydrationRecoveryMultiplier;
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + idleRecover * dt);
                Hydration = Mathf.Max(0f, Hydration - 0.025f * dt);
                return;
            }

            // Slow walking on flat or gentle terrain allows light stamina recovery.
            if (walker.CurrentPace == PrototypeWalker.MovementPace.SlowWalk && uphillDeg < 8f && !walker.IsOffTrail)
            {
                Stamina = Mathf.Min(EffectiveMaxStamina, Stamina + 2.5f * HydrationRecoveryMultiplier * dt);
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
            Stamina = Mathf.Max(0f, Stamina - exertion * dt);
            float fatigueScale = IsExhausted ? 0.24f : 0.16f;
            Fatigue = Mathf.Min(100f, Fatigue + exertion * fatigueScale * dt);
            float hydrationDrain = 0.20f + exertion * 0.08f;
            Hydration = Mathf.Max(0f, Hydration - hydrationDrain * dt);
        }

        private void ShowNotice(string text)
        {
            statusNotice = text;
            noticeTimer = 3.5f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || walker == null)
            {
                return;
            }

            boldLabel ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            smallLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 11 };

            DrawMinimalHud();
            if (IsConditionPanelOpen)
            {
                DrawDetailedConditionPanel();
            }
        }

        private void DrawMinimalHud()
        {
            const float width = 264f;
            const float margin = 12f;
            string alert = GetPriorityAlert();
            float height = string.IsNullOrEmpty(alert) ? 104f : 124f;
            Rect panel = new(Screen.width - width - margin, Screen.height - height - margin, width, height);

            DrawRect(panel, PanelBg);
            float x = panel.x + 10f;
            float y = panel.y + 8f;
            float innerW = width - 20f;

            DrawStaminaBar(x, y, innerW);
            y += 22f;
            DrawMeter(x, y, innerW, "Fatigue", Fatigue, 100f, FatigueColor, $"{Fatigue:F0}%");
            y += 22f;
            DrawMeter(x, y, innerW, "Hydration", Hydration, 100f,
                IsDehydrated ? HydrationLowColor : HydrationColor, $"{Hydration:F0}%  ({WaterSips}/{MaxWaterSips})");
            y += 24f;

            string viewTag = orbitCamera != null && orbitCamera.IsFirstPerson ? "1P" : "3P";
            string telemetry = $"{walker.CurrentSurface}   {walker.CurrentSlopeDegrees:F0}°   {walker.CurrentPace}   [{viewTag}]";
            GUI.Label(new Rect(x, y, innerW, 20f), telemetry, smallLabel);

            if (!string.IsNullOrEmpty(alert))
            {
                GUI.Label(new Rect(x, y + 18f, innerW, 20f), alert, boldLabel);
            }
        }

        private void DrawDetailedConditionPanel()
        {
            const float width = 330f;
            const float height = 276f;
            Rect panel = new(12f, 266f, width, height);
            if (panel.yMax > Screen.height - 54f)
            {
                panel.y = Mathf.Max(12f, Screen.height - 54f - height);
            }

            DrawRect(panel, PanelBg);
            GUILayout.BeginArea(new Rect(panel.x + 10f, panel.y + 8f, panel.width - 20f, panel.height - 16f));
            GUILayout.Label("Character Condition   (C close)", boldLabel);
            GUILayout.Label($"Stamina:  {Stamina:F0}%  /  Cap {EffectiveMaxStamina:F0}%");
            GUILayout.Label($"Fatigue:  {Fatigue:F0}%   (reduces max stamina)");
            GUILayout.Label($"Hydration:  {Hydration:F0}%   Water: {WaterSips}/{MaxWaterSips} sips");
            GUILayout.Label($"Pace:  {walker.CurrentPace}   Speed: {walker.CurrentSpeed:F1} m/s");
            GUILayout.Label($"Surface:  {walker.CurrentSurface}   Slope: {walker.CurrentSlopeDegrees:F1}°");
            GUILayout.Label($"Slope speed factor:  {walker.CurrentSlopeSpeedFactor * 100f:F0}%");
            GUILayout.Label($"Stamina recovery rate:  {HydrationRecoveryMultiplier * 100f:F0}%");
            GUILayout.Label(IsAtRestSpot
                ? "Rest spot:  Shelter / Lookout bonus active"
                : "Rest spot:  Open trail (press E to rest)");
            GUILayout.Label(CanRefillWater
                ? "Water source:  In range (press F to refill)"
                : "Water source:  Refill at Shelter or Creek");
            GUILayout.Label("Controls:  Shift Run   Ctrl Slow   V 1P/3P   E Rest   F Drink", smallLabel);
            GUILayout.EndArea();
        }

        private void DrawStaminaBar(float x, float y, float width)
        {
            GUI.Label(new Rect(x, y - 2f, 68f, 20f), "Stamina", smallLabel);
            Rect bar = new(x + 68f, y + 2f, width - 134f, 12f);
            DrawRect(bar, BarTrack);

            float capRatio = Mathf.Clamp01(EffectiveMaxStamina / 100f);
            if (capRatio < 0.995f)
            {
                Rect blocked = new(bar.x + bar.width * capRatio, bar.y, bar.width * (1f - capRatio), bar.height);
                DrawRect(blocked, FatigueCapColor);
            }

            float fillRatio = Mathf.Clamp01(Stamina / 100f);
            DrawRect(new Rect(bar.x, bar.y, bar.width * fillRatio, bar.height),
                IsExhausted ? StaminaLowColor : StaminaColor);

            GUI.Label(new Rect(bar.xMax + 6f, y - 2f, 62f, 20f), $"{Stamina:F0}/{EffectiveMaxStamina:F0}", smallLabel);
        }

        private void DrawMeter(float x, float y, float width, string label, float value, float max, Color fill, string readout)
        {
            GUI.Label(new Rect(x, y - 2f, 68f, 20f), label, smallLabel);
            Rect bar = new(x + 68f, y + 2f, width - 134f, 12f);
            DrawRect(bar, BarTrack);
            float ratio = Mathf.Clamp01(value / max);
            DrawRect(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), fill);
            GUI.Label(new Rect(bar.xMax + 6f, y - 2f, 66f, 20f), readout, smallLabel);
        }

        private string GetPriorityAlert()
        {
            if (!string.IsNullOrEmpty(statusNotice))
            {
                return statusNotice;
            }
            if (IsExhausted)
            {
                return "! Low stamina — slow down or Rest (E)";
            }
            if (IsDehydrated)
            {
                return "! Thirsty — Drink (F) or refill";
            }
            if (walker.IsOffTrail)
            {
                return "Off trail — rough terrain (slower)";
            }
            if (CanRefillWater && WaterSips < MaxWaterSips)
            {
                return "Near water — press F to refill";
            }
            return null;
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void OnDestroy()
        {
            if (walker != null)
            {
                walker.Respawned -= ResetCondition;
            }
        }
    }
}
