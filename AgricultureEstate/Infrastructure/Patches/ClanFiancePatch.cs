using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    class ClanFiancePatch
    {
        private static void Postfix(Clan clan, ref ExplainedNumber goldChange, bool applyWithdrawals = false, bool includeDetails = false)
        {
            if (clan == Hero.MainHero.Clan)
            {
                float rent = 0f;
                float slaveIncome = 0f;
                foreach (KeyValuePair<Settlement, VillageLand> entry in AgricultureEstateBehavior.VillageLands)
                {
                    VillageLand land = entry.Value;
                    float landRent = EstateIncome.CalculateRent(land);
                    rent += landRent;
                    // Sales are tracked per estate so a rent change during the day cannot cancel them out.
                    slaveIncome += land.LastDaySales ?? System.Math.Max(0f, land.LastDayIncome - landRent);
                }
                goldChange.Add(rent, new TextObject("{=agricultureestate_ui_income_unused_land}Rent from unused owned land"));
                if (slaveIncome > 0)
                {
                    goldChange.Add(slaveIncome, new TextObject("{=agricultureestate_ui_income_slave_production}Sales from slave production"));
                }
            }
        }
    }
}
