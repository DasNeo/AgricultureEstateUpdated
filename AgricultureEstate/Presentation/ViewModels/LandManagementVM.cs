using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using AgricultureEstate.l18n;
using Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// View model for the village "Land Management" screen (LandManagement.xml): plots, prisoners, stockpile
    /// and projects of the local player's estate in one village. Command and hint method names are bound
    /// by the prefab.
    /// </summary>
    /// <remarks>
    /// Every action is an <see cref="EstateRequest"/>. In single player and on the Coop host it runs at once
    /// (<see cref="EstateActions"/>) and the screen refreshes. On a Coop guest it is sent to the host, and the
    /// screen refreshes when the host's answer arrives (<see cref="EstateNetwork.GuestEstatesChanged"/>);
    /// the guest's party screen and stockpile work on copies so nothing changes locally.
    /// </remarks>
    internal class LandManagementVM : ViewModel
    {
        private const string WaitingForPrices = "{=agricultureestate_coop_waiting_for_prices}Waiting for the host's estate prices.";
        private const string HostNotAnswering = "{=agricultureestate_coop_host_not_answering}The host isn't answering estate requests. Both players need the same AgricultureEstate version, including AgricultureEstate.Coop.dll.";

        /// <summary>Why a guest has no prices yet: still waiting, or a host that never answers.</summary>
        private static string NoPrices => EstateNetwork.HostSeemsSilent ? HostNotAnswering : WaitingForPrices;
        private EstatePrices? Prices => IsGuest ? EstateNetwork.HostPrices : EstateComposition.CurrentPrices();
        private string? _settlementImageID;
        private OwnerEstate _village_land;
        private readonly Settlement? _settlement;

        /// <summary>
        /// Creates the screen for one estate. Old saves are repaired when they load (<see cref="VillageEstate.RepairAfterLoad"/>).
        /// On a Coop guest it asks the host for the village's current state.
        /// </summary>
        public LandManagementVM(OwnerEstate villageLand)
        {
            this._village_land = villageLand;
            this._settlement = villageLand.Village?.Settlement;
            this.SettlementImageID = VillageImageFor(villageLand);
        }

        internal void StartGuestSync()
        {
            EstateNetwork.GuestEstatesChanged += OnGuestEstatesChanged;
            Send(new EstateRequest { Kind = EstateRequestKind.WatchVillage });
        }

        /// <inheritdoc />
        public override void OnFinalize()
        {
            base.OnFinalize();
            EstateNetwork.GuestEstatesChanged -= OnGuestEstatesChanged;
            if (IsGuest)
                EstateNetwork.Request(new EstateRequest { Kind = EstateRequestKind.WatchVillage });
        }

        private static bool IsGuest => CoopIntegration.IsGuest;

        /// <summary>Re-reads the estate after the host's update and refreshes the screen.</summary>
        private void OnGuestEstatesChanged()
        {
            Reload();
            RefreshAll();
        }

        /// <summary>
        /// Picks up the registered estate after an action: the first purchase in a village registers a
        /// new estate in place of the screen's preview.
        /// </summary>
        private void Reload()
        {
            string? ownerId = AgricultureEstateBehavior.LocalOwnerId;
            if (_settlement != null && ownerId != null)
                _village_land = AgricultureEstateBehavior.FindOrPreviewEstate(_settlement, ownerId);
        }

        /// <summary>
        /// Runs an action on this estate: sent to the host on a Coop guest, run at once otherwise, with a
        /// message if it is refused.
        /// </summary>
        private bool Send(EstateRequest request)
        {
            if (string.IsNullOrEmpty(request.SettlementId))
                request.SettlementId = _settlement?.StringId ?? "";
            if (IsGuest)
            {
                if (request.Kind is EstateRequestKind.BuyPlot or EstateRequestKind.SellPlot or EstateRequestKind.StartProject)
                {
                    if (Prices is not EstatePrices prices)
                    {
                        ShowMessage(NoPrices);
                        return false;
                    }
                    request.QuotedPrice = request.PriceAt(prices, HasContractors);
                }
                if (EstateNetwork.Request(request))
                    return true;
                ShowMessage("{=agricultureestate_coop_request_unavailable}The estate request could not be sent to the host.");
                return false;
            }
            string? ownerId = AgricultureEstateBehavior.LocalOwnerId;
            if (ownerId == null)
                return false;
            EstateActions.Outcome outcome = EstateActions.Execute(ownerId, Hero.MainHero, request);
            EstateResultMessages.Show(outcome.Error, outcome.Result);
            Reload();
            RefreshAll();
            return outcome.Succeeded;
        }

        private static bool HasContractors => IsGuest
            ? EstateNetwork.HostHasContractors
            : Hero.MainHero.GetPerkValue(DefaultPerks.Steward.Contractors);

        private static void ShowMessage(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(new TextObject(text).ToString()));

        private void ShowPriceHint(Func<EstatePrices, string> format) =>
            MBInformationManager.ShowHint(Prices is EstatePrices prices ? format(prices) : new TextObject(NoPrices).ToString());

        /// <summary>Returns the village picture for an estate's culture; also used by the ledger rows.</summary>
        internal static string VillageImageFor(OwnerEstate? land)
        {
            switch (land?.Village?.Settlement?.Culture?.StringId)
            {
                case "sturgia": return "gui_bg_village_sturgia_t";
                case "vlandia": return "gui_bg_village_vlanda_t";
                case "khuzait": return "gui_bg_village_khuzait_t";
                case "aserai": return "gui_bg_village_aserai_t";
                case "battania": return "gui_bg_village_battania_t";
                default: return "gui_bg_village_empire_t";
            }
        }

        /// <summary>Whether produced goods are sold to the village market instead of stockpiled.</summary>
        [DataSourceProperty]
        public bool SellToMarket
        {
            get => this._village_land.SellToMarket;
            set
            {
                if (value == this._village_land.SellToMarket)
                    return;
                this._village_land.SellToMarket = value;
                this.OnPropertyChangedWithValue(value, nameof(SellToMarket));
            }
        }

        /// <summary>Whether the estate automatically buys eligible prisoners.</summary>
        [DataSourceProperty]
        public bool BuySlaves
        {
            get => this._village_land.BuySlaves;
            set
            {
                if (value == this._village_land.BuySlaves)
                    return;
                this._village_land.BuySlaves = value;
                this.OnPropertyChangedWithValue(value, nameof(BuySlaves));
            }
        }

        [DataSourceProperty]
        public string CurrentProjectIconSting
        {
            get
            {
                if (this._village_land.CurrentProject == "Land Clearance")
                    return "ae_irrigation";
                if (this._village_land.CurrentProject == "Increase Patrols")
                    return "ae_patrols";
                return this._village_land.CurrentProject == "Expand Storehouse" ? "ae_storehouse" : "ae_storehouse"; // TODO: Add default image back in
            }
        }
        [DataSourceProperty]
        public string CloseString => new TextObject("{=agricultureestate_ui_close}Close").ToString();
        [DataSourceProperty]
        public string UpgradeStorehouseString => new TextObject("{=agricultureestate_ui_upgrade_storehouse}Expand Storehouse").ToString();
        [DataSourceProperty]
        public string UpgradePatrolsString => new TextObject("{=agricultureestate_ui_upgrade_patrols}Increase Patrols").ToString();
        [DataSourceProperty]
        public string LandClearanceString => new TextObject("{=agricultureestate_ui_land_clearance}Land Clearance").ToString();
        [DataSourceProperty]
        public string ProjectQueueString => new TextObject("{=agricultureestate_ui_project_queue}Project Queue").ToString();
        [DataSourceProperty]
        public string CancelString => new TextObject("{=agricultureestate_ui_cancel}Cancel").ToString();
        [DataSourceProperty]
        public string SellToMarketTitleString => new TextObject("{=agricultureestate_ui_sell_to_market}Sell to Market : ").ToString();
        [DataSourceProperty]
        public string ProductionDetailsString => new TextObject("{=agricultureestate_ui_production_details}Production Details").ToString();
        [DataSourceProperty]
        public string BuySlavesTitleString => new TextObject("{=agricultureestate_ui_buy_slaves}Buy Slaves :").ToString();
        [DataSourceProperty]
        public string LandUsageTitleString => new TextObject("{=agricultureestate_ui_land_usage}Land Usage : ").ToString();
        [DataSourceProperty]
        public string RevoltRiskTitleString => new TextObject("{=agricultureestate_ui_revolt_risk}Revolt Risk : ").ToString();
        [DataSourceProperty]
        public string SlaveDeclineTitleString => new TextObject("{=agricultureestate_ui_slave_decline}Slave Decline : ").ToString();
        [DataSourceProperty]
        public string AvailableLandPlotsString => new TextObject("{=agricultureestate_ui_availablelandplots}Available : ").ToString();
        [DataSourceProperty]
        public string OwnedLandPlotsString => new TextObject("{=agricultureestate_ui_owned_landplots}Owned : ").ToString();
        [DataSourceProperty]
        public string LandPlotsString => new TextObject("{=agricultureestate_ui_landplots}Land Plots").ToString();
        [DataSourceProperty]
        public string UndevLandPlotsString => new TextObject("{=agricultureestate_ui_undev_landplots}Undeveloped Land Plots").ToString();
        [DataSourceProperty]
        public string LandManagementString => new TextObject("{=agricultureestate_ui_landmanagement}Land Management").ToString();
        [DataSourceProperty]
        public string LedgerString => new TextObject("{=agricultureestate_ui_ledger}Ledger").ToString();
        /// <summary>Width of the project progress bar fill, matching the 242-unit track in the prefab.</summary>
        [DataSourceProperty]
        public float CurrentProjectProgressWidth => this._village_land.CurrentProject == EstateProjects.None
            ? 0f
            : 242f * Math.Max(0f, Math.Min(1f,
                (float)this._village_land.ProjectProgress / Math.Max(1, EstateConfiguration.ProjectDurationHours)));
        [DataSourceProperty]
        public float BuySlavesKnobOffset => this.BuySlaves ? 70f : 8f;
        [DataSourceProperty]
        public float BuySlavesTextOffset => this.BuySlaves ? 4f : 30f;
        [DataSourceProperty]
        public float SellToMarketKnobOffset => this.SellToMarket ? 82f : 8f;
        [DataSourceProperty]
        public float SellToMarketTextOffset => this.SellToMarket ? 8f : 38f;
        [DataSourceProperty]
        public string UpgradeCostString
        {
            get
            {
                if (Prices is not EstatePrices prices)
                    return new TextObject(NoPrices).ToString();
                int cost = EstateEconomy.CalculateProjectCost(prices.ProjectCost, HasContractors);
                return new TextObject("{=agricultureestate_ui_upgrade_cost}{COST} gold")
                    .SetTextVariable("COST", cost.ToString()).ToString();
            }
        }
        [DataSourceProperty]
        public string UpgradeBuildTimeString => new TextObject("{=agricultureestate_ui_upgrade_build_time}{DAYS} days")
            .SetTextVariable("DAYS", EstateConfiguration.ProjectDurationHours / 24)
            .ToString();
        [DataSourceProperty]
        public string LandClearanceDescription => new TextObject("{=agricultureestate_ui_clearance_description}Converts undeveloped land into usable plots.").ToString();
        [DataSourceProperty]
        public string PatrolsDescription => new TextObject("{=agricultureestate_ui_patrols_description}Reduces slave decline and revolt risk.").ToString();
        [DataSourceProperty]
        public string StorehouseDescription => new TextObject("{=agricultureestate_ui_storehouse_description}Increases stockpile capacity.").ToString();
        [DataSourceProperty]
        public string CurrentProjecProgressString => this._village_land.CurrentProject == EstateProjects.None ? "0/0" : this._village_land.ProjectProgress.ToString() + "/" + EstateConfiguration.ProjectDurationHours;
        [DataSourceProperty]
        public string UpgradeString => this._village_land.CurrentProject == EstateProjects.None ? new TextObject("{=agricultureestate_upgrade_string}Upgrade").ToString() : new TextObject("{=agricultureestate_add_to_queue}Add to Queue").ToString();
        [DataSourceProperty]
        public string CurrentProjectString => this._village_land.CurrentProjectL18N.ToString();
        [DataSourceProperty]
        public string SellToMarketString => this.SellToMarket ? new TextObject("{=agricultureestate_on}On").ToString() : new TextObject("{=agricultureestate_off}Off").ToString();
        [DataSourceProperty]
        public string BuyString => new TextObject("{=agricultureestate_ui_buy}Buy").ToString();
        [DataSourceProperty]
        public string SellString => new TextObject("{=agricultureestate_ui_sell}Sell").ToString();
        [DataSourceProperty]
        public string ManageString => new TextObject("{=agricultureestate_ui_manage}Manage").ToString();
        [DataSourceProperty]
        public string BuySlavesString => this.BuySlaves ? new TextObject("{=agricultureestate_on}On").ToString() : new TextObject("{=agricultureestate_off}Off").ToString();
        [DataSourceProperty]
        public string SellToMarketButton => this.SellToMarket ? "ButtonBrush1" : "ButtonBrush2";
        [DataSourceProperty]
        public string BuySlavesButton => this.BuySlaves ? "ButtonBrush1" : "ButtonBrush2";
        [DataSourceProperty]
        public string UpgradesTitle => new TextObject("{=agricultureestate_ui_upgrades}Upgrades").ToString();
        [DataSourceProperty]
        public string SlavesTitle => new TextObject("{=agricultureestate_ui_slaves}Slaves").ToString();
        [DataSourceProperty]
        public string CapacityText => new TextObject("{=agricultureestate_ui_capacity}Capacity : ").ToString();
        [DataSourceProperty]
        public string StockpileTitle => new TextObject("{=agricultureestate_ui_stockpile}Stockpile").ToString();
        [DataSourceProperty]
        public string CurrentProjectTitle => new TextObject("{=agricultureestate_ui_current_project}Current Project").ToString();
        [DataSourceProperty]
        public string ProgressTitle => new TextObject("{=agricultureestate_ui_progress}Progress : ").ToString();


        
        [DataSourceProperty]
        public string SettlementImageID
        {
            get => _settlementImageID ?? "";
            set
            {
                if (!(value != this._settlementImageID))
                    return;
                this._settlementImageID = value;
                this.OnPropertyChangedWithValue(value, nameof(SettlementImageID));
            }
        }
        [DataSourceProperty]
        public int AvaliblePlots
        {
            get => this._village_land.AvailablePlots;
            set
            {
                if (value == this._village_land.AvailablePlots)
                    return;
                this._village_land.AvailablePlots = value;
                this.OnPropertyChangedWithValue(value, nameof(AvaliblePlots));
            }
        }
        [DataSourceProperty]
        public string SlaveCapacityString => $"{_village_land.Prisoners.TotalManCount}/{10 * OwnedPlots}";
        [DataSourceProperty]
        public float RevoltRisk => this._village_land.SlaveRevoltRisk;
        [DataSourceProperty]
        public string RevoltRiskString => this.RevoltRisk.ToString("0.0") + "%";
        [DataSourceProperty]
        public float SlaveDecline => this._village_land.SlaveDeclineRate();
        [DataSourceProperty]
        public string SlaveDeclineString => this.SlaveDecline.ToString("0.0") + "%";
        [DataSourceProperty]
        public string LandUsageString => string.Format("{0:0.0}", _village_land.OwnedPlots == 0
            ? 0f
            : 100f * _village_land.Prisoners.TotalManCount / (10f * _village_land.OwnedPlots)) + "%";
        [DataSourceProperty]
        public string StockpileCapacityString => $"{EstateOutput.CountStored(_village_land)}/{_village_land.StorageCapacity}";
        [DataSourceProperty]
        public string AvaliblePlotsString => this.AvaliblePlots.ToString();
        [DataSourceProperty]
        public int OwnedPlots
        {
            get => this._village_land.OwnedPlots;
            set
            {
                if (value == this._village_land.OwnedPlots)
                    return;
                this._village_land.OwnedPlots = value;
                this.OnPropertyChangedWithValue(value, nameof(OwnedPlots));
            }
        }
        [DataSourceProperty]
        public string OwnedPlotsString => this.OwnedPlots.ToString();
        [DataSourceProperty]
        public int AvalibleUndevelopedPlots
        {
            get => this._village_land.AvailableUndevelopedPlots;
            set
            {
                if (value == this._village_land.AvailableUndevelopedPlots)
                    return;
                this._village_land.AvailableUndevelopedPlots = value;
                this.OnPropertyChangedWithValue(value, nameof(AvalibleUndevelopedPlots));
            }
        }
        [DataSourceProperty]
        public string AvalibleUndevelopedPlotsString => this.AvalibleUndevelopedPlots.ToString();
        [DataSourceProperty]
        public int OwnedUndevelopedPlots
        {
            get => this._village_land.OwnedUndevelopedPlots;
            set
            {
                if (value == this._village_land.OwnedUndevelopedPlots)
                    return;
                this._village_land.OwnedUndevelopedPlots = value;
                this.OnPropertyChangedWithValue(value, nameof(OwnedUndevelopedPlots));
            }
        }
        [DataSourceProperty]
        public string OwnedUndevelopedPlotsString => this.OwnedUndevelopedPlots.ToString();

        /// <summary>Closes the screen.</summary>
        public void Close() => EstateScreenController.DeleteVMLayer();

        // Names of every bound property, so RefreshAll cannot miss one added later.
        private static readonly string[] BoundPropertyNames = typeof(LandManagementVM)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.IsDefined(typeof(DataSourceProperty), true))
            .Select(property => property.Name)
            .ToArray();

        /// <summary>Tells the screen that every bound value may have changed, after an action changed the estate.</summary>
        private void RefreshAll()
        {
            foreach (string name in BoundPropertyNames)
                OnPropertyChanged(name);
        }

        /// <summary>Returns whether either Shift key is held, for Shift-click shortcuts.</summary>
        private static bool IsShiftDown() => Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);

        /// <summary>
        /// Opens the party screen to move prisoners between the player's party and the estate. Shift-click
        /// instead moves as many eligible prisoners as fit straight into the estate. On a Coop guest the
        /// party screen edits copies and the estate request applies both sides of the transfer.
        /// </summary>
        public void ManageSlaves()
        {
            if (IsShiftDown())
            {
                Send(new EstateRequest { Kind = EstateRequestKind.DepositPrisoners });
            }
            else
            {
                PartyScreenLogic partyScreenLogic = new PartyScreenLogic();
                try
                {
                    TroopRoster dummyTroopRoster = CopyRoster(_village_land.Prisoners);
                    bool coopTransfer = IsGuest || CoopSession.IsActive;
                    TroopRoster rightMembers = coopTransfer ? CopyRoster(PartyBase.MainParty.MemberRoster) : PartyBase.MainParty.MemberRoster;
                    TroopRoster rightPrisoners = coopTransfer ? CopyRoster(PartyBase.MainParty.PrisonRoster) : PartyBase.MainParty.PrisonRoster;
                    if (coopTransfer)
                    {
                        List<RosterEntry> original = EstateActions.PrisonerSnapshot(dummyTroopRoster);
                        EstatePartyScreenPatch.Register(partyScreenLogic, edited => Send(new EstateRequest
                        {
                            Kind = EstateRequestKind.SetPrisoners,
                            OriginalPrisoners = original,
                            Prisoners = EstateActions.PrisonerSnapshot(edited)
                        }));
                    }

                    PartyScreenLogicInitializationData initializationData = new PartyScreenLogicInitializationData()
                    {
                        LeftOwnerParty = null,
                        RightOwnerParty = PartyBase.MainParty,
                        LeftMemberRoster = TroopRoster.CreateDummyTroopRoster(),
                        LeftPrisonerRoster = dummyTroopRoster,
                        RightMemberRoster = rightMembers,
                        RightPrisonerRoster = rightPrisoners,
                        LeftLeaderHero = null,
                        RightLeaderHero = PartyBase.MainParty.LeaderHero,
                        LeftPartyMembersSizeLimit = 0,
                        LeftPartyPrisonersSizeLimit = _village_land.OwnedPlots * 10,
                        RightPartyMembersSizeLimit = PartyBase.MainParty.PartySizeLimit,
                        RightPartyPrisonersSizeLimit = PartyBase.MainParty.PrisonerSizeLimit,
                        LeftPartyName = new TextObject("{=agricultureestate_ui_slaves}Slaves"),
                        RightPartyName = PartyBase.MainParty.Name,
                        TroopTransferableDelegate = new IsTroopTransferableDelegate(TroopTransferableDelegate),
                        PartyPresentationDoneButtonDelegate = new PartyPresentationDoneButtonDelegate(ManageDone),
                        PartyPresentationDoneButtonConditionDelegate = null,
                        PartyPresentationCancelButtonActivateDelegate = null,
                        PartyPresentationCancelButtonDelegate = null,
                        IsDismissMode = true,
                        IsTroopUpgradesDisabled = coopTransfer,
                        Header = new TextObject("{=agricultureestate_ui_manage_slaves}Manage Slaves"),
                        PartyScreenClosedDelegate = null,
                        TransferHealthiesGetWoundedsFirst = false,
                        ShowProgressBar = false,
                        MemberTransferState = coopTransfer ? PartyScreenLogic.TransferState.NotTransferable : PartyScreenLogic.TransferState.Transferable,
                        PrisonerTransferState = PartyScreenLogic.TransferState.Transferable,
                        AccompanyingTransferState = PartyScreenLogic.TransferState.NotTransferable,
                        PartyScreenMode = PartyScreenHelper.PartyScreenMode.PrisonerManage
                    };
                    partyScreenLogic.Initialize(initializationData);
                    PartyState state = Game.Current.GameStateManager.CreateState<PartyState>();
                    state.PartyScreenLogic = partyScreenLogic;
                    if (coopTransfer)
                        state.PartyScreenMode = PartyScreenHelper.PartyScreenMode.PrisonerManage;
                    state.Initialize();
                    Game.Current.GameStateManager.PushState(state);
                }
                catch (Exception ex)
                {
                    EstateLog.Error("Opening slave management failed. "
                        + $"Village: {_village_land.Village?.Name} ({_village_land.Village?.Settlement.StringId}); "
                        + $"OwnedPlots: {_village_land.OwnedPlots}; Prisoners: {_village_land.Prisoners?.TotalManCount}", ex);
                }
            }
        }

        /// <summary>Party screen rule: only prisoners that may work an estate can be moved to it.</summary>
        private bool TroopTransferableDelegate(
          CharacterObject character,
          PartyScreenLogic.TroopType type,
          PartyScreenLogic.PartyRosterSide side,
          PartyBase LeftOwnerParty)
        {
            return type == PartyScreenLogic.TroopType.Prisoner && EstatePrisonerTransfer.CanWorkEstate(character, Hero.MainHero);
        }

        /// <summary>Party screen "Done": refuses if the estate would hold more prisoners than its plots allow, otherwise keeps the new estate roster.</summary>
        private bool ManageDone(
          TroopRoster leftMemberRoster,
          TroopRoster leftPrisonRoster,
          TroopRoster rightMemberRoster,
          TroopRoster rightPrisonRoster,
          FlattenedTroopRoster takenPrisonerRoster,
          FlattenedTroopRoster releasedPrisonerRoster,
          bool isForced,
          PartyBase? leftParty = null,
          PartyBase? rightParty = null)
        {
            if (leftPrisonRoster.TotalManCount > _village_land.OwnedPlots * 10)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    Localization.SetTextVariables("{=agricultureestate_slave_capacity_exceeded}Slave Capacity of {SLAVE_CAPACITY} exceeded",
                    new KeyValuePair<string, string?>("SLAVE_CAPACITY", (_village_land.OwnedPlots * 10).ToString())).ToString()));
                return false;
            }
            // Copy: the party screen owns leftPrisonRoster and may keep using it after closing.
            this._village_land.Prisoners = CopyRoster(leftPrisonRoster);
            AgricultureEstateBehavior.Register(_village_land);
            RefreshAll();
            return true;
        }

        /// <summary>Returns a new roster with the same troops, wounded counts included, not tied to any party.</summary>
        private static TroopRoster CopyRoster(TroopRoster source)
        {
            TroopRoster copy = TroopRoster.CreateDummyTroopRoster();
            foreach (TroopRosterElement element in source.GetTroopRoster())
                copy.AddToCounts(element.Character, element.Number, false, element.WoundedNumber, 0, true, -1);
            return copy;
        }

        /// <summary>Opens the stash or the guest stockpile picker. Shift-click withdraws all goods.</summary>
        public void ManageStockpile()
        {
            if (IsShiftDown())
                Send(new EstateRequest { Kind = EstateRequestKind.WithdrawStockpile });
            else if (IsGuest)
                OpenGuestStockpile();
            else
                InventoryScreenHelper.OpenScreenAsStash(this._village_land.Stockpile);
        }

        private void OpenGuestStockpile()
        {
            var items = _village_land.Stockpile
                .Where(element => element.EquipmentElement.Item != null && element.Amount > 0)
                .GroupBy(element => element.EquipmentElement.Item)
                .OrderBy(group => group.Key.Name.ToString())
                .Select(group =>
                {
                    int count = group.Sum(element => element.Amount);
                    string label = new TextObject("{=agricultureestate_coop_stockpile_stack}{ITEM} × {COUNT}")
                        .SetTextVariable("ITEM", group.Key.Name).SetTextVariable("COUNT", count).ToString();
                    return new InquiryElement(new RosterEntry(group.Key.StringId, count), label, null, true, "");
                }).ToList();

            if (items.Count == 0)
            {
                ShowMessage("{=agricultureestate_coop_stockpile_empty}The stockpile is empty.");
                return;
            }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                StockpileTitle, new TextObject("{=agricultureestate_coop_stockpile_pick}Select the stacks to withdraw.").ToString(),
                items, true, 1, items.Count, new TextObject("{=agricultureestate_coop_stockpile_withdraw}Withdraw").ToString(),
                new TextObject("{=agricultureestate_ui_close}Close").ToString(),
                selected =>
                {
                    if (selected.Count > 0)
                        Send(new EstateRequest
                        {
                            Kind = EstateRequestKind.WithdrawStockpile,
                            StockpileItems = selected.Select(entry => (RosterEntry)entry.Identifier).ToList()
                        });
                }, _ => { }));
        }

        /// <summary>Buys one developed plot.</summary>
        public void ExecuteBuyPlot() => Send(new EstateRequest { Kind = EstateRequestKind.BuyPlot });
        /// <summary>Sells one developed plot.</summary>
        public void ExecuteSellPlot() => Send(new EstateRequest { Kind = EstateRequestKind.SellPlot });
        /// <summary>Buys one undeveloped plot.</summary>
        public void ExecuteBuyUndevelopedPlot() => Send(new EstateRequest { Kind = EstateRequestKind.BuyPlot, Undeveloped = true });
        /// <summary>Sells one undeveloped plot.</summary>
        public void ExecuteSellUndevelopedPlot() => Send(new EstateRequest { Kind = EstateRequestKind.SellPlot, Undeveloped = true });

        /// <summary>Toggles selling to market for this estate; Shift-click sets every estate to the new value.</summary>
        public void ExecuteToggleSellToMarket() => Send(new EstateRequest
        {
            Kind = EstateRequestKind.SetSellToMarket,
            Value = !SellToMarket,
            AllEstates = IsShiftDown()
        });

        /// <summary>Starts or queues a Land Clearance project.</summary>
        public void ExecuteStartLandClearance() => StartProject(EstateProjects.LandClearance);
        /// <summary>Starts or queues an Increase Patrols project.</summary>
        public void ExecuteStartIncreasePatrols() => StartProject(EstateProjects.IncreasePatrols);
        /// <summary>Starts or queues an Expand Storehouse project.</summary>
        public void ExecuteStartExpandStorehouse() => StartProject(EstateProjects.ExpandStorehouse);

        /// <summary>Starts or queues a project using the owner's Steward skill and Contractors perk.</summary>
        private void StartProject(string project) => Send(new EstateRequest { Kind = EstateRequestKind.StartProject, Project = project });

        /// <summary>Cancels the running project without a refund.</summary>
        public void ExecuteCancelProject() => Send(new EstateRequest { Kind = EstateRequestKind.CancelProject });

        /// <summary>Toggles automatic prisoner buying for this estate; Shift-click sets every estate to the new value.</summary>
        public void ExecuteToggleBuySlaves() => Send(new EstateRequest
        {
            Kind = EstateRequestKind.SetBuySlaves,
            Value = !BuySlaves,
            AllEstates = IsShiftDown()
        });

        /// <summary>Opens the estate ledger listing all estates.</summary>
        public void ExecuteOpenLedger()
        {
            this.ExecuteEndHint();
            EstateScreenController.CreateVMLayer2();
        }
        /// <summary>Tooltip: what developed plots are.</summary>
        public void ExecuteBeginPlotsHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_land_suitable}Land suitable to agriculture and resource extraction").ToString());

        /// <summary>Tooltip: what undeveloped plots are.</summary>
        public void ExecuteBeginUndevelopedPlotsHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_land_needs_clearing}Land that needs to be cleared before it can be put to use").ToString());

        /// <summary>Tooltip: developed plot buy price.</summary>
        public void ExecuteBeginBuyPlotHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_buy_land}Buy for {PLOT_BUY_PRICE}{GOLD_ICON} gold",
                new KeyValuePair<string, string?>("PLOT_BUY_PRICE", prices.PlotBuyPrice.ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString());

        /// <summary>Tooltip: developed plot sell price.</summary>
        public void ExecuteBeginSellPlotHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_sell_land}Sell for {PLOT_SELL_PRICE}{GOLD_ICON} gold",
                new KeyValuePair<string, string?>("PLOT_SELL_PRICE", prices.PlotSellPrice.ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString());

        /// <summary>Tooltip: undeveloped plot buy price.</summary>
        public void ExecuteBeginBuyUndevelopedPlotHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_buy_undev_land}Buy for {PLOT_UNDEV_BUY_PRICE}{GOLD_ICON} gold",
                new KeyValuePair<string, string?>("PLOT_UNDEV_BUY_PRICE", prices.UndevelopedPlotBuyPrice.ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString());

        /// <summary>Tooltip: undeveloped plot sell price.</summary>
        public void ExecuteBeginSellUndevelopedPlotHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_sell_undev_land}Sell for {PLOT_UNDEV_SELL_PRICE}{GOLD_ICON} gold",
                new KeyValuePair<string, string?>("PLOT_UNDEV_SELL_PRICE", prices.UndevelopedPlotSellPrice.ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString());

        /// <summary>Tooltip: which prisoners can work, capacity, and the Shift-click deposit.</summary>
        public void ExecuteBeginSlavesHint() => MBInformationManager.ShowHint(new TextObject(
            EstatePrisonerTransfer.AllowsNonBandits(Hero.MainHero)
                ? "{=agricultureestate_hint_all_prisoners_as_slaves}All non-hero prisoners can be used as labor.\nCapacity for slaves determined by number of owned plots\nShift click to quick deposit"
                : "{=agricultureestate_hint_prisoner_as_slaves}Bandits prisoners can be used as labor.\nCapacity for slaves determined by number of owned plots\nShift click to quick deposit").ToString());

        /// <summary>Tooltip: what escape and revolt risk mean, and land rent.</summary>
        public void ExecuteBeginRiskHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_slave_decline}Slave decline is daily chance for each slaves to escape.\nRevolt risk is daily chance for slaves to violently rebel in mass.\nRevolt risk is increase if slaves outnumber the village militia\nBuilding upgrades can improve these number.\nLand not used by slave labor will generate a small amount of land rent every day").ToString());

        /// <summary>Tooltip: estimated daily output per good and estimated daily rent.</summary>
        public void ExecuteBeginOutputHint()
        {
            string str = new TextObject("{=agricultureestate_estimated_daily_output}Estimated Daily Output").ToString();
            if (_village_land.Village is not null)
            {
                // Same rules as EstateSimulation.ProductionTick and the daily rent payout.
                if (EstateOutput.IsProducing(_village_land))
                {
                    int prisoners = _village_land.Prisoners.TotalManCount;
                    float multiplier = EstateOutput.CalculateMultiplier(_village_land.Village, Hero.MainHero);
                    foreach ((ItemObject, float) production in _village_land.Village.VillageType.Productions)
                    {
                        if (production.Item2 <= 0f)
                            continue;
                        float daily = EstateProduction.CalculateDailyOutput(prisoners, production.Item2, multiplier, EstateConfiguration.SlaveProductionScale);
                        str += new TextObject("{=agricultureestate_estimated_daily_output_entry}{NEWLINE}{MULTIPLIER} X {ITEM}",
                            new Dictionary<string, object>()
                            {
                                { "MULTIPLIER", string.Format("{0:0.00}", daily) },
                                { "ITEM",  production.Item1.Name }
                            }).ToString();
                    }
                }
                float rent = EstateIncome.CalculateRent(_village_land);
                MBInformationManager.ShowHint(str + "\n" + new TextObject(
                    "{=agricultureestate_estimated_daily_output_rent}{MULTIPLIER}{GOLD_ICON} X Land Rent",
                    new Dictionary<string, object>() {
                        { "MULTIPLIER", string.Format("{0:0.00}", rent) }
                    }));
            }
        }

        /// <summary>Tooltip: how the stockpile works and the Shift-click withdraw.</summary>
        public void ExecuteBeginStockpileHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_production}Goods produced will be added to the stockpile and can be withdrawn at a later time.\n  If storage capacity is exceeded, then production will stop.\nShift click to quick withdraw all").ToString());

        /// <summary>Tooltip: selling to the village market.</summary>
        public void ExecuteBeginSellToMarketHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_sell_goods_to_village}Goods produce can be set to be automatically sold to the village market.\nBe aware that the village market tends to pay less for goods than town markets\nClick to turn {STATUS}").SetTextVariable("STATUS", (this.SellToMarket ? new TextObject("{=agricultureestate_off}Off").ToString() : new TextObject("{=agricultureestate_on}On").ToString())).ToString());

        /// <summary>Tooltip: Land Clearance cost and duration, plus its growth bonus when Estate village growth is on.</summary>
        public void ExecuteBeginLandClearanceHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_land_clearing}Land Clearance will convert 1 owned undeveloped plot into a normal plot\nCost: {LAND_CLEARING_COST}{GOLD_ICON}\nTime: {PROJECT_DURATION_HOURS} hours",
                new KeyValuePair<string, string?>("LAND_CLEARING_COST", EstateEconomy.CalculateProjectCost(prices.ProjectCost, HasContractors).ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null),
                new KeyValuePair<string, string?>("PROJECT_DURATION_HOURS", EstateConfiguration.ProjectDurationHours.ToString())).ToString()
            + (EstateConfiguration.EnableVillageGrowth
                ? "\n" + new TextObject("{=agricultureestate_hint_land_clearing_growth}Each cleared plot adds 0.1 hearths per day to the village's growth").ToString()
                : ""));

        /// <summary>Tooltip: Increase Patrols effect, cost and duration.</summary>
        public void ExecuteBeginPatrolsHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_patrol_upgrade}Increasing patrol decreases escape chance by 0.5% and revolt risk by 0.1% per level.  This Upgrade can be done a max of 8 times\nCost: {PATROL_UPGRADE_COST}{GOLD_ICON}\nTime: {PROJECT_DURATION_HOURS} hours",
                new KeyValuePair<string, string?>("PATROL_UPGRADE_COST", EstateEconomy.CalculateProjectCost(prices.ProjectCost, HasContractors).ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null),
                new KeyValuePair<string, string?>("PROJECT_DURATION_HOURS", EstateConfiguration.ProjectDurationHours.ToString())).ToString());

        /// <summary>Tooltip: Expand Storehouse effect, cost and duration.</summary>
        public void ExecuteBeginStorehouseHint() => ShowPriceHint(prices =>
            Localization.SetTextVariables("{=agricultureestate_hint_storehouse_upgrade}Expanding Storehouse increases storage capacity by 500\nCost: {STOREHOUSE_UPGRADE_COST}{GOLD_ICON}\nTime: {PROJECT_DURATION_HOURS} hours",
                new KeyValuePair<string, string?>("STOREHOUSE_UPGRADE_COST", EstateEconomy.CalculateProjectCost(prices.ProjectCost, HasContractors).ToString()),
                new KeyValuePair<string, string?>("GOLD_ICON", null),
                new KeyValuePair<string, string?>("PROJECT_DURATION_HOURS", EstateConfiguration.ProjectDurationHours.ToString())).ToString());

        /// <summary>Tooltip: cancelling a project loses its progress and cost.</summary>
        public void ExecuteBeginCancelProjectHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_abort_upgrade}All progress will be lost and gold cost will not be refunded").ToString());

        /// <summary>Tooltip: the project queue in order.</summary>
        public void ExecuteBeginProjectQueueHint()
        {
            string str = "";
            if (this._village_land.ProjectQueue == null || TaleWorlds.Core.Extensions.IsEmpty<string>(_village_land.ProjectQueue))
            {
                if (this._village_land.ProjectQueue == null)
                    this._village_land.ProjectQueue = new Queue<string>();
                str = new TextObject("{=agricultureestate_build_queue_empty}Build Queue Empty").ToString();
            }
            else
            {
                TextObject[] array = this._village_land.GetProjectQueueArrayL18N();
                for (int index = 0; index < array.Length; ++index)
                    str += new TextObject("{=agricultureestate_build_queue_hint}{ORDER}-{BUILDING}{NEWLINE}", new Dictionary<string, object>() { { "ORDER", (index + 1).ToString() }, { "BUILDING", array[index] } }).ToString();
            }
            MBInformationManager.ShowHint(str);
        }

        /// <summary>Tooltip: automatic prisoner buying and its Shift-click.</summary>
        public void ExecuteBeginBuySlavesHint() => MBInformationManager.ShowHint(new TextObject(
            EstatePrisonerTransfer.AllowsNonBandits(Hero.MainHero)
                ? "{=agricultureestate_hint_auto_buy_all_prisoners}Automatically buy non-hero prisoners from any party that visits this village\nClick to turn {STATUS}"
                : "{=agricultureestate_hint_auto_buy_prisoners}Automatically buy bandits prisoners from any party that visits this village\nClick to turn {STATUS}")
          .SetTextVariable("STATUS", (this.BuySlaves ? new TextObject("{=agricultureestate_off}Off").ToString() : new TextObject("{=agricultureestate_on}On").ToString())).ToString()
          + new TextObject("{=agricultureestate_shift_click_hint}{NEWLINE}Shift click will set all estates").ToString());

        /// <summary>Tooltip: the estate ledger button.</summary>
        public void ExecuteBeginLedgerHint() => MBInformationManager.ShowHint(new TextObject("{=agricultureestate_hint_show_ledger}Open business ledger that shows stats of all owned estates").ToString());

        /// <summary>Hides the current tooltip.</summary>
        public void ExecuteEndHint() => MBInformationManager.HideInformations(); //InformationManager.HideInformations();
    }
}
