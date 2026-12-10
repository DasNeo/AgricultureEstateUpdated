using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// The estate campaign behavior: saves and loads all estates, runs the hourly and daily
    /// simulation, adds the village "Land Management" menu, and moves prisoners into estates
    /// when parties enter a village.
    /// </summary>
    /// <remarks>
    /// In a Bannerlord Coop session the host runs everything here for every owner. A guest only shows
    /// the menu: its <see cref="Estates"/> hold copies of its own estates, sent by the host
    /// (<see cref="EstateNetwork"/>), and it neither simulates nor saves them.
    /// </remarks>
    public class AgricultureEstateBehavior : CampaignBehaviorBase
    {
        /// <summary>
        /// Every village estate in the current campaign, keyed by village settlement. Saved under the
        /// key <c>"_estates_v2"</c>; the key and type must not change. On a Coop guest: the host's copy of
        /// the guest's estates and of the villages it asked about.
        /// </summary>
        public static Dictionary<Settlement, VillageEstate> Estates = new Dictionary<Settlement, VillageEstate>();

        /// <summary>
        /// The owner ID of the player on this machine; null for a Coop guest Coop has no ID for.
        /// See <see cref="EstatePlayers.LocalOwnerId"/>.
        /// </summary>
        public static string? LocalOwnerId => EstatePlayers.LocalOwnerId;

        /// <summary>Every owner's estate in every village; what the simulation runs on.</summary>
        internal static IEnumerable<OwnerEstate> AllOwnerEstates => Estates.Values.SelectMany(estate => estate.Owners);

        /// <summary>Returns the estates of one owner, one per village where they have one.</summary>
        internal static IEnumerable<OwnerEstate> OwnedBy(string? ownerId) => ownerId == null
            ? Enumerable.Empty<OwnerEstate>()
            : Estates.Values.Select(estate => estate.Find(ownerId)!).Where(owner => owner != null);

        /// <summary>Returns every owner's registered estate in a village, in a stable order.</summary>
        internal static IReadOnlyList<OwnerEstate> EstatesIn(Settlement settlement) =>
            Estates != null && Estates.TryGetValue(settlement, out VillageEstate estate)
                ? estate.Owners.OrderBy(owner => owner.OwnerId, StringComparer.Ordinal).ToList()
                : (IReadOnlyList<OwnerEstate>)Array.Empty<OwnerEstate>();

        /// <summary>Returns an owner's registered estate in a village, if they have one.</summary>
        internal static bool TryGetEstate(Settlement settlement, string? ownerId, out OwnerEstate land)
        {
            land = null!;
            if (ownerId == null || Estates == null || !Estates.TryGetValue(settlement, out VillageEstate estate))
                return false;
            OwnerEstate? owner = estate.Find(ownerId);
            if (owner == null)
                return false;
            land = owner;
            return true;
        }

        private readonly EstateSimulation _simulation = new EstateSimulation(() => AllOwnerEstates.ToList(), new Random());

        public override void RegisterEvents()
        {
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, MenuItems);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, OnNewGameCreated);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, _ => PerkDescriptionRegistrar.Register());
        }

        private void OnNewGameCreated(CampaignGameStarter campaignGameStarter)
        {
            Estates.Clear();
        }

        /// <summary>A Coop guest starts without estates and asks the host for its own.</summary>
        private void OnSessionLaunched(CampaignGameStarter campaignGameStarter)
        {
            if (!CoopIntegration.IsGuest)
                return;
            Estates.Clear();
            EstateNetwork.Request(new EstateRequest { Kind = EstateRequestKind.Refresh });
        }

        /// <summary>Hands prisoners to the estate when a lord enters its village; see <see cref="EstatePrisonerTransfer.OnPartyEnteredVillage"/>. Host only.</summary>
        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (!CoopIntegration.IsGuest)
                EstatePrisonerTransfer.OnPartyEnteredVillage(party, settlement, hero);
        }

        /// <summary>Runs the daily simulation for every owner, then sends connected Coop guests their estates. Host only.</summary>
        private void DailyTick()
        {
            if (CoopIntegration.IsGuest)
                return;
            _simulation.DailyTick();
            EstateNetwork.SendToConnectedGuests();
        }

        private void HourlyTick()
        {
            RefreshVillageIconsOnGrowthToggle();
            if (CoopIntegration.IsGuest)
                return;
            EstateNetwork.DuringHourlySimulation(() =>
            {
                foreach (VillageEstate estate in Estates.Values)
                    estate.ApplyPlotAvailabilitySettings();
                _simulation.HourlyTick();
            });
        }

        // "Estate village growth" value the village map icons were drawn with; null until the first tick.
        private bool? _iconsGrowthSetting;

        /// <summary>
        /// The setting changes villages' hearth levels (<see cref="HearthLevelPatch"/>), but the game only
        /// redraws a village icon when its level changes on its own. Redraws all village icons once
        /// after the setting is toggled.
        /// </summary>
        private void RefreshVillageIconsOnGrowthToggle()
        {
            bool current = EstateConfiguration.EnableVillageGrowth;
            bool changed = _iconsGrowthSetting.HasValue && _iconsGrowthSetting.Value != current;
            _iconsGrowthSetting = current;
            if (!changed)
                return;
            foreach (Village village in Village.All)
                village.Settlement?.Party?.SetLevelMaskIsDirty();
        }

        /// <summary>
        /// Adds the "Land Management" option to the village menu, which opens the estate screen. It is
        /// disabled for a Coop guest without a player ID, whose estates the host couldn't tell apart.
        /// </summary>
        private void MenuItems(CampaignGameStarter campaignGameStarter) => campaignGameStarter.AddGameMenuOption("village", "village_land", new TextObject("{=agricultureestate_gamemenu_land_management}Land Management").ToString(),
            (args) =>
            {
                args.optionLeaveType = TaleWorlds.CampaignSystem.GameMenus.GameMenuOption.LeaveType.Manage;
                if (LocalOwnerId == null)
                {
                    args.IsEnabled = false;
                    args.Tooltip = new TextObject(CoopIntegration.Bridge == null
                        ? "{=agricultureestate_coop_unavailable}Estates for Coop guests need the AgricultureEstate Coop adapter, which could not be loaded. See the game log."
                        : "{=agricultureestate_coop_no_player_id}Coop has no player ID for you, so the host can't keep estates for you.");
                }
                return true;
            }, (args) => EstateScreenController.CreateVMLayer(), false, 1, false);

        /// <summary>
        /// Returns an owner's estate in a village. If they have none, returns a new, empty one that is
        /// not registered: it is neither simulated nor saved until <see cref="Register"/> is called, so
        /// merely opening Land Management leaves nothing behind. A preview in a village nobody owns land
        /// in also gets an unregistered village estate.
        /// </summary>
        public static OwnerEstate FindOrPreviewEstate(Settlement settlement, string ownerId)
        {
            if (!Estates.TryGetValue(settlement, out VillageEstate estate))
                estate = new VillageEstate(settlement.Village);
            return estate.Find(ownerId) ?? new OwnerEstate(estate, ownerId);
        }

        /// <summary>
        /// Registers an estate from <see cref="FindOrPreviewEstate"/> once the player changes it, with its
        /// village estate if that is new. Does nothing if it is registered.
        /// </summary>
        public static void Register(OwnerEstate land)
        {
            Settlement? settlement = land.Village?.Settlement;
            if (settlement == null)
                return;
            if (!Estates.TryGetValue(settlement, out VillageEstate estate))
            {
                estate = land.Shared;
                Estates.Add(settlement, estate);
            }
            estate.Add(land);
        }

        /// <summary>
        /// Saves or loads <see cref="Estates"/> under <c>"_estates_v2"</c>. A save without that key is
        /// from an older version and is converted once from <c>"_village_land"</c> (<see cref="VillageLand.ToVillageEstate"/>),
        /// with all its land as the main hero's; the old key is never written. Saving leaves out
        /// untouched estates; loading repairs each one (<see cref="VillageEstate.RepairAfterLoad"/>).
        /// Both drop estates whose village no longer has an owner. A Coop guest neither saves nor loads
        /// estates: the host's campaign holds them, and the host sends the guest its own.
        /// </summary>
        public override void SyncData(IDataStore dataStore)
        {
            if (CoopIntegration.IsGuest)
                return;
            if (dataStore.IsSaving)
                Estates = Estates.Where(pair => pair.Key != null && pair.Value != null && !pair.Value.PruneForSave())
                    .ToDictionary(pair => pair.Key, pair => pair.Value);

            Dictionary<Settlement, VillageEstate> estates = Estates;
            bool synced = dataStore.SyncData("_estates_v2", ref estates);
            if (dataStore.IsLoading)
                estates = synced && estates != null ? estates : LoadOldSaveFormat(dataStore);

            var kept = new Dictionary<Settlement, VillageEstate>();
            foreach (KeyValuePair<Settlement, VillageEstate> entry in estates)
            {
                if (entry.Key == null || entry.Value == null)
                    continue;
                if (dataStore.IsLoading)
                    entry.Value.RepairAfterLoad(entry.Key);
                if (!(entry.Value.Village?.Owner is null))
                    kept.Add(entry.Key, entry.Value);
            }
            Estates = kept;
        }

        /// <summary>
        /// Reads the estates of a save from before <c>"_estates_v2"</c> and converts them, or returns none
        /// if the save has no estates at all.
        /// </summary>
        private static Dictionary<Settlement, VillageEstate> LoadOldSaveFormat(IDataStore dataStore)
        {
            var oldEstates = new Dictionary<Settlement, VillageLand>();
            var estates = new Dictionary<Settlement, VillageEstate>();
            if (!dataStore.SyncData("_village_land", ref oldEstates) || oldEstates == null)
                return estates;
            foreach (KeyValuePair<Settlement, VillageLand> entry in oldEstates)
            {
                if (entry.Key != null && entry.Value != null)
                    estates[entry.Key] = entry.Value.ToVillageEstate(entry.Key);
            }
            return estates;
        }
    }
}
