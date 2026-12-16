namespace TrekkingOnline.Prototype
{
    // One read-only bottle quantity for the HUD, movement effort and existing active-trip snapshots. Default is full.
    public readonly struct WaterBottleState
    {
        public const string ItemId = "water_bottle";
        public const int CapacitySips = 3;
        internal const int LightSips = 1;

        public int RemainingSips { get; }
        public bool IsEmpty => RemainingSips == 0;
        public bool IsFull => RemainingSips == CapacitySips;

        // Small prototype reduction relative to the original full bottle. This is not the mass of the whole pack.
        internal float MovingStaminaFactor => RemainingSips switch { 0 => .97f, 1 => .98f, 2 => .99f, _ => 1f };

        internal WaterBottleState(int remainingSips)
        {
            RemainingSips = remainingSips;
        }
    }

    // In-memory items carried on this expedition. Hydration belongs to the body, not the bottle.
    // The container stays in the bag when empty. No extra inventory, loadout preset or save field is needed.
    public sealed class ExpeditionInventory
    {
        private int remainingWaterSips = WaterBottleState.CapacitySips;
        private bool hasTrailRation;
        public int TrailRationsRemaining => hasTrailRation ? 1 : 0;

        internal bool TryConsumeTrailRation()
        {
            if (!hasTrailRation) return false;
            hasTrailRation = false;
            return true;
        }

        internal void RestoreTrailRation(bool carried) => hasTrailRation = carried;

        // Camp meal at the ValleyTrail bench: the one ration and one already-treated sip leave together or not at all.
        internal bool TryConsumeCampMealSupplies()
        {
            if (!hasTrailRation || remainingWaterSips < 1) return false;
            hasTrailRation = false;
            remainingWaterSips--;
            return true;
        }

        public WaterBottleState WaterBottle => new(remainingWaterSips);

        public bool TryConsumeWaterSip()
        {
            if (WaterBottle.IsEmpty)
            {
                return false;
            }
            remainingWaterSips--;
            return true;
        }

        // The caller must check for a usable water source before attempting to fill this container.
        public bool TryRefillWaterBottle()
        {
            if (WaterBottle.IsFull)
            {
                return false;
            }
            remainingWaterSips = WaterBottleState.CapacitySips;
            return true;
        }

        // Caller must be explicitly preparing water at the trailhead. Set quantity, not body hydration or inventory slots.
        internal void SwitchStationWaterQuantity() => remainingWaterSips =
            remainingWaterSips == WaterBottleState.LightSips ? WaterBottleState.CapacitySips : WaterBottleState.LightSips;

        // Only called with a validated snapshot's bottle state.
        internal void ApplyValidatedWaterBottle(WaterBottleState bottle) => remainingWaterSips = bottle.RemainingSips;

        public void ResetForNewExpedition(bool suppliesTrailRation = false)
        {
            remainingWaterSips = WaterBottleState.CapacitySips;
            hasTrailRation = suppliesTrailRation;
        }
    }
}
