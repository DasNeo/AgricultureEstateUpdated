using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace AgricultureEstate
{
    /// <summary>
    /// The mod's MCM settings ("Agriculture Estate" in Mod Options), stored as JSON by MCM.
    /// Each property's attribute holds its in-game label and hint. Read them through
    /// <c>EstateConfiguration</c>; <see cref="DefaultEstateSettings"/> must have the same defaults.
    /// </summary>
    public class Settings : AttributeGlobalSettings<Settings>, IEstateSettings
    {

        [SettingPropertyInteger("{=agricultureestate_mcm_dev_buy}Developed Plot Buy Price", 0, 100000, RequireRestart = false, Order = 0)]
        public int PlotBuyPrice { get; set; } = 800;
        [SettingPropertyInteger("{=agricultureestate_mcm_dev_sell}Developed Plot Sell Price", 0, 100000, RequireRestart = false, Order = 1)]
        public int PlotSellPrice { get; set; } = 200;
        [SettingPropertyInteger("{=agricultureestate_mcm_undev_buy}Undeveloped Plot Buy Price", 0, 100000, RequireRestart = false, Order = 2)]
        public int UndevelopedPlotBuyPrice { get; set; } = 400;
        [SettingPropertyInteger("{=agricultureestate_mcm_undev_sell}Undeveloped Plot Sell Price", 0, 100000, RequireRestart = false, Order = 3)]
        public int UndevelopedPlotSellPrice { get; set; } = 200;
        [SettingPropertyInteger("{=agricultureestate_mcm_proj_cost}Project Cost", 0, 500000, RequireRestart = false, Order = 4)]
        public int ProjectCost { get; set; } = 20000;
        [SettingPropertyInteger("{=agricultureestate_mcm_proj_time}Project Time", 1, 100, RequireRestart = false, Order = 5)]
        public int ProjectTime { get; set; } = 10;
        [SettingPropertyFloatingInteger("{=agricultureestate_mcm_scale_rent}Scaling of rent for plots", 0, 20, RequireRestart = false, Order = 6)]
        public float LandRentScale { get; set; } = 1f;
        [SettingPropertyFloatingInteger("{=agricultureestate_mcm_scale_production}Scaling of slave production", 0, 20, RequireRestart = false, Order = 7)]
        public float SlaveProductionScale { get; set; } = 1f;
        [SettingPropertyFloatingInteger("{=agricultureestate_mcm_slave_decline}Slave decline rate modifier", 0, 2, RequireRestart = false, Order = 8, HintText = "{=agricultureestate_mcm_slave_decline_hint}Setting the modifier to 0 disables slave decline.")]
        public float SlaveDeclineModifier { get; set; } = 1f;
        [SettingPropertyBool("{=agricultureestate_war_plots_destroy}Whether or not your bought plots should be destroyed when entering war with the owning faction", RequireRestart = false, Order = 9)]
        public bool DestroyPlotsOnWar { get; set; } = true;

        [SettingPropertyBool("{=agricultureestate_mcm_all_prisoners}Allow all prisoners as slaves", RequireRestart = false, Order = 10, HintText = "{=agricultureestate_mcm_all_prisoners_hint}Allow non-bandit prisoners as slave labor without the Forced Labor perk. Applies to transfers and automatic purchases. Heroes remain excluded.")]
        public bool AllowAllPrisonersAsSlaves { get; set; } = false;

        [SettingPropertyInteger("{=agricultureestate_mcm_available_plots}Available developed plots per village", 0, 1000, RequireRestart = false, Order = 11, HintText = "{=agricultureestate_mcm_available_plots_hint}Number of developed plots per village. Changes also adjust plots available in existing estates without removing owned land.")]
        public int InitialAvailablePlots { get; set; } = 10;
        [SettingPropertyInteger("{=agricultureestate_mcm_available_undeveloped_plots}Available undeveloped plots per village", 0, 1000, RequireRestart = false, Order = 12, HintText = "{=agricultureestate_mcm_available_undeveloped_plots_hint}Number of undeveloped plots per village. Changes also adjust plots available in existing estates without removing owned land.")]
        public int InitialAvailableUndevelopedPlots { get; set; } = 20;

        [SettingPropertyBool("{=agricultureestate_mcm_village_growth}Estate village growth", RequireRestart = false, Order = 13, HintText = "{=agricultureestate_mcm_village_growth_hint}Affects all villages. Villages grow more slowly above 600 hearths, each plot cleared by Land Clearance adds 0.1 hearths per day, and villages above 1000 hearths reach higher hearth levels with more production and food.")]
        public bool EnableVillageGrowth { get; set; } = true;

        public override string Id => "AgricultureEstate";

        public override string DisplayName => "Agriculture Estate";

        public override string FolderName => "AgricultureEstate";

        public override string FormatType => "json";
    }
}
