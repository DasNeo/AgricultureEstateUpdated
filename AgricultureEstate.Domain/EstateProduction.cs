using System;

namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Pure rules for prisoner-labor production: perk multipliers, whether an estate produces,
    /// and the expected daily output shown to the player.
    /// </summary>
    public static class EstateProduction
    {
        /// <summary>Hours of production in one campaign day.</summary>
        public const int HoursPerDay = 24;

        private static readonly string[] GranaryGoods = { "grain", "olives", "fish", "date_fruit" };
        private static readonly string[] TradeyardGoods = { "clay", "iron", "cotton", "silver" };

        /// <summary>
        /// Returns the output multiplier for a village's prisoner labor.
        /// Granary Accountant gives +20% for grain, olives, fish and date villages;
        /// Tradeyard Foreman +20% for clay, iron, cotton and silver villages;
        /// Breeder +10% for horse villages. Only the first matching bonus applies.
        /// </summary>
        /// <param name="primaryProductionId">String ID of the village's primary good.</param>
        /// <param name="primaryIsHorse">Whether the village's primary good is a horse.</param>
        /// <param name="granaryAccountant">Whether the player has the Trade Granary Accountant perk.</param>
        /// <param name="tradeyardForeman">Whether the player has the Trade Tradeyard Foreman perk.</param>
        /// <param name="breeder">Whether the player has the Riding Breeder perk.</param>
        public static float CalculateMultiplier(string? primaryProductionId, bool primaryIsHorse,
            bool granaryAccountant, bool tradeyardForeman, bool breeder)
        {
            if (granaryAccountant && Array.IndexOf(GranaryGoods, primaryProductionId) >= 0)
                return 1.2f;
            if (tradeyardForeman && Array.IndexOf(TradeyardGoods, primaryProductionId) >= 0)
                return 1.2f;
            if (breeder && primaryIsHorse)
                return 1.1f;
            return 1f;
        }

        /// <summary>
        /// Returns whether an estate produces this hour: it needs prisoners, the village must not be
        /// raided or looted, and the stockpile must have room unless goods are sold to the market.
        /// </summary>
        /// <param name="prisonerCount">Prisoners working the estate.</param>
        /// <param name="isRaidedOrLooted">Whether the village is being raided or is looted.</param>
        /// <param name="stored">Goods in the stockpile.</param>
        /// <param name="storageCapacity">Stockpile capacity.</param>
        /// <param name="sellToMarket">Whether goods are sold to the village market instead of stored.</param>
        public static bool IsProducing(int prisonerCount, bool isRaidedOrLooted, int stored, int storageCapacity, bool sellToMarket) =>
            prisonerCount > 0 && !isRaidedOrLooted && (sellToMarket || stored < storageCapacity);

        /// <summary>
        /// Returns one prisoner's chance to produce one unit in an hour, out of 10000 divided by the production scale.
        /// </summary>
        /// <param name="productionRate">The village type's rate for the good.</param>
        /// <param name="multiplier">Perk multiplier from <see cref="CalculateMultiplier"/>.</param>
        public static float CalculateHourlyChance(float productionRate, float multiplier) =>
            productionRate * 10f * multiplier;

        /// <summary>
        /// Returns the expected units of one good produced per day.
        /// </summary>
        /// <param name="prisonerCount">Prisoners working the estate.</param>
        /// <param name="productionRate">The village type's rate for the good.</param>
        /// <param name="multiplier">Perk multiplier from <see cref="CalculateMultiplier"/>.</param>
        /// <param name="productionScale">Production multiplier from the mod settings.</param>
        public static float CalculateDailyOutput(int prisonerCount, float productionRate, float multiplier, float productionScale) =>
            prisonerCount <= 0 || productionRate <= 0f
                ? 0f
                : (float)(HoursPerDay * (double)CalculateHourlyChance(productionRate, multiplier) * productionScale * prisonerCount / 10000.0);
    }
}
