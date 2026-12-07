namespace AgricultureEstate.Application
{
    public interface IEstateAccount
    {
        int Gold { get; }

        // Project costs leave the economy; nobody is paid.
        void PayForProject(int amount);

        // Plot trades have the village as counterparty: it is paid when the player buys
        // and pays when the player sells.
        void BuyLand(int amount);
        void SellLand(int amount);
    }
}
