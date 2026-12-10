using System;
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
        public static Outcome Execute(string ownerId, Hero owner, EstateRequest request)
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
            OwnerEstate land = AgricultureEstateBehavior.FindOrPreviewEstate(settlement, ownerId);

            Outcome outcome = Run(land, owner, request);
            if (outcome.Succeeded)
                AgricultureEstateBehavior.Register(land);
            return outcome;
        }

        private static Outcome Run(OwnerEstate land, Hero owner, EstateRequest request)
        {
            switch (request.Kind)
            {
                case EstateRequestKind.BuyPlot:
                    return Ran(EstateComposition.CreateManagement(land, owner).BuyPlot(request.Undeveloped));
                case EstateRequestKind.SellPlot:
                    return Ran(EstateComposition.CreateManagement(land, owner).SellPlot(request.Undeveloped));
                case EstateRequestKind.StartProject:
                    return Ran(EstateComposition.CreateManagement(land, owner).StartProject(request.Project,
                        owner.GetSkillValue(DefaultSkills.Steward), owner.GetPerkValue(DefaultPerks.Steward.Contractors)));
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
                        ? SetPrisoners(land, owner, party.PrisonRoster, request.Prisoners)
                        : Outcome.Invalid;
                case EstateRequestKind.WithdrawStockpile:
                    if (PartyOf(land, owner) is not MobileParty receiver)
                        return Outcome.Invalid;
                    foreach (ItemRosterElement element in land.Stockpile)
                        receiver.ItemRoster.AddToCounts(element.EquipmentElement, element.Amount);
                    land.Stockpile = new ItemRoster();
                    return Outcome.Success;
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

        /// <summary>
        /// Makes the estate's prisoners match <paramref name="desired"/> by moving the difference between
        /// the estate and the owner's party: the result of a guest's party screen. Refused as a whole if
        /// any troop is unknown or listed twice, can't work an estate, isn't in the party, or the estate
        /// would hold more than its plots allow. Moved troops keep their wounds; healthy ones move first.
        /// </summary>
        private static Outcome SetPrisoners(OwnerEstate land, Hero owner, TroopRoster party, IReadOnlyList<RosterEntry> desired)
        {
            var target = new Dictionary<CharacterObject, int>();
            foreach (RosterEntry entry in desired)
            {
                CharacterObject? character = MBObjectManager.Instance.GetObject<CharacterObject>(entry.Id);
                if (character == null || target.ContainsKey(character))
                    return Outcome.Invalid;
                if (entry.Count > 0)
                    target.Add(character, entry.Count);
            }
            if (target.Values.Sum() > land.OwnedPlots * 10)
                return Ran(EstateCommandResult.PrisonerCapacityExceeded);

            var changes = new List<(CharacterObject Character, int Delta)>();
            foreach (CharacterObject character in target.Keys.Union(land.Prisoners.GetTroopRoster()
                .Where(element => element.Character != null).Select(element => element.Character)))
            {
                int delta = (target.TryGetValue(character, out int wanted) ? wanted : 0) - land.Prisoners.GetTroopCount(character);
                if (delta > 0 && (!EstatePrisonerTransfer.CanWorkEstate(character, owner) || party.GetTroopCount(character) < delta))
                    return Outcome.Invalid;
                if (delta != 0)
                    changes.Add((character, delta));
            }

            foreach ((CharacterObject character, int delta) in changes)
            {
                if (delta > 0)
                    MoveTroops(party, land.Prisoners, character, delta);
                else
                    MoveTroops(land.Prisoners, party, character, -delta);
            }
            return Outcome.Success;
        }

        /// <summary>Moves troops of one kind between rosters, healthy ones first.</summary>
        private static void MoveTroops(TroopRoster from, TroopRoster to, CharacterObject character, int count)
        {
            int index = from.FindIndexOfTroop(character);
            int wounded = index >= 0 ? from.GetElementWoundedNumber(index) : 0;
            int healthy = from.GetTroopCount(character) - wounded;
            int woundedMoved = Math.Min(wounded, Math.Max(0, count - healthy));
            from.AddToCounts(character, -count, false, -woundedMoved, 0, true, -1);
            to.AddToCounts(character, count, false, woundedMoved, 0, true, -1);
        }
    }
}
