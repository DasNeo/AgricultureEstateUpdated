using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.SaveSystem;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// The saved state of the player's estate in one village. Saved as class ID 1; saved member IDs
    /// 1-19 must never be renumbered, reused or removed, and the misspelled names (<c>Avalible…</c>)
    /// are part of the save format. The next free ID is 20.
    /// </summary>
    public class VillageLand
    {
        private int _avalible_plots;
        private int _owned_plots;
        private int _avalible_undeveloped_plots;
        private int _owned_undeveloped_plots;
        private TroopRoster _prisoners;
        private ItemRoster _stockpile;
        private Village? _village;
        private int _storage_capacity;
        private bool _sell_to_market;
        private int _gold;
        private string _current_project;
        private int _patrol_level;
        private Queue<string> _project_queue;
        private int _project_progress;
        private bool _buy_slaves;
        private int _last_day_income;

        [SaveableField(17)]
        private int _applied_plot_setting;
        [SaveableField(18)]
        private int _applied_undeveloped_plot_setting;
        [SaveableField(19)]
        private bool _plot_settings_initialized;

        /// <summary>
        /// Production sales collected at the last daily tick. Not saved: null until the first daily
        /// tick after loading a save, when readers fall back to <see cref="LastDayIncome"/> minus current rent.
        /// </summary>
        public int? LastDaySales { get; set; }

        /// <summary>
        /// Creates an empty estate for a village, with plot availability from the current settings
        /// and 500 storage. Not called when a save is loaded.
        /// </summary>
        public VillageLand(Village village)
        {
            this._village = village;
            this._storage_capacity = 500;
            this._avalible_plots = EstateConfiguration.InitialAvailablePlots;
            this._avalible_undeveloped_plots = EstateConfiguration.InitialAvailableUndevelopedPlots;
            this._applied_plot_setting = EstateConfiguration.InitialAvailablePlots;
            this._applied_undeveloped_plot_setting = EstateConfiguration.InitialAvailableUndevelopedPlots;
            this._plot_settings_initialized = true;
            this._owned_plots = 0;
            this._owned_undeveloped_plots = 0;
            this._prisoners = TroopRoster.CreateDummyTroopRoster();
            this._stockpile = new ItemRoster();
            this._gold = 0;
            this._current_project = "None";
            this._patrol_level = 0;
            this._project_queue = new Queue<string>();
            this._project_progress = 0;
            this._last_day_income = 0;
        }

        /// <summary>Developed plots the village still has for sale. See <see cref="ApplyPlotAvailabilitySettings"/>.</summary>
        [SaveableProperty(1)]
        public int AvaliblePlots
        {
            get => this._avalible_plots;
            set => this._avalible_plots = value;
        }

        /// <summary>Developed plots the player owns; each holds up to 10 prisoner workers.</summary>
        [SaveableProperty(2)]
        public int OwnedPlots
        {
            get => this._owned_plots;
            set => this._owned_plots = value;
        }

        /// <summary>Undeveloped plots the village still has for sale. See <see cref="ApplyPlotAvailabilitySettings"/>.</summary>
        [SaveableProperty(3)]
        public int AvalibleUndevelopedPlots
        {
            get => this._avalible_undeveloped_plots;
            set => this._avalible_undeveloped_plots = value;
        }

        /// <summary>Undeveloped plots the player owns, waiting for Land Clearance.</summary>
        [SaveableProperty(4)]
        public int OwnedUndevelopedPlots
        {
            get => this._owned_undeveloped_plots;
            set => this._owned_undeveloped_plots = value;
        }

        /// <summary>The village this estate belongs to.</summary>
        [SaveableProperty(5)]
        public Village? Village
        {
            get => this._village;
            set => this._village = value;
        }

        /// <summary>Prisoners working the estate.</summary>
        [SaveableProperty(6)]
        public TroopRoster Prisoners
        {
            get => this._prisoners;
            set => this._prisoners = value;
        }

        /// <summary>Goods produced and kept at the estate.</summary>
        [SaveableProperty(7)]
        public ItemRoster Stockpile
        {
            get => this._stockpile;
            set => this._stockpile = value;
        }

        /// <summary>How many goods the stockpile can hold (500 per storehouse level).</summary>
        [SaveableProperty(8)]
        public int StorageCapacity
        {
            get => this._storage_capacity;
            set => this._storage_capacity = value;
        }

        /// <summary>Whether produced goods are sold to the village market instead of stockpiled.</summary>
        [SaveableProperty(9)]
        public bool SellToMarket
        {
            get => this._sell_to_market;
            set => this._sell_to_market = value;
        }

        /// <summary>Market sales collected since the last daily tick; moved into the day's income and reset then.</summary>
        [SaveableProperty(10)]
        public int Gold
        {
            get => this._gold;
            set => this._gold = value;
        }

        /// <summary>The running project, one of the EstateProjects identifiers.</summary>
        [SaveableProperty(11)]
        public string CurrentProject
        {
            get => this._current_project;
            set => this._current_project = value;
        }

        /// <summary>Completed Increase Patrols upgrades (0-8).</summary>
        [SaveableProperty(12)]
        public int PatrolLevel
        {
            get => this._patrol_level;
            set => this._patrol_level = value;
        }

        /// <summary>Paid-for projects waiting to start after the current one.</summary>
        [SaveableProperty(13)]
        public Queue<string> ProjectQueue
        {
            get => this._project_queue;
            set => this._project_queue = value;
        }

        /// <summary>Hours of work done on the current project.</summary>
        [SaveableProperty(14)]
        public int ProjectProgress
        {
            get => this._project_progress;
            set => this._project_progress = value;
        }

        /// <summary>Whether the estate automatically buys eligible prisoners from visiting and selling lords.</summary>
        [SaveableProperty(15)]
        public bool BuySlaves
        {
            get => this._buy_slaves;
            set => this._buy_slaves = value;
        }

        /// <summary>Yesterday's income: production sales plus rent, shown in the estate ledger.</summary>
        [SaveableProperty(16)]
        public int LastDayIncome
        {
            get => this._last_day_income;
            set => this._last_day_income = value;
        }

        /// <summary>
        /// The developed-plot setting this village's availability is based on (saved field 17).
        /// Developed plots above it were created by Land Clearance.
        /// </summary>
        public int StartingDevelopedPlots => this._applied_plot_setting;

        /// <summary>
        /// Fixes state an old or damaged save can load with: missing rosters or queue, a missing village
        /// (taken from the estate's settlement), storage below 500, and settings older than the save.
        /// Runs once per estate after a save loads.
        /// </summary>
        /// <param name="settlement">The village settlement the estate is saved under.</param>
        internal void RepairAfterLoad(Settlement settlement)
        {
            this._prisoners ??= TroopRoster.CreateDummyTroopRoster();
            this._stockpile ??= new ItemRoster();
            this._project_queue ??= new Queue<string>();
            this._current_project ??= AgricultureEstate.Domain.EstateProjects.None;
            this._village ??= settlement.Village;
            if (this._storage_capacity < 500)
                this._storage_capacity = 500;
            ApplyPlotAvailabilitySettings();
        }

        /// <summary>
        /// Whether the estate holds nothing worth saving: no land, workers, goods, upgrades, projects or
        /// unpaid sales, and plots for sale as the settings give them. Such estates are left out of saves.
        /// </summary>
        internal bool IsUntouched =>
            this._owned_plots == 0 && this._owned_undeveloped_plots == 0
            && (this._prisoners == null || this._prisoners.TotalManCount == 0)
            && (this._stockpile == null || this._stockpile.Count == 0)
            && (this._current_project == null || this._current_project == AgricultureEstate.Domain.EstateProjects.None)
            && (this._project_queue == null || this._project_queue.Count == 0)
            && this._patrol_level == 0 && this._storage_capacity <= 500 && this._gold == 0
            && this._plot_settings_initialized
            && this._avalible_plots == this._applied_plot_setting
            && this._avalible_undeveloped_plots == this._applied_undeveloped_plot_setting;

        /// <summary>
        /// Shifts plots for sale by however much the available-plots settings changed since they were
        /// last applied to this village, without touching owned land. Called after loading, every hour,
        /// and when Land Management opens, so setting changes reach existing estates.
        /// </summary>
        internal void ApplyPlotAvailabilitySettings()
        {
            // Saves predating these settings used 10 developed and 20 undeveloped plots.
            if (!_plot_settings_initialized)
            {
                _applied_plot_setting = 10;
                _applied_undeveloped_plot_setting = 20;
                _plot_settings_initialized = true;
            }

            int plots = EstateConfiguration.InitialAvailablePlots;
            int undevelopedPlots = EstateConfiguration.InitialAvailableUndevelopedPlots;
            _avalible_plots = AgricultureEstate.Domain.EstatePlotAvailability.Adjust(
                _avalible_plots, _applied_plot_setting, plots);
            _avalible_undeveloped_plots = AgricultureEstate.Domain.EstatePlotAvailability.Adjust(
                _avalible_undeveloped_plots, _applied_undeveloped_plot_setting, undevelopedPlots);
            _applied_plot_setting = plots;
            _applied_undeveloped_plot_setting = undevelopedPlots;
        }

        /// <summary>Returns each prisoner's daily escape chance, in percent.</summary>
        public float SlaveDeclineRate() => AgricultureEstate.Domain.EstateEconomy.CalculateDecline(
            PatrolLevel, Hero.MainHero.GetPerkValue(DefaultPerks.Riding.MountedPatrols), Settings.Instance?.SlaveDeclineModifier ?? 1f);

        /// <summary>The estate's daily slave revolt chance, in percent.</summary>
        public float SlaveRevoltRisk => AgricultureEstate.Domain.EstateEconomy.CalculateRevoltRisk(
            Prisoners.TotalManCount, Village?.Militia ?? 0f, PatrolLevel);

        /// <summary>The running project's display name, translated.</summary>
        public TextObject CurrentProjectL18N
        {
            get => new (this.ProjectName2L18N(this._current_project));
        }

        /// <summary>Returns the queued projects' display names, translated, in queue order.</summary>
        public TextObject[] GetProjectQueueArrayL18N()
        {
            string[] strArray = this._project_queue.ToArray();
            TextObject[] TOArray = new TextObject[strArray.Length];
            for (int i = 0; i < strArray.Length; i++)
            {
                TOArray[i] = new TextObject(this.ProjectName2L18N(strArray[i]));
            }
            return TOArray;
        }
        /// <summary>
        /// Returns the localization string (<c>{=id}Fallback</c>) for a saved project identifier,
        /// or an empty string for an unknown one.
        /// </summary>
        public string ProjectName2L18N(string projectName)
        {
            return projectName switch
            {
                "Increase Patrols" => "{=agricultureestate_ui_upgrade_patrols}Increase Patrols",
                "Land Clearance" => "{=agricultureestate_ui_land_clearance}Land Clearance",
                "Expand Storehouse" => "{=agricultureestate_ui_upgrade_storehouse}Expand Storehouse",
                "None" => "{=agricultureestate_no_current_project}No Current Project",
                _ => ""
            };
        }
    }
}
