namespace AgricultureEstate
{
    /// <summary>The mod's settings. They come from MCM (<c>AgricultureEstate.Settings.dll</c>) or, without it, <c>settings.xml</c>.</summary>
    public interface IEstateSettings
    {
        int PlotBuyPrice { get; }
        int PlotSellPrice { get; }
        int UndevelopedPlotBuyPrice { get; }
        int UndevelopedPlotSellPrice { get; }
        int ProjectCost { get; }
        /// <summary>Days a project takes.</summary>
        int ProjectTime { get; }
        float LandRentScale { get; }
        float SlaveProductionScale { get; }
        /// <summary>Multiplier for prisoner escapes; 0 turns them off.</summary>
        float SlaveDeclineModifier { get; }
        bool DestroyPlotsOnWar { get; }
        bool AllowAllPrisonersAsSlaves { get; }
        int InitialAvailablePlots { get; }
        int InitialAvailableUndevelopedPlots { get; }
        bool EnableVillageGrowth { get; }
    }

    /// <summary>Supplies the settings in use now; null while they aren't available yet.</summary>
    public interface IEstateSettingsSource
    {
        IEstateSettings? Current { get; }
    }

    /// <summary>The defaults. <c>settings.xml</c> ships with the same values.</summary>
    public sealed class DefaultEstateSettings : IEstateSettings
    {
        public int PlotBuyPrice => 800;
        public int PlotSellPrice => 200;
        public int UndevelopedPlotBuyPrice => 400;
        public int UndevelopedPlotSellPrice => 200;
        public int ProjectCost => 20000;
        public int ProjectTime => 10;
        public float LandRentScale => 1f;
        public float SlaveProductionScale => 1f;
        public float SlaveDeclineModifier => 1f;
        public bool DestroyPlotsOnWar => true;
        public bool AllowAllPrisonersAsSlaves => false;
        public int InitialAvailablePlots => 10;
        public int InitialAvailableUndevelopedPlots => 20;
        public bool EnableVillageGrowth => true;
    }
}
