using AgricultureEstate.Application;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

namespace AgricultureEstate.Infrastructure
{
    /// <summary>
    /// The estate owner's purse in the game, with the estate's village as the other side of plot trades.
    /// Gold only moves on the host: in Coop, <c>GiveGoldAction</c> does nothing on a guest.
    /// </summary>
    internal sealed class BannerlordEstateAccount : IEstateAccount
    {
        private readonly OwnerEstate _land;
        private readonly Hero _owner;

        /// <summary>Creates the purse for trades on one estate, paid by its owner's hero.</summary>
        public BannerlordEstateAccount(OwnerEstate land, Hero owner)
        {
            _land = land;
            _owner = owner;
        }

        /// <inheritdoc />
        public int Gold => _owner.Gold;

        /// <inheritdoc />
        public void PayForProject(int amount) => GiveGoldAction.ApplyBetweenCharacters(_owner, null, amount, false);

        /// <inheritdoc />
        public void BuyLand(int amount)
        {
            GiveGoldAction.ApplyBetweenCharacters(_owner, null, amount, false);
            _land.Village?.ChangeGold(amount);
        }

        /// <inheritdoc />
        /// <remarks>The game clamps village gold at zero, so a poor village still lets the owner sell.</remarks>
        public void SellLand(int amount)
        {
            _land.Village?.ChangeGold(-amount);
            GiveGoldAction.ApplyBetweenCharacters(null, _owner, amount, false);
        }
    }
}
