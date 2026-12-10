using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem.Settlements;

namespace AgricultureEstate
{
    /// <summary>Reads an estate's game state into the Domain rent formula.</summary>
    internal static class EstateIncome
    {
        /// <summary>
        /// Returns the estate's current daily rent from land not used by prisoners,
        /// based on the village's trade tax. Looted villages pay nothing.
        /// </summary>
        public static float CalculateRent(OwnerEstate land) => EstateEconomy.CalculateRent(
            land.OwnedPlots, land.Prisoners.TotalManCount, land.Village?.TradeTaxAccumulated ?? 0f,
            EstateConfiguration.LandRentScale, land.Village?.VillageState == Village.VillageStates.Looted);
    }
}
