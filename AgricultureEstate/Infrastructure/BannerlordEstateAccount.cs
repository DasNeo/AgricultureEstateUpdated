using AgricultureEstate.Application;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

namespace AgricultureEstate.Infrastructure
{
    /// <summary>
    /// The player's purse in the game, with the estate's village as the other side of plot trades.
    /// </summary>
    internal sealed class BannerlordEstateAccount : IEstateAccount
    {
        private readonly OwnerEstate _land;

        /// <summary>Creates the purse for trades on one estate.</summary>
        public BannerlordEstateAccount(OwnerEstate land) => _land = land;

        /// <inheritdoc />
        public int Gold => Hero.MainHero.Gold;

        /// <inheritdoc />
        public void PayForProject(int amount) => GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, amount, false);

        /// <inheritdoc />
        public void BuyLand(int amount)
        {
            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, amount, false);
            _land.Village?.ChangeGold(amount);
        }

        /// <inheritdoc />
        /// <remarks>The game clamps village gold at zero, so a poor village still lets the player sell.</remarks>
        public void SellLand(int amount)
        {
            _land.Village?.ChangeGold(-amount);
            GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, amount, false);
        }
    }
}
