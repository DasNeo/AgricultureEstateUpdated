using System;

namespace AgricultureEstate.Domain
{
    public static class EstateEconomy
    {
        public static int CalculateProjectCost(int baseCost, bool contractors) =>
            contractors ? (int)(baseCost * 0.85m) : baseCost;

        public static float CalculateRent(int ownedPlots, int prisonerCount, float tradeTax, float rentScale, bool isLooted)
        {
            if (ownedPlots <= 0 || isLooted)
                return 0f;
            float unusedFraction = Math.Max(0f, (float)((10.0 * ownedPlots - prisonerCount) / (10.0 * ownedPlots)));
            return (float)(tradeTax * (double)unusedFraction / 100.0) * ownedPlots * rentScale;
        }

        public static float CalculateDecline(int patrolLevel, bool mountedPatrols, float modifier) =>
            (float)((5.0 - 0.5 * patrolLevel) * (mountedPatrols ? 0.800000011920929 : 1.0)) * modifier;

        // Insurance Plans / Rapid Development: 80% of the configured sale value of each seized plot.
        public static int CalculateWarRefund(int plots, int sellPrice) =>
            plots <= 0 ? 0 : (int)(sellPrice * 0.8m * plots);

        // rollPerMille is a uniform roll in [0, 1000); percentChance is in percent.
        public static bool IsChanceHit(int rollPerMille, float percentChance) =>
            rollPerMille < percentChance * 10.0;

        public static float CalculateRevoltRisk(int prisonerCount, float militia, int patrolLevel) =>
            prisonerCount < 5.0 * militia ? 0f :
                (10.0 * militia < prisonerCount ? 3f : 1f) * (float)(1.0 - 0.10000000149011612 * patrolLevel);
    }
}
