namespace AgricultureEstate
{
    /// <summary>
    /// Current values of the mod's settings, from MCM or, without it, <see cref="FileEstateSettings"/>. Falls back to
    /// <see cref="DefaultEstateSettings"/>. Read on every use, so changes in MCM apply immediately.
    /// </summary>
    internal static class EstateConfiguration
    {
        private static readonly IEstateSettings Defaults = new DefaultEstateSettings();

        /// <summary>Where the settings come from; null for the defaults. Set by <see cref="McmIntegration"/>.</summary>
        internal static IEstateSettingsSource? Source { get; set; }

        private static IEstateSettings Current => Source?.Current ?? Defaults;

        public static int PlotBuyPrice => Current.PlotBuyPrice;
        public static int PlotSellPrice => Current.PlotSellPrice;
        public static int UndevelopedPlotBuyPrice => Current.UndevelopedPlotBuyPrice;
        public static int UndevelopedPlotSellPrice => Current.UndevelopedPlotSellPrice;
        public static int ProjectCost => Current.ProjectCost;
        public static int ProjectDurationHours => Current.ProjectTime * 24;
        public static float LandRentScale => Current.LandRentScale;
        public static float SlaveProductionScale => Current.SlaveProductionScale;
        public static float SlaveDeclineModifier => Current.SlaveDeclineModifier;
        public static bool DestroyPlotsOnWar => Current.DestroyPlotsOnWar;
        public static bool AllowAllPrisonersAsSlaves => Current.AllowAllPrisonersAsSlaves;
        public static int InitialAvailablePlots => Current.InitialAvailablePlots;
        public static int InitialAvailableUndevelopedPlots => Current.InitialAvailableUndevelopedPlots;
        public static bool EnableVillageGrowth => Current.EnableVillageGrowth;
    }
}
