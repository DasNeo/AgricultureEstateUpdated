using System;

namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Pure formulas for estate money and risk: project cost, rent, prisoner decline,
    /// revolt risk, wartime refunds and percentage rolls.
    /// </summary>
    public static class EstateEconomy
    {
        /// <summary>
        /// Returns the gold cost of one project, applying the Contractors perk discount (15%).
        /// </summary>
        /// <param name="baseCost">Configured project cost.</param>
        /// <param name="contractors">Whether the player has the Steward Contractors perk.</param>
        public static int CalculateProjectCost(int baseCost, bool contractors) =>
            contractors ? (int)(baseCost * 0.85m) : baseCost;

        /// <summary>
        /// Returns the daily rent an estate earns from land not used by prisoner labor.
        /// Each developed plot holds 10 workers; rent shrinks as that capacity fills.
        /// </summary>
        /// <param name="ownedPlots">Developed plots owned in the village.</param>
        /// <param name="prisonerCount">Prisoners working the estate.</param>
        /// <param name="tradeTax">The village's accumulated trade-tax revenue.</param>
        /// <param name="rentScale">Rent multiplier from the mod settings.</param>
        /// <param name="isLooted">Looted villages pay no rent.</param>
        public static float CalculateRent(int ownedPlots, int prisonerCount, float tradeTax, float rentScale, bool isLooted)
        {
            if (ownedPlots <= 0 || isLooted)
                return 0f;
            float unusedFraction = Math.Max(0f, (float)((10.0 * ownedPlots - prisonerCount) / (10.0 * ownedPlots)));
            return (float)(tradeTax * (double)unusedFraction / 100.0) * ownedPlots * rentScale;
        }

        /// <summary>
        /// Returns each prisoner's daily escape chance, in percent.
        /// Starts at 5%, drops 0.5% per patrol level, and Mounted Patrols reduces it by 20%.
        /// </summary>
        /// <param name="patrolLevel">Completed Increase Patrols upgrades (0-8).</param>
        /// <param name="mountedPatrols">Whether the player has the Riding Mounted Patrols perk.</param>
        /// <param name="modifier">Decline multiplier from the mod settings; 0 disables decline.</param>
        public static float CalculateDecline(int patrolLevel, bool mountedPatrols, float modifier) =>
            (float)((5.0 - 0.5 * patrolLevel) * (mountedPatrols ? 0.800000011920929 : 1.0)) * modifier;

        /// <summary>
        /// Returns the gold refunded by Insurance Plans / Rapid Development for plots seized in war:
        /// 80% of the configured sale price of each plot.
        /// </summary>
        /// <param name="plots">Number of seized plots of one kind.</param>
        /// <param name="sellPrice">Configured sale price for that kind of plot.</param>
        public static int CalculateWarRefund(int plots, int sellPrice) =>
            plots <= 0 ? 0 : (int)(sellPrice * 0.8m * plots);

        /// <summary>
        /// Returns whether a per-mille roll hits a percentage chance.
        /// </summary>
        /// <param name="rollPerMille">A uniform roll in [0, 1000).</param>
        /// <param name="percentChance">The chance in percent; 1 means 10 out of 1000 rolls hit.</param>
        public static bool IsChanceHit(int rollPerMille, float percentChance) =>
            rollPerMille < percentChance * 10.0;

        /// <summary>
        /// Returns the estate's daily slave revolt chance, in percent.
        /// Zero while prisoners number less than 5x the village militia, 1% up to 10x, 3% above that;
        /// each patrol level reduces it by 10%.
        /// </summary>
        /// <param name="prisonerCount">Prisoners working the estate.</param>
        /// <param name="militia">The village's militia.</param>
        /// <param name="patrolLevel">Completed Increase Patrols upgrades (0-8).</param>
        public static float CalculateRevoltRisk(int prisonerCount, float militia, int patrolLevel) =>
            prisonerCount < 5.0 * militia ? 0f :
                (10.0 * militia < prisonerCount ? 3f : 1f) * (float)(1.0 - 0.10000000149011612 * patrolLevel);
    }
}
