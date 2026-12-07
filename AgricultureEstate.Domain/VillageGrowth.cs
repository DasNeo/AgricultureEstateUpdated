using System;

namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Rules for the optional "Estate village growth" setting: cleared estate land lets a village
    /// grow past an overpopulation soft cap, and very large villages reach hearth levels above
    /// vanilla's maximum of 2.
    /// </summary>
    public static class VillageGrowth
    {
        /// <summary>Daily hearth growth added for each plot cleared by Land Clearance.</summary>
        public const float HearthsPerClearedPlot = 0.1f;

        /// <summary>Hearths above which the overpopulation penalty applies.</summary>
        public const float OverpopulationThreshold = 600f;

        /// <summary>Each this-many hearths above the threshold costs 1 hearth per day.</summary>
        public const float OverpopulationDivisor = 1000f;

        /// <summary>Hearths from which villages get levels above vanilla's maximum.</summary>
        public const float ExtendedLevelThreshold = 1000f;

        /// <summary>
        /// Returns the daily hearth bonus from cleared land. Developed plots above the village's
        /// configured starting amount are counted as cleared by Land Clearance.
        /// </summary>
        /// <param name="developedPlots">Developed plots in the village, available plus owned.</param>
        /// <param name="startingDevelopedPlots">Developed plots the village started with.</param>
        public static float LandClearanceBonus(int developedPlots, int startingDevelopedPlots) =>
            Math.Max(0, developedPlots - startingDevelopedPlots) * HearthsPerClearedPlot;

        /// <summary>
        /// Returns the daily hearth change from overpopulation: zero below 600 hearths,
        /// then -0.1 per day for every 100 hearths above 600. Always zero or negative.
        /// </summary>
        public static float OverpopulationPenalty(float hearth) =>
            hearth < OverpopulationThreshold ? 0f : -(hearth - OverpopulationThreshold) / OverpopulationDivisor;

        /// <summary>
        /// Returns the hearth level for villages of 1000 or more hearths (3 at 1000, then +1 every
        /// 400 hearths), or <c>null</c> below that, meaning the game's own level (0-2) applies.
        /// </summary>
        public static int? ExtendedHearthLevel(float hearth) =>
            hearth < ExtendedLevelThreshold ? (int?)null : (int)((hearth + 200f) / 400f);
    }
}
