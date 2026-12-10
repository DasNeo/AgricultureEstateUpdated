using System.Collections.Generic;
using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.SaveSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// The old save format: the main hero's estate in one village, saved under <c>"_village_land"</c>.
    /// Only loaded, never saved: a save without <c>"_estates_v2"</c> is converted once with
    /// <see cref="ToVillageEstate"/>. Saved as class ID 1; saved member IDs 1-19 must never be
    /// renumbered, reused or removed, and the misspelled names (<c>Avalible…</c>) are part of the
    /// save format. Keep the type registered so old saves still load.
    /// </summary>
    public class VillageLand
    {
#pragma warning disable CS8618 // Old saves are only ever created by the save system; ToVillageEstate handles missing values.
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
#pragma warning restore CS8618

        [SaveableField(17)]
        private int _applied_plot_setting;
        [SaveableField(18)]
        private int _applied_undeveloped_plot_setting;
#pragma warning disable CS0649 // Set only by the save system when an old save loads.
        [SaveableField(19)]
        private bool _plot_settings_initialized;
#pragma warning restore CS0649

        /// <summary>Developed plots the village still has for sale.</summary>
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

        /// <summary>Undeveloped plots the village still has for sale.</summary>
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
        /// Converts the estate to the current save format: the village's shared state, with the
        /// estate itself as the main hero's (<see cref="EstateOwners.Host"/>) part. Missing rosters,
        /// queue and village are filled in, and saves predating the plot settings are treated as
        /// based on 10 developed and 20 undeveloped plots, as before.
        /// </summary>
        /// <param name="settlement">The village settlement the estate is saved under.</param>
        internal VillageEstate ToVillageEstate(Settlement settlement)
        {
            Village? village = this._village ?? settlement.Village;
            if (!this._plot_settings_initialized)
            {
                this._applied_plot_setting = 10;
                this._applied_undeveloped_plot_setting = 20;
            }
            var shared = new VillageEstate(village, this._avalible_plots, this._avalible_undeveloped_plots,
                this._applied_plot_setting, this._applied_undeveloped_plot_setting, this._patrol_level);
            var owner = new OwnerEstate(shared, EstateOwners.Host)
            {
                OwnedPlots = this._owned_plots,
                OwnedUndevelopedPlots = this._owned_undeveloped_plots,
                Prisoners = this._prisoners ?? TroopRoster.CreateDummyTroopRoster(),
                Stockpile = this._stockpile ?? new ItemRoster(),
                StorageCapacity = this._storage_capacity < 500 ? 500 : this._storage_capacity,
                SellToMarket = this._sell_to_market,
                Gold = this._gold,
                CurrentProject = this._current_project ?? EstateProjects.None,
                ProjectQueue = this._project_queue ?? new Queue<string>(),
                ProjectProgress = this._project_progress,
                BuySlaves = this._buy_slaves,
                LastDayIncome = this._last_day_income
            };
            shared.Add(owner);
            return shared;
        }
    }
}
