using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace AgricultureEstate
{
    /// <summary>Reads an estate's game state into the Domain production rules.</summary>
    internal static class EstateOutput
    {
        /// <summary>
        /// Returns the estate owner's perk multiplier for prisoner labor in <paramref name="village"/>;
        /// no perks count if the owner's hero is unknown.
        /// </summary>
        public static float CalculateMultiplier(Village village, Hero? owner)
        {
            ItemObject? primary = village.VillageType.PrimaryProduction;
            return EstateProduction.CalculateMultiplier(
                primary?.StringId,
                primary?.Type == ItemObject.ItemTypeEnum.Horse,
                owner?.GetPerkValue(DefaultPerks.Trade.GranaryAccountant) ?? false,
                owner?.GetPerkValue(DefaultPerks.Trade.TradeyardForeman) ?? false,
                owner?.GetPerkValue(DefaultPerks.Riding.Breeder) ?? false);
        }

        /// <summary>Returns the number of goods in the estate's stockpile.</summary>
        public static int CountStored(OwnerEstate land)
        {
            int stored = 0;
            foreach (ItemRosterElement element in land.Stockpile)
                stored += element.Amount;
            return stored;
        }

        /// <summary>Returns whether the estate produces this hour; see <see cref="EstateProduction.IsProducing"/>.</summary>
        public static bool IsProducing(OwnerEstate land) =>
            land.Village is not null && EstateProduction.IsProducing(
                land.Prisoners.TotalManCount,
                land.Village.VillageState == Village.VillageStates.BeingRaided || land.Village.VillageState == Village.VillageStates.Looted,
                CountStored(land),
                land.StorageCapacity,
                land.SellToMarket);
    }
}
