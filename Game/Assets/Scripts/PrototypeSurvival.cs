using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeSurvival : MonoBehaviour
    {
        public const int MaxWaterSips = 3;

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
        private PrototypeFieldMap fieldMap;
        private GUIStyle valueLabel;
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
            fieldMap = GetComponent<PrototypeFieldMap>();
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
                ? (IsAtRestSpot ? "Đang nghỉ, hồi sức nhanh" : "Đang nghỉ ven đường")
                : "Tiếp tục hành trình");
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
                ShowNotice("Đã lấy đầy nước (3/3 ngụm)");
                return true;
            }

            if (WaterSips <= 0)
            {
                ShowNotice("Hết nước. Lấy thêm ở trạm hoặc suối.");
                return false;
            }

            if (Hydration >= 99f)
            {
                ShowNotice("Bạn chưa khát");
                return false;
            }

            WaterSips--;
            Hydration = Mathf.Min(100f, Hydration + 32f);
            ShowNotice($"Đã uống nước. Còn {WaterSips}/{MaxWaterSips} ngụm.");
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

            boldLabel ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
            smallLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 11 };

            valueLabel ??= new GUIStyle(smallLabel) { alignment = TextAnchor.MiddleRight };
            DrawConditionHud();
        }

        private void DrawConditionHud()
        {
            bool mapOpen = fieldMap != null && fieldMap.IsOpen;
            const float width = PrototypeHud.StatusWidth;
            float left = mapOpen ? PrototypeHud.Margin : Screen.width - width - PrototypeHud.Margin;
            string alert = GetPriorityAlert();
            float height = 104f + (IsConditionPanelOpen ? 152f : 0f);
            bool hasAlert = !string.IsNullOrEmpty(alert);
            // On short screens the notice takes the place of the shortcut reminder.
            if (hasAlert) height += IsConditionPanelOpen ? 12f : 32f;
            Rect panel = new(left, PrototypeHud.StatusBottom(mapOpen) - height, width, height);
            PrototypeHud.Fill(panel, PrototypeHud.Background);
            float x = panel.x + 10f;
            float y = panel.y + 8f;
            const float innerW = width - 20f;

            if (IsConditionPanelOpen)
            {
                GUI.Label(new Rect(x, y, innerW, 22f), "Tình trạng cơ thể", boldLabel);
                GUI.Label(new Rect(x, y, innerW, 22f), "C   Đóng", valueLabel);
                y += 26f;
            }

            DrawStaminaBar(x, y, innerW);
            y += 22f;
            DrawMeter(x, y, innerW, "Mệt mỏi", Fatigue, 100f, FatigueColor, $"{Fatigue:F0}%");
            y += 22f;
            DrawMeter(x, y, innerW, "Nước", Hydration, 100f,
                IsDehydrated ? HydrationLowColor : HydrationColor, $"{Hydration:F0}%  ({WaterSips}/{MaxWaterSips})");
            y += 24f;

            string pace = walker.CurrentPace switch
            {
                PrototypeWalker.MovementPace.Run => "Chạy",
                PrototypeWalker.MovementPace.SlowWalk => "Đi chậm",
                PrototypeWalker.MovementPace.Walk => "Đi bộ",
                PrototypeWalker.MovementPace.Resting => "Nghỉ",
                _ => "Đứng yên"
            };
            string viewTag = orbitCamera != null && orbitCamera.IsFirstPerson ? "Góc 1" : "Góc 3";
            string telemetry = $"{walker.CurrentSurface}   {walker.CurrentSlopeDegrees:F0}°   {pace}   {viewTag}";
            GUI.Label(new Rect(x, y, innerW, 20f), telemetry, smallLabel);
            y += 20f;
            if (IsConditionPanelOpen)
            {
                PrototypeHud.Fill(new Rect(x, y, innerW, 1f), BarTrack);
                y += 4f;
                Detail("Tốc độ", $"{walker.CurrentSpeed:F1} m/s");
                Detail("Tốc độ theo dốc", $"{walker.CurrentSlopeSpeedFactor * 100f:F0}%");
                Detail("Hồi thể lực", $"{HydrationRecoveryMultiplier * 100f:F0}%");
                Detail("Nơi nghỉ", IsAtRestSpot ? "Hồi sức nhanh" : "Ven đường");
                Detail("Nguồn nước", CanRefillWater ? "Nhấn F để lấy nước" : "Trạm nghỉ hoặc suối");
                if (!hasAlert)
                {
                    GUI.Label(new Rect(x, y, innerW, 20f), "Shift  Chạy     Ctrl  Đi chậm     E  Nghỉ     F  Uống", smallLabel);
                }
            }
            if (hasAlert)
            {
                GUI.Label(new Rect(x, y, innerW, 36f), alert, boldLabel);
            }

            void Detail(string name, string value)
            {
                Rect row = new(x, y, innerW, 20f);
                GUI.Label(row, name, smallLabel);
                GUI.Label(row, value, valueLabel);
                y += 20f;
            }
        }

        private void DrawStaminaBar(float x, float y, float width)
        {
            GUI.Label(new Rect(x, y - 2f, 68f, 20f), "Thể lực", smallLabel);
            Rect bar = new(x + 68f, y + 2f, width - 134f, 12f);
            PrototypeHud.Fill(bar, BarTrack);

            float capRatio = Mathf.Clamp01(EffectiveMaxStamina / 100f);
            if (capRatio < 0.995f)
            {
                Rect blocked = new(bar.x + bar.width * capRatio, bar.y, bar.width * (1f - capRatio), bar.height);
                PrototypeHud.Fill(blocked, FatigueCapColor);
            }

            float fillRatio = Mathf.Clamp01(Stamina / 100f);
            PrototypeHud.Fill(new Rect(bar.x, bar.y, bar.width * fillRatio, bar.height),
                IsExhausted ? StaminaLowColor : StaminaColor);

            GUI.Label(new Rect(bar.xMax + 6f, y - 2f, 62f, 20f), $"{Stamina:F0}/{EffectiveMaxStamina:F0}", smallLabel);
        }

        private void DrawMeter(float x, float y, float width, string label, float value, float max, Color fill, string readout)
        {
            GUI.Label(new Rect(x, y - 2f, 68f, 20f), label, smallLabel);
            Rect bar = new(x + 68f, y + 2f, width - 134f, 12f);
            PrototypeHud.Fill(bar, BarTrack);
            float ratio = Mathf.Clamp01(value / max);
            PrototypeHud.Fill(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), fill);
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
                return "Sắp kiệt sức. Đi chậm hoặc nghỉ (E).";
            }
            if (IsDehydrated)
            {
                return "Đang khát. Uống nước (F).";
            }
            if (walker.IsOffTrail)
            {
                return "Ngoài đường mòn, di chuyển chậm hơn";
            }
            if (CanRefillWater && WaterSips < MaxWaterSips)
            {
                return "Gần nguồn nước. Nhấn F để lấy thêm.";
            }
            return null;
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
