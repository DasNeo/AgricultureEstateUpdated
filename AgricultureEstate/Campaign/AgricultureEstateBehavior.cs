using AgricultureEstate.Domain;
using AgricultureEstate.l18n;
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// The estate campaign behavior: saves and loads all estates, runs the hourly and daily
    /// simulation, adds the village "Land Management" menu, and moves prisoners into estates
    /// when parties enter a village.
    /// </summary>
    public class AgricultureEstateBehavior : CampaignBehaviorBase
    {
        /// <summary>
        /// Every village estate in the current campaign, keyed by village settlement. Saved under the
        /// key <c>"_estates_v2"</c>; the key and type must not change.
        /// </summary>
        public static Dictionary<Settlement, VillageEstate> Estates = new Dictionary<Settlement, VillageEstate>();

        /// <summary>
        /// The owner ID of the player on this machine. Always <see cref="EstateOwners.Host"/> for now:
        /// estates are turned off for Coop guests.
        /// </summary>
        public static string LocalOwnerId => EstateOwners.Host;

        /// <summary>Every owner's estate in every village; what the simulation runs on.</summary>
        internal static IEnumerable<OwnerEstate> AllOwnerEstates => Estates.Values.SelectMany(estate => estate.Owners);

        /// <summary>Returns the estates of one owner, one per village where they have one.</summary>
        internal static IEnumerable<OwnerEstate> OwnedBy(string ownerId) =>
            Estates.Values.Select(estate => estate.Find(ownerId)).Where(owner => owner != null)!;

        /// <summary>Returns an owner's registered estate in a village, if they have one.</summary>
        internal static bool TryGetEstate(Settlement settlement, string ownerId, out OwnerEstate land)
        {
            land = null!;
            if (Estates == null || !Estates.TryGetValue(settlement, out VillageEstate estate))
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
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, OnNewGameCreated);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, _ => PerkDescriptionRegistrar.Register());
        }

        private void OnNewGameCreated(CampaignGameStarter campaignGameStarter)
        {
            Estates.Clear();
        }

        /// <summary>Hands prisoners to the estate when a lord enters its village; see <see cref="EstatePrisonerTransfer.OnPartyEnteredVillage"/>.</summary>
        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero) =>
            EstatePrisonerTransfer.OnPartyEnteredVillage(party, settlement, hero);

        private void DailyTick() => _simulation.DailyTick();

        private void HourlyTick()
        {
            RefreshVillageIconsOnGrowthToggle();
            foreach (VillageEstate estate in Estates.Values)
                estate.ApplyPlotAvailabilitySettings();
            _simulation.HourlyTick();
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

        /// <summary>Adds the "Land Management" option to the village menu, which opens the estate screen.</summary>
        private void MenuItems(CampaignGameStarter campaignGameStarter) => campaignGameStarter.AddGameMenuOption("village", "village_land", new TextObject("{=agricultureestate_gamemenu_land_management}Land Management").ToString(),
            (args) =>
            {
                args.optionLeaveType = TaleWorlds.CampaignSystem.GameMenus.GameMenuOption.LeaveType.Manage;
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
        /// Both drop estates whose village no longer has an owner.
        /// </summary>
        public override void SyncData(IDataStore dataStore)
        {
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
