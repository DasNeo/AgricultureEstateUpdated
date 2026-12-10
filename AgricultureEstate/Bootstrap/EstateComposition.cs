using AgricultureEstate.Application;
using AgricultureEstate.Infrastructure;
using TaleWorlds.CampaignSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Wires the game-independent estate commands to the game: an owner's saved <see cref="OwnerEstate"/>,
    /// the owner's purse, and prices from the mod settings.
    /// </summary>
    internal static class EstateComposition
    {
        /// <summary>
        /// Creates the commands for one estate, paid by <paramref name="owner"/> (the estate owner's hero),
        /// using the current settings' prices. Cheap to create; callers make a new one per command.
        /// </summary>
        public static EstateManagement CreateManagement(OwnerEstate land, Hero owner, EstatePrices prices) =>
            new EstateManagement(new OwnerEstateStore(land), new BannerlordEstateAccount(land, owner), prices);

        internal static EstatePrices CurrentPrices() => new EstatePrices
        {
            PlotBuyPrice = EstateConfiguration.PlotBuyPrice,
            PlotSellPrice = EstateConfiguration.PlotSellPrice,
            UndevelopedPlotBuyPrice = EstateConfiguration.UndevelopedPlotBuyPrice,
            UndevelopedPlotSellPrice = EstateConfiguration.UndevelopedPlotSellPrice,
            ProjectCost = EstateConfiguration.ProjectCost
        };

        /// <summary>
        /// Creates the commands for one estate that move no gold: cancelling and advancing projects and
        /// war seizure. Works when the owner's hero is unknown.
        /// </summary>
        public static EstateManagement CreateManagement(OwnerEstate land) => new EstateManagement(
            new OwnerEstateStore(land), NoGold.Instance, new EstatePrices());

        /// <summary>A purse for commands that never pay; paying through it is a bug.</summary>
        private sealed class NoGold : IEstateAccount
        {
            public static readonly NoGold Instance = new NoGold();
            public int Gold => 0;
            public void PayForProject(int amount) => throw new System.InvalidOperationException("This estate command must not move gold.");
            public void BuyLand(int amount) => throw new System.InvalidOperationException("This estate command must not move gold.");
            public void SellLand(int amount) => throw new System.InvalidOperationException("This estate command must not move gold.");
        }
    }
}
