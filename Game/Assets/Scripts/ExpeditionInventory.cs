namespace TrekkingOnline.Prototype
{
    // A read-only value for HUD and future expedition snapshots. A full bottle is the current starter loadout.
    public readonly struct WaterBottleState
    {
        public const string ItemId = "water_bottle";
        public const int CapacitySips = 3;

        public int RemainingSips { get; }
        public bool IsEmpty => RemainingSips == 0;
        public bool IsFull => RemainingSips == CapacitySips;

        internal WaterBottleState(int remainingSips)
        {
            RemainingSips = remainingSips;
        }
    }

    // In-memory items carried on this expedition. Hydration belongs to the body, not the bottle.
    // The bottle stays in the bag when empty; there is no discard/equip or disk persistence in this slice.
    public sealed class ExpeditionInventory
    {
        private int remainingWaterSips = WaterBottleState.CapacitySips;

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

        // Only called with a validated snapshot's bottle state.
        internal void ApplyValidatedWaterBottle(WaterBottleState bottle) => remainingWaterSips = bottle.RemainingSips;

        public void ResetForNewExpedition()
        {
            remainingWaterSips = WaterBottleState.CapacitySips;
        }
    }
}
