using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.SaveSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// The saved estate state of one village that all its owners share: plots for sale, the plot
    /// settings they are based on, the patrol level, and each owner's <see cref="OwnerEstate"/>.
    /// Saved as class ID 2 under <c>"_estates_v2"</c>. Saved field IDs must never be renumbered,
    /// reused or removed; the next free ID is 8.
    /// </summary>
    /// <remarks>
    /// The save system creates loaded objects without running a constructor, so field initializers
    /// don't run for them; <see cref="RepairAfterLoad"/> fills in anything missing.
    /// </remarks>
    public class VillageEstate
    {
        [SaveableField(1)]
        private Village? _village;
        [SaveableField(2)]
        private int _available_plots;
        [SaveableField(3)]
        private int _available_undeveloped_plots;
        [SaveableField(4)]
        private int _applied_plot_setting;
        [SaveableField(5)]
        private int _applied_undeveloped_plot_setting;
        [SaveableField(6)]
        private int _patrol_level;
        [SaveableField(7)]
        private Dictionary<string, OwnerEstate> _owners;

        // Not saved. Only a Coop guest's copy sets them: it holds the guest's own part of the village
        // only, so the host sends what the other owners hold (see ApplySnapshot).
        private int _other_owners_plots;
        private int _other_owners_patrol_projects;

        /// <summary>
        /// Creates the estate of a village nobody owns land in yet, with plots for sale from the current
        /// settings. Not called when a save is loaded.
        /// </summary>
        public VillageEstate(Village village)
        {
            _village = village;
            _available_plots = EstateConfiguration.InitialAvailablePlots;
            _available_undeveloped_plots = EstateConfiguration.InitialAvailableUndevelopedPlots;
            _applied_plot_setting = _available_plots;
            _applied_undeveloped_plot_setting = _available_undeveloped_plots;
            _owners = new Dictionary<string, OwnerEstate>();
        }

        /// <summary>Converts an estate from the old save format (<see cref="VillageLand"/>), keeping its plot settings.</summary>
        internal VillageEstate(Village? village, int availablePlots, int availableUndevelopedPlots,
            int appliedPlotSetting, int appliedUndevelopedPlotSetting, int patrolLevel)
        {
            _village = village;
            _available_plots = availablePlots;
            _available_undeveloped_plots = availableUndevelopedPlots;
            _applied_plot_setting = appliedPlotSetting;
            _applied_undeveloped_plot_setting = appliedUndevelopedPlotSetting;
            _patrol_level = patrolLevel;
            _owners = new Dictionary<string, OwnerEstate>();
        }

        /// <summary>The village this estate belongs to.</summary>
        public Village? Village => _village;

        /// <summary>Developed plots the village still has for sale. See <see cref="ApplyPlotAvailabilitySettings"/>.</summary>
        public int AvailablePlots
        {
            get => _available_plots;
            set => _available_plots = value;
        }

        /// <summary>Undeveloped plots the village still has for sale. See <see cref="ApplyPlotAvailabilitySettings"/>.</summary>
        public int AvailableUndevelopedPlots
        {
            get => _available_undeveloped_plots;
            set => _available_undeveloped_plots = value;
        }

        /// <summary>
        /// The developed-plot setting this village's availability is based on. Developed plots above it
        /// were created by Land Clearance.
        /// </summary>
        public int StartingDevelopedPlots => _applied_plot_setting;

        /// <summary>Completed Increase Patrols upgrades (0-8), shared by every owner in the village.</summary>
        public int PatrolLevel
        {
            get => _patrol_level;
            set => _patrol_level = value;
        }

        /// <summary>Each owner's part of the estate, keyed by owner ID.</summary>
        public IEnumerable<OwnerEstate> Owners => _owners.Values;

        /// <summary>Developed plots for sale plus those every owner holds.</summary>
        public int TotalDevelopedPlots => _available_plots + _other_owners_plots + _owners.Values.Sum(owner => owner.OwnedPlots);

        /// <summary>Returns the owner's part of the estate, or null if they hold none here.</summary>
        public OwnerEstate? Find(string ownerId) => _owners.TryGetValue(ownerId, out OwnerEstate owner) ? owner : null;

        /// <summary>Adds an owner's part. Does nothing if the owner already has one.</summary>
        internal void Add(OwnerEstate owner)
        {
            if (!_owners.ContainsKey(owner.OwnerId))
                _owners.Add(owner.OwnerId, owner);
        }

        /// <summary>
        /// Counts the Increase Patrols projects running or queued by every owner except
        /// <paramref name="ownerId"/>; they all count toward the village's patrol limit.
        /// </summary>
        internal int CountPatrolProjectsExcept(string ownerId) => _other_owners_patrol_projects + _owners.Values
            .Where(owner => owner.OwnerId != ownerId)
            .Sum(owner => owner.CountProjects(AgricultureEstate.Domain.EstateProjects.IncreasePatrols));

        /// <summary>Removes an owner's part; used by a Coop guest when the host no longer lists it.</summary>
        internal void Remove(string ownerId) => _owners.Remove(ownerId);

        /// <summary>
        /// The host's view of this village for a Coop guest that holds only its own part here.
        /// </summary>
        internal AgricultureEstate.Application.Multiplayer.VillageEstateSnapshot ToSnapshot(string settlementId, string forOwnerId) => new AgricultureEstate.Application.Multiplayer.VillageEstateSnapshot
        {
            SettlementId = settlementId,
            AvailablePlots = _available_plots,
            AvailableUndevelopedPlots = _available_undeveloped_plots,
            PatrolLevel = _patrol_level,
            StartingDevelopedPlots = _applied_plot_setting,
            OtherOwnersPlots = _owners.Values.Where(owner => owner.OwnerId != forOwnerId).Sum(owner => owner.OwnedPlots),
            OtherOwnersPatrolProjects = CountPatrolProjectsExcept(forOwnerId)
        };

        /// <summary>Fields that can affect another owner's view of this village.</summary>
        internal (int Available, int Undeveloped, int Patrol, int Starting, int Owned, int PatrolProjects) SharedState() =>
            (_available_plots, _available_undeveloped_plots, _patrol_level, _applied_plot_setting,
                _owners.Values.Sum(owner => owner.OwnedPlots), CountPatrolProjectsExcept(""));

        /// <summary>Copies the host's view of this village into a Coop guest's copy.</summary>
        internal void ApplySnapshot(AgricultureEstate.Application.Multiplayer.VillageEstateSnapshot snapshot)
        {
            _available_plots = snapshot.AvailablePlots;
            _available_undeveloped_plots = snapshot.AvailableUndevelopedPlots;
            _patrol_level = snapshot.PatrolLevel;
            _applied_plot_setting = snapshot.StartingDevelopedPlots;
            _other_owners_plots = snapshot.OtherOwnersPlots;
            _other_owners_patrol_projects = snapshot.OtherOwnersPatrolProjects;
        }

        /// <summary>
        /// Fixes state an old or damaged save can load with and links each owner back to this estate.
        /// Drops owners without an ID. Runs once per village after a save loads.
        /// </summary>
        /// <param name="settlement">The village settlement the estate is saved under.</param>
        internal void RepairAfterLoad(Settlement settlement)
        {
            _village ??= settlement.Village;
            _owners ??= new Dictionary<string, OwnerEstate>();
            foreach (string ownerId in _owners.Keys.ToList())
            {
                OwnerEstate? owner = _owners[ownerId];
                if (owner == null || string.IsNullOrEmpty(ownerId))
                {
                    _owners.Remove(ownerId);
                    continue;
                }
                owner.RepairAfterLoad(this, ownerId);
            }
            ApplyPlotAvailabilitySettings();
        }

        /// <summary>
        /// Drops owners holding nothing worth saving (see <see cref="OwnerEstate.IsUntouched"/>), then
        /// returns whether the village estate itself holds nothing: no owners, no patrols, and plots for
        /// sale as the settings give them. Such estates are left out of saves.
        /// </summary>
        internal bool PruneForSave()
        {
            foreach (string ownerId in _owners.Where(pair => pair.Value == null || pair.Value.IsUntouched).Select(pair => pair.Key).ToList())
                _owners.Remove(ownerId);
            return _owners.Count == 0 && _patrol_level == 0
                && _available_plots == _applied_plot_setting
                && _available_undeveloped_plots == _applied_undeveloped_plot_setting;
        }

        /// <summary>
        /// Shifts plots for sale by however much the available-plots settings changed since they were
        /// last applied to this village, without touching owned land. Called after loading, every hour,
        /// and when Land Management opens, so setting changes reach existing estates.
        /// </summary>
        internal void ApplyPlotAvailabilitySettings()
        {
            int plots = EstateConfiguration.InitialAvailablePlots;
            int undevelopedPlots = EstateConfiguration.InitialAvailableUndevelopedPlots;
            _available_plots = AgricultureEstate.Domain.EstatePlotAvailability.Adjust(
                _available_plots, _applied_plot_setting, plots);
            _available_undeveloped_plots = AgricultureEstate.Domain.EstatePlotAvailability.Adjust(
                _available_undeveloped_plots, _applied_undeveloped_plot_setting, undevelopedPlots);
            _applied_plot_setting = plots;
            _applied_undeveloped_plot_setting = undevelopedPlots;
        }
    }
}
