using System;

namespace AgricultureEstate.Domain
{
    // Optional village growth rules: cleared estate land lets a village grow past an
    // overpopulation soft cap, and very large villages reach hearth levels above vanilla's 2.
    public static class VillageGrowth
    {
        public const float HearthsPerClearedPlot = 0.1f;
        public const float OverpopulationThreshold = 600f;
        public const float OverpopulationDivisor = 1000f;
        public const float ExtendedLevelThreshold = 1000f;

        // Developed plots above the village's configured starting amount came from Land Clearance.
        public static float LandClearanceBonus(int developedPlots, int startingDevelopedPlots) =>
            Math.Max(0, developedPlots - startingDevelopedPlots) * HearthsPerClearedPlot;

        public static float OverpopulationPenalty(float hearth) =>
            hearth < OverpopulationThreshold ? 0f : -(hearth - OverpopulationThreshold) / OverpopulationDivisor;

        // Null means "use the game's own level" (0-2 below 1000 hearths).
        public static int? ExtendedHearthLevel(float hearth) =>
            hearth < ExtendedLevelThreshold ? (int?)null : (int)((hearth + 200f) / 400f);
    }
}
