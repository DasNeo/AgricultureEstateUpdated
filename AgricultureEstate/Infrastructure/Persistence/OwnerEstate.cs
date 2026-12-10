using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using TaleWorlds.SaveSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// One owner's estate in one village: their plots, workers, goods, projects and settings. Plots for
    /// sale and the patrol level belong to the village and are read through <see cref="Shared"/>.
    /// Saved as class ID 3 inside <see cref="VillageEstate"/>. Saved field IDs must never be renumbered,
    /// reused or removed; the next free ID is 14.
    /// </summary>
    /// <remarks>
    /// The save system creates loaded objects without running a constructor, so field initializers
    /// don't run for them; <see cref="RepairAfterLoad"/> fills in anything missing.
    /// </remarks>
    public class OwnerEstate
    {
        [SaveableField(1)]
        private string _owner_id;
        [SaveableField(2)]
        private int _owned_plots;
        [SaveableField(3)]
        private int _owned_undeveloped_plots;
        [SaveableField(4)]
        private TroopRoster _prisoners;
        [SaveableField(5)]
        private ItemRoster _stockpile;
        [SaveableField(6)]
        private int _storage_capacity;
        [SaveableField(7)]
        private bool _sell_to_market;
        [SaveableField(8)]
        private int _gold;
        [SaveableField(9)]
        private string _current_project;
        [SaveableField(10)]
        private Queue<string> _project_queue;
        [SaveableField(11)]
        private int _project_progress;
        [SaveableField(12)]
        private bool _buy_slaves;
        [SaveableField(13)]
        private int _last_day_income;

        // Not saved: set on creation and by VillageEstate.RepairAfterLoad.
        private VillageEstate _shared;

        /// <summary>
        /// Creates an empty estate for an owner in a village, with 500 storage. It isn't added to
        /// <paramref name="shared"/>; see <see cref="AgricultureEstateBehavior.Register"/>.
        /// Not called when a save is loaded.
        /// </summary>
        public OwnerEstate(VillageEstate shared, string ownerId)
        {
            _shared = shared;
            _owner_id = ownerId;
            _storage_capacity = 500;
            _prisoners = TroopRoster.CreateDummyTroopRoster();
            _stockpile = new ItemRoster();
            _current_project = EstateProjects.None;
            _project_queue = new Queue<string>();
        }

        /// <summary>The owner's player ID; see <see cref="EstateOwners"/>.</summary>
        public string OwnerId => _owner_id;

        /// <summary>The village's shared estate state.</summary>
        public VillageEstate Shared => _shared;

        /// <summary>The village this estate belongs to.</summary>
        public Village? Village => _shared.Village;

        /// <summary>Developed plots the village still has for sale, shared by all owners.</summary>
        public int AvailablePlots
        {
            get => _shared.AvailablePlots;
            set => _shared.AvailablePlots = value;
        }

        /// <summary>Undeveloped plots the village still has for sale, shared by all owners.</summary>
        public int AvailableUndevelopedPlots
        {
            get => _shared.AvailableUndevelopedPlots;
            set => _shared.AvailableUndevelopedPlots = value;
        }

        /// <summary>The village's completed Increase Patrols upgrades (0-8), shared by all owners.</summary>
        public int PatrolLevel
        {
            get => _shared.PatrolLevel;
            set => _shared.PatrolLevel = value;
        }

        /// <summary>Developed plots this owner has; each holds up to 10 prisoner workers.</summary>
        public int OwnedPlots
        {
            get => _owned_plots;
            set => _owned_plots = value;
        }

        /// <summary>Undeveloped plots this owner has, waiting for Land Clearance.</summary>
        public int OwnedUndevelopedPlots
        {
            get => _owned_undeveloped_plots;
            set => _owned_undeveloped_plots = value;
        }

        /// <summary>Prisoners working the estate.</summary>
        public TroopRoster Prisoners
        {
            get => _prisoners;
            set => _prisoners = value;
        }

        /// <summary>Goods produced and kept at the estate.</summary>
        public ItemRoster Stockpile
        {
            get => _stockpile;
            set => _stockpile = value;
        }

        /// <summary>How many goods the stockpile can hold (500 per storehouse level).</summary>
        public int StorageCapacity
        {
            get => _storage_capacity;
            set => _storage_capacity = value;
        }

        /// <summary>Whether produced goods are sold to the village market instead of stockpiled.</summary>
        public bool SellToMarket
        {
            get => _sell_to_market;
            set => _sell_to_market = value;
        }

        /// <summary>Market sales collected since the last daily tick; moved into the day's income and reset then.</summary>
        public int Gold
        {
            get => _gold;
            set => _gold = value;
        }

        /// <summary>The running project, one of the <see cref="EstateProjects"/> identifiers.</summary>
        public string CurrentProject
        {
            get => _current_project;
            set => _current_project = value;
        }

        /// <summary>Paid-for projects waiting to start after the current one.</summary>
        public Queue<string> ProjectQueue
        {
            get => _project_queue;
            set => _project_queue = value;
        }

        /// <summary>Hours of work done on the current project.</summary>
        public int ProjectProgress
        {
            get => _project_progress;
            set => _project_progress = value;
        }

        /// <summary>Whether the estate automatically buys eligible prisoners from visiting and selling lords.</summary>
        public bool BuySlaves
        {
            get => _buy_slaves;
            set => _buy_slaves = value;
        }

        /// <summary>Yesterday's income: production sales plus rent, shown in the estate ledger.</summary>
        public int LastDayIncome
        {
            get => _last_day_income;
            set => _last_day_income = value;
        }

        /// <summary>
        /// Production sales collected at the last daily tick. Not saved: null until the first daily
        /// tick after loading a save, when readers fall back to <see cref="LastDayIncome"/> minus current rent.
        /// </summary>
        public int? LastDaySales { get; set; }

        /// <summary>Returns how many times <paramref name="project"/> is running or queued.</summary>
        internal int CountProjects(string project) =>
            (_current_project == project ? 1 : 0) + (_project_queue?.Count(queued => queued == project) ?? 0);

        /// <summary>
        /// Fixes state an old or damaged save can load with (missing rosters, queue, project or ID,
        /// storage below 500) and links the estate to its village's shared state.
        /// </summary>
        internal void RepairAfterLoad(VillageEstate shared, string ownerId)
        {
            _shared = shared;
            _owner_id ??= ownerId;
            _prisoners ??= TroopRoster.CreateDummyTroopRoster();
            _stockpile ??= new ItemRoster();
            _project_queue ??= new Queue<string>();
            _current_project ??= EstateProjects.None;
            if (_storage_capacity < 500)
                _storage_capacity = 500;
        }

        /// <summary>
        /// Whether the estate holds nothing worth saving: no land, workers, goods, upgrades, projects or
        /// unpaid sales. Such estates are left out of saves.
        /// </summary>
        internal bool IsUntouched =>
            _owned_plots == 0 && _owned_undeveloped_plots == 0
            && (_prisoners == null || _prisoners.TotalManCount == 0)
            && (_stockpile == null || _stockpile.Count == 0)
            && (_current_project == null || _current_project == EstateProjects.None)
            && (_project_queue == null || _project_queue.Count == 0)
            && _storage_capacity <= 500 && _gold == 0;

        /// <summary>Returns each prisoner's daily escape chance, in percent, with the owner's Mounted Patrols perk.</summary>
        public float SlaveDeclineRate() => EstateEconomy.CalculateDecline(
            PatrolLevel, EstatePlayers.HeroOf(OwnerId)?.GetPerkValue(DefaultPerks.Riding.MountedPatrols) ?? false,
            Settings.Instance?.SlaveDeclineModifier ?? 1f);

        /// <summary>This estate as the host sends it to its Coop guest owner.</summary>
        internal OwnerEstateSnapshot ToSnapshot(string settlementId) => new OwnerEstateSnapshot
        {
            SettlementId = settlementId,
            OwnedPlots = _owned_plots,
            OwnedUndevelopedPlots = _owned_undeveloped_plots,
            Prisoners = _prisoners.GetTroopRoster()
                .Where(element => element.Character != null && element.Number > 0)
                .Select(element => new RosterEntry(element.Character.StringId, element.Number, element.WoundedNumber))
                .ToList(),
            Stockpile = _stockpile
                .Where(element => element.EquipmentElement.Item != null && element.Amount > 0)
                .GroupBy(element => element.EquipmentElement.Item.StringId)
                .Select(group => new RosterEntry(group.Key, group.Sum(element => element.Amount)))
                .ToList(),
            StorageCapacity = _storage_capacity,
            SellToMarket = _sell_to_market,
            BuySlaves = _buy_slaves,
            Gold = _gold,
            CurrentProject = _current_project,
            ProjectQueue = _project_queue.ToList(),
            ProjectProgress = _project_progress,
            LastDayIncome = _last_day_income,
            LastDaySales = LastDaySales
        };

        /// <summary>
        /// Overwrites a Coop guest's copy of this estate with what the host sent. Troops and items this
        /// game doesn't know are left out.
        /// </summary>
        internal void ApplySnapshot(OwnerEstateSnapshot snapshot)
        {
            _owned_plots = snapshot.OwnedPlots;
            _owned_undeveloped_plots = snapshot.OwnedUndevelopedPlots;
            _prisoners = TroopRoster.CreateDummyTroopRoster();
            foreach (RosterEntry entry in snapshot.Prisoners)
            {
                CharacterObject? character = MBObjectManager.Instance.GetObject<CharacterObject>(entry.Id);
                if (character != null)
                    _prisoners.AddToCounts(character, entry.Count, false, entry.Wounded, 0, true, -1);
            }
            _stockpile = new ItemRoster();
            foreach (RosterEntry entry in snapshot.Stockpile)
            {
                ItemObject? item = MBObjectManager.Instance.GetObject<ItemObject>(entry.Id);
                if (item != null)
                    _stockpile.AddToCounts(item, entry.Count);
            }
            _storage_capacity = snapshot.StorageCapacity;
            _sell_to_market = snapshot.SellToMarket;
            _buy_slaves = snapshot.BuySlaves;
            _gold = snapshot.Gold;
            _current_project = string.IsNullOrEmpty(snapshot.CurrentProject) ? EstateProjects.None : snapshot.CurrentProject;
            _project_queue = new Queue<string>(snapshot.ProjectQueue);
            _project_progress = snapshot.ProjectProgress;
            _last_day_income = snapshot.LastDayIncome;
            LastDaySales = snapshot.LastDaySales;
        }

        /// <summary>The estate's daily slave revolt chance, in percent.</summary>
        public float SlaveRevoltRisk => EstateEconomy.CalculateRevoltRisk(
            Prisoners.TotalManCount, Village?.Militia ?? 0f, PatrolLevel);

        /// <summary>The running project's display name, translated.</summary>
        public TextObject CurrentProjectL18N => new TextObject(ProjectName2L18N(_current_project));

        /// <summary>Returns the queued projects' display names, translated, in queue order.</summary>
        public TextObject[] GetProjectQueueArrayL18N() =>
            _project_queue.Select(project => new TextObject(ProjectName2L18N(project))).ToArray();

        /// <summary>
        /// Returns the localization string (<c>{=id}Fallback</c>) for a project identifier,
        /// or an empty string for an unknown one.
        /// </summary>
        public static string ProjectName2L18N(string projectName) => projectName switch
        {
            "Increase Patrols" => "{=agricultureestate_ui_upgrade_patrols}Increase Patrols",
            "Land Clearance" => "{=agricultureestate_ui_land_clearance}Land Clearance",
            "Expand Storehouse" => "{=agricultureestate_ui_upgrade_storehouse}Expand Storehouse",
            "None" => "{=agricultureestate_no_current_project}No Current Project",
            _ => ""
        };
    }
}
