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
        /// Every village estate in the current campaign, keyed by village settlement.
        /// Saved under the key <c>"_village_land"</c>; the key and type must not change.
        /// </summary>
        public static Dictionary<Settlement, VillageLand> VillageLands = new Dictionary<Settlement, VillageLand>();

        /// <summary>Production sales collected by all estates at the last daily tick. Not read anywhere.</summary>
        public static int LastDayTotalSales;
        private readonly EstateSimulation _simulation = new EstateSimulation(() => VillageLands, new Random());

        public override void RegisterEvents()
        {
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, MenuItems);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, OnNewGameCreated);
            PerkDescriptionRegistrar.Register();
        }

        private void OnNewGameCreated(CampaignGameStarter campaignGameStarter)
        {
            VillageLands.Clear();
        }

        /// <summary>Returns the estate's current daily rent. Kept for compatibility; use <see cref="EstateIncome.CalculateRent"/>.</summary>
        public static float CalculateGold(VillageLand land) => EstateIncome.CalculateRent(land);

        /// <summary>Hands prisoners to the estate when a lord enters its village; see <see cref="EstatePrisonerTransfer.OnPartyEnteredVillage"/>.</summary>
        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero) =>
            EstatePrisonerTransfer.OnPartyEnteredVillage(party, settlement, hero);

        private void DailyTick() => LastDayTotalSales = _simulation.DailyTick();

        private void HourlyTick()
        {
            RefreshVillageIconsOnGrowthToggle();
            foreach (VillageLand land in VillageLands.Values)
                land.ApplyPlotAvailabilitySettings();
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
            }, (args) => CreateVMLayer(), false, 1, false);

        // Compatibility entry points; screen ownership belongs to Presentation.
        public static void CreateVMLayer(VillageLand? village = null) => EstateScreenController.CreateVMLayer(village);
        public static void DeleteVMLayer() => EstateScreenController.DeleteVMLayer();
        public static void CreateVMLayer2() => EstateScreenController.CreateVMLayer2();
        public static void DeleteVMLayer2() => EstateScreenController.DeleteVMLayer2();
        public static EstateListVM? estateListVM
        {
            get => EstateScreenController.estateListVM;
            set => EstateScreenController.estateListVM = value;
        }

        /// <summary>
        /// Returns the estate for a village settlement. A village without one gets a new, empty estate
        /// that is not registered: it is neither simulated nor saved until <see cref="Register"/> is called,
        /// so merely opening Land Management leaves nothing behind.
        /// </summary>
        public static VillageLand FindOrPreviewVillageLand(Settlement settlement) =>
            VillageLands.TryGetValue(settlement, out VillageLand land) ? land : new VillageLand(settlement.Village);

        /// <summary>Registers an estate from <see cref="FindOrPreviewVillageLand"/> once the player changes it. Does nothing if it is registered.</summary>
        public static void Register(VillageLand land)
        {
            Settlement? settlement = land.Village?.Settlement;
            if (settlement != null && !VillageLands.ContainsKey(settlement))
                VillageLands.Add(settlement, land);
        }

        /// <summary>
        /// Saves or loads <see cref="VillageLands"/> under <c>"_village_land"</c>. Saving leaves out
        /// untouched estates; loading repairs each estate (<see cref="VillageLand.RepairAfterLoad"/>).
        /// Both drop estates whose village no longer has an owner.
        /// </summary>
        public override void SyncData(IDataStore dataStore)
        {
            if (dataStore.IsSaving)
                VillageLands = VillageLands.Where(pair => pair.Value != null && !pair.Value.IsUntouched)
                    .ToDictionary(pair => pair.Key, pair => pair.Value);

            if (!dataStore.SyncData<Dictionary<Settlement, VillageLand>>("_village_land", ref VillageLands))
                VillageLands.Clear();

            Dictionary<Settlement, VillageLand> newVillageLands = new Dictionary<Settlement, VillageLand>();
            foreach (var vil in VillageLands)
            {
                if (vil.Key == null || vil.Value == null)
                    continue;
                if (dataStore.IsLoading)
                    vil.Value.RepairAfterLoad(vil.Key);
                if (!(vil.Value.Village?.Owner is null))
                    newVillageLands.Add(vil.Key, vil.Value);
            }
            VillageLands = newVillageLands;
        }
    }
}
