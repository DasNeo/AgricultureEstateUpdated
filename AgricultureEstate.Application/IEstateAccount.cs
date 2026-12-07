namespace AgricultureEstate.Application
{
    /// <summary>
    /// The player's purse as seen by estate commands. Callers check <see cref="Gold"/> before paying.
    /// </summary>
    public interface IEstateAccount
    {
        /// <summary>The player's current gold.</summary>
        int Gold { get; }

        /// <summary>Takes a project cost from the player. Nobody is paid; the gold leaves the economy.</summary>
        void PayForProject(int amount);

        /// <summary>Takes a plot's price from the player and pays it to the village.</summary>
        void BuyLand(int amount);

        /// <summary>Pays the player for a plot sold back to the village, out of the village's gold.</summary>
        void SellLand(int amount);
    }
}
