using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// Pays estate income through clan daily finances, and lists it in the clan income tooltip as rent
    /// and production sales. Applied by hand in <see cref="SubModule.OnAfterGameInitializationFinished"/>,
    /// not by attribute. (The misspelled name is kept as it is.)
    /// </summary>
    class ClanFiancePatch
    {
        /// <summary>
        /// Postfix on <c>DefaultClanFinanceModel.CalculateClanIncomeInternal</c>: adds today's rent and the
        /// last day's production sales of every estate whose owner is now in <paramref name="clan"/>. Each
        /// owner's income goes to their current clan (<see cref="EstatePlayers.ClanOf"/>), so a Coop player
        /// who joins or leaves a clan takes it along.
        /// </summary>
        private static void Postfix(Clan clan, ref ExplainedNumber goldChange, bool applyWithdrawals = false, bool includeDetails = false)
        {
            if (clan == null)
                return;
            float rent = 0f;
            float slaveIncome = 0f;
            foreach (IGrouping<string, OwnerEstate> owner in AgricultureEstateBehavior.AllOwnerEstates.GroupBy(land => land.OwnerId))
            {
                if (EstatePlayers.ClanOf(owner.Key) != clan)
                    continue;
                foreach (OwnerEstate land in owner)
                {
                    float landRent = EstateIncome.CalculateRent(land);
                    rent += landRent;
                    // Sales are tracked per estate so a rent change during the day cannot cancel them out.
                    slaveIncome += land.LastDaySales ?? System.Math.Max(0f, land.LastDayIncome - landRent);
                }
            }
            if (rent > 0f)
                goldChange.Add(rent, new TextObject("{=agricultureestate_ui_income_unused_land}Rent from unused owned land"));
            if (slaveIncome > 0)
                goldChange.Add(slaveIncome, new TextObject("{=agricultureestate_ui_income_slave_production}Sales from slave production"));
        }
    }
}
