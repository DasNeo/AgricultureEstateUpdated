using AgricultureEstate.Application;
using AgricultureEstate.Infrastructure;

namespace AgricultureEstate
{
    /// <summary>
    /// Wires the game-independent estate commands to the game: an owner's saved <see cref="OwnerEstate"/>,
    /// the player's purse, and prices from the mod settings.
    /// </summary>
    internal static class EstateComposition
    {
        /// <summary>
        /// Creates the commands for one estate, using the current settings' prices.
        /// Cheap to create; callers make a new one per command.
        /// </summary>
        public static EstateManagement CreateManagement(OwnerEstate land) => new EstateManagement(
            new OwnerEstateStore(land), new BannerlordEstateAccount(land), new EstatePrices
            {
                PlotBuyPrice = EstateConfiguration.PlotBuyPrice,
                PlotSellPrice = EstateConfiguration.PlotSellPrice,
                UndevelopedPlotBuyPrice = EstateConfiguration.UndevelopedPlotBuyPrice,
                UndevelopedPlotSellPrice = EstateConfiguration.UndevelopedPlotSellPrice,
                ProjectCost = EstateConfiguration.ProjectCost
            });
    }
}
