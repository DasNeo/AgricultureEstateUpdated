using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Runs an <see cref="EstateRequest"/> for an owner. Used by Land Management in single player and on
    /// the Coop host, and by the host for requests from Coop guests (<see cref="EstateNetwork"/>), so both
    /// follow the same rules. Never runs on a guest: gold, rosters and hearths only change on the host.
    /// </summary>
    internal static class EstateActions
    {
        /// <summary>The outcome of a request.</summary>
        internal readonly struct Outcome
        {
            public Outcome(EstateRequestError error, EstateCommandResult result = EstateCommandResult.Success)
            {
                Error = error;
                Result = result;
            }

            /// <summary>Why the request was refused before it ran, if it was.</summary>
            public EstateRequestError Error { get; }

            /// <summary>The estate command's result, if it ran.</summary>
            public EstateCommandResult Result { get; }

            /// <summary>Whether the request ran and succeeded.</summary>
            public bool Succeeded => Error == EstateRequestError.None && Result == EstateCommandResult.Success;

            public static readonly Outcome Success = new Outcome(EstateRequestError.None);
            public static readonly Outcome Invalid = new Outcome(EstateRequestError.InvalidRequest);
        }

        /// <summary>
        /// Runs a request for <paramref name="ownerId"/>, played by <paramref name="owner"/>. Prisoner and
        /// stockpile transfers use the owner hero's party. A changed estate is registered so it is
        /// simulated and saved.
        /// </summary>
        public static Outcome Execute(string ownerId, Hero owner, EstateRequest request, bool requirePriceQuote = false)
        {
            if (request.Kind == EstateRequestKind.Refresh)
                return Outcome.Success;
            if ((request.Kind == EstateRequestKind.SetSellToMarket || request.Kind == EstateRequestKind.SetBuySlaves) && request.AllEstates)
            {
                foreach (OwnerEstate estate in AgricultureEstateBehavior.OwnedBy(ownerId).ToList())
                    SetToggle(estate, request);
                // The estate on screen too, below, if a village is given.
                if (string.IsNullOrEmpty(request.SettlementId))
                    return Outcome.Success;
            }

            Settlement? settlement = Settlement.Find(request.SettlementId);
            if (settlement?.Village == null)
                return new Outcome(EstateRequestError.UnknownVillage);
            EstatePrices prices = EstateComposition.CurrentPrices();
            bool contractors = request.Kind == EstateRequestKind.StartProject && owner.GetPerkValue(DefaultPerks.Steward.Contractors);
            if (requirePriceQuote && !request.AcceptsPrice(prices, contractors))
                return new Outcome(EstateRequestError.PriceChanged);

            OwnerEstate land = AgricultureEstateBehavior.FindOrPreviewEstate(settlement, ownerId);
            var sharedBefore = land.Shared.SharedState();

            Outcome outcome = Run(land, owner, request, prices, contractors);
            if (outcome.Succeeded)
            {
                AgricultureEstateBehavior.Register(land);
                if (land.Shared.SharedState() != sharedBefore)
                    EstateNetwork.SendVillageChanges(new[] { settlement }, exceptGuest: ownerId);
            }
            return outcome;
        }

        private static Outcome Run(OwnerEstate land, Hero owner, EstateRequest request, EstatePrices prices, bool contractors)
        {
            switch (request.Kind)
            {
                case EstateRequestKind.BuyPlot:
                    return Ran(EstateComposition.CreateManagement(land, owner, prices).BuyPlot(request.Undeveloped));
                case EstateRequestKind.SellPlot:
                    return Ran(EstateComposition.CreateManagement(land, owner, prices).SellPlot(request.Undeveloped));
                case EstateRequestKind.StartProject:
                    return Ran(EstateComposition.CreateManagement(land, owner, prices).StartProject(request.Project,
                        owner.GetSkillValue(DefaultSkills.Steward), contractors));
                case EstateRequestKind.CancelProject:
                    EstateComposition.CreateManagement(land).CancelProject();
                    return Outcome.Success;
                case EstateRequestKind.SetSellToMarket:
                case EstateRequestKind.SetBuySlaves:
                    SetToggle(land, request);
                    return Outcome.Success;
                case EstateRequestKind.DepositPrisoners:
                    if (PartyOf(land, owner) is not MobileParty depositor)
                        return Outcome.Invalid;
                    EstatePrisonerTransfer.MoveToEstate(land, depositor.PrisonRoster);
                    return Outcome.Success;
                case EstateRequestKind.SetPrisoners:
                    return PartyOf(land, owner) is MobileParty party
                        ? SetPrisoners(land, owner, party, request)
                        : Outcome.Invalid;
                case EstateRequestKind.WithdrawStockpile:
                    if (PartyOf(land, owner) is not MobileParty receiver)
                        return Outcome.Invalid;
                    return WithdrawStockpile(land.Stockpile, receiver.ItemRoster, request.StockpileItems);
                default:
                    return Outcome.Invalid;
            }
        }

        private static Outcome Ran(EstateCommandResult result) => new Outcome(EstateRequestError.None, result);

        private static MobileParty? PartyOf(OwnerEstate land, Hero owner) =>
            EstatePlayers.IsLocal(land.OwnerId) ? MobileParty.MainParty : owner.PartyBelongedTo;

        private static void SetToggle(OwnerEstate land, EstateRequest request)
        {
            if (request.Kind == EstateRequestKind.SetSellToMarket)
                land.SellToMarket = request.Value;
            else
                land.BuySlaves = request.Value;
        }

        private static Outcome SetPrisoners(OwnerEstate land, Hero owner, MobileParty party, EstateRequest request)
        {
            TroopRoster partyPrisoners = party.PrisonRoster;
            EstateRequestError error = EstatePrisonerEdit.Plan(request.OriginalPrisoners, PrisonerSnapshot(land.Prisoners),
                request.Prisoners, PrisonerSnapshot(partyPrisoners), land.OwnedPlots * 10, party.Party.PrisonerSizeLimit, out var changes);
            if (error != EstateRequestError.None)
                return new Outcome(error);

            var moves = new List<(CharacterObject Character, int Count, int Wounded)>();
            foreach ((string id, int count, int wounded) in changes)
            {
                CharacterObject? character = MBObjectManager.Instance.GetObject<CharacterObject>(id);
                if (character == null || ((wounded > 0 || count > wounded) && !EstatePrisonerTransfer.CanWorkEstate(character, owner)))
                    return Outcome.Invalid;
                moves.Add((character, count, wounded));
            }
            foreach ((CharacterObject character, int count, int wounded) in moves)
            {
                partyPrisoners.AddToCounts(character, -count, false, -wounded, 0, true, -1);
                land.Prisoners.AddToCounts(character, count, false, wounded, 0, true, -1);
            }
            return Outcome.Success;
        }

        internal static List<RosterEntry> PrisonerSnapshot(TroopRoster roster) => roster.GetTroopRoster()
            .Where(element => element.Character != null && element.Number > 0)
            .Select(element => new RosterEntry(element.Character.StringId, element.Number, element.WoundedNumber))
            .ToList();

        private static Outcome WithdrawStockpile(ItemRoster stockpile, ItemRoster inventory, IReadOnlyList<RosterEntry> requested)
        {
            List<ItemRosterElement> stacks = stockpile
                .Where(element => element.EquipmentElement.Item != null && element.Amount > 0).ToList();
            List<RosterEntry> counts = stacks
                .Select(stack => new RosterEntry(stack.EquipmentElement.Item.StringId, stack.Amount)).ToList();
            EstateRequestError error = EstateStockpileWithdrawal.Plan(counts, requested, out var moves);
            if (error != EstateRequestError.None)
                return new Outcome(error);
            foreach ((int stack, int count) in moves)
            {
                EquipmentElement item = stacks[stack].EquipmentElement;
                stockpile.AddToCounts(item, -count);
                inventory.AddToCounts(item, count);
            }
            return Outcome.Success;
        }
    }
}
