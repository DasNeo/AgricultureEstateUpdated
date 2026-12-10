using AgricultureEstate.l18n;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Moves prisoners from parties into estates: free hand-offs by the player's clan and purchases
    /// from other lords. Shared by the village-entry hand-off and the prisoner-sale patches.
    /// Linked into the unit tests with game doubles, so keep its game calls simple.
    /// </summary>
    internal static class EstatePrisonerTransfer
    {
        /// <summary>
        /// Returns whether a prisoner may work an estate: non-heroes that are bandits, or any non-hero
        /// with "Allow all prisoners as slaves" or the player's Steward Forced Labor perk. Used by every
        /// way prisoners reach an estate: the party screen, Shift-click, hand-offs and purchases.
        /// </summary>
        internal static bool CanWorkEstate(CharacterObject character) =>
            !character.IsHero && (character.Occupation == Occupation.Bandit || AllowsNonBandits());

        /// <summary>Returns whether non-bandit prisoners may work estates: the setting or the Forced Labor perk.</summary>
        internal static bool AllowsNonBandits() =>
            EstateConfiguration.AllowAllPrisonersAsSlaves || Hero.MainHero.GetPerkValue(DefaultPerks.Steward.ForcedLabor);

        /// <summary>Returns how many more prisoners the estate can hold: 10 per owned plot.</summary>
        internal static int FreeCapacity(OwnerEstate land) =>
            Math.Max(0, land.OwnedPlots * 10 - land.Prisoners.TotalManCount);

        /// <summary>
        /// Moves eligible prisoners one at a time from <paramref name="source"/> into the estate until it
        /// is full, none are left, or <paramref name="accept"/> refuses one.
        /// </summary>
        /// <param name="land">The receiving estate.</param>
        /// <param name="source">The party roster prisoners leave.</param>
        /// <param name="offered">Limits the move to these prisoners and is reduced too; null offers all of <paramref name="source"/>. Must not be <paramref name="source"/> itself.</param>
        /// <param name="accept">Called before each move; returning false stops. Null accepts all.</param>
        /// <returns>The number of prisoners moved.</returns>
        internal static int MoveToEstate(OwnerEstate land, TroopRoster source, TroopRoster? offered = null, Func<CharacterObject, bool>? accept = null)
        {
            int moved = 0;
            for (int capacity = FreeCapacity(land); capacity > 0; --capacity)
            {
                CharacterObject? prisoner = FindEligible(offered ?? source, source);
                if (prisoner == null || (accept != null && !accept(prisoner)))
                    break;
                source.AddToCounts(prisoner, -1, false, 0, 0, true, -1);
                offered?.AddToCounts(prisoner, -1, false, 0, 0, true, -1);
                land.Prisoners.AddToCounts(prisoner, 1, false, 0, 0, true, -1);
                ++moved;
            }
            return moved;
        }

        /// <summary>
        /// Buys eligible prisoners from <paramref name="seller"/> at their ransom value while the player
        /// can pay, then pays the seller. Manhunter makes the total 20% cheaper.
        /// </summary>
        /// <returns>The number bought and the gold paid.</returns>
        internal static (int Bought, int Cost) BuyForEstate(OwnerEstate land, TroopRoster source, TroopRoster? offered, Hero seller)
        {
            int cost = 0;
            int bought = MoveToEstate(land, source, offered, prisoner =>
            {
                int nextCost = cost + Campaign.Current.Models.RansomValueCalculationModel.PrisonerRansomValue(prisoner, seller);
                if (nextCost > Hero.MainHero.Gold)
                    return false;
                cost = nextCost;
                return true;
            });
            if (bought == 0)
                return (0, 0);
            if (Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.Manhunter))
                cost = (int)(0.8 * cost);
            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, seller, cost, false);
            return (bought, cost);
        }

        /// <summary>
        /// When a lord's party enters a village with an estate: lords of the player's clan drop off
        /// eligible prisoners for free; other lords sell them if the estate's "Buy Slaves" is on.
        /// The player's own party is skipped; it uses the Land Management screen.
        /// </summary>
        internal static void OnPartyEnteredVillage(MobileParty? party, Settlement settlement, Hero? hero)
        {
            if (party == null || hero == null || hero == Hero.MainHero
                || !AgricultureEstateBehavior.TryGetEstate(settlement, AgricultureEstateBehavior.LocalOwnerId, out OwnerEstate land))
                return;

            if (party.ActualClan == Hero.MainHero.Clan)
            {
                int moved = MoveToEstate(land, party.PrisonRoster);
                if (moved > 0)
                    InformationManager.DisplayMessage(new InformationMessage(
                        Localization.SetTextVariables("{=agricultureestate_lord_brought_prisoners}{LORD_NAME} transferred {PRISONER_COUNT} prisoners to your estate in {SETTLEMENT_NAME}",
                        new KeyValuePair<string, string?>("LORD_NAME", hero.Name.ToString()),
                        new KeyValuePair<string, string?>("PRISONER_COUNT", moved.ToString()),
                        new KeyValuePair<string, string?>("SETTLEMENT_NAME", settlement.Name.ToString())).ToString()));
            }
            else if (land.BuySlaves)
            {
                (int bought, int cost) = BuyForEstate(land, party.PrisonRoster, null, hero);
                if (bought > 0)
                    InformationManager.DisplayMessage(new InformationMessage(
                        Localization.SetTextVariables("{=agricultureestate_lord_sold_prisoners}{LORD_NAME} sold {PRISONER_COUNT} prisoners to your estate in {SETTLEMENT_NAME} for {SELL_PRICE}{GOLD_ICON} gold",
                        new KeyValuePair<string, string?>("LORD_NAME", hero.Name.ToString()),
                        new KeyValuePair<string, string?>("PRISONER_COUNT", bought.ToString()),
                        new KeyValuePair<string, string?>("SETTLEMENT_NAME", settlement.Name.ToString()),
                        new KeyValuePair<string, string?>("SELL_PRICE", cost.ToString()),
                        new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString()));
            }
        }

        /// <summary>
        /// Returns the first offered prisoner that may work an estate and that <paramref name="source"/>
        /// still holds, or null.
        /// </summary>
        private static CharacterObject? FindEligible(TroopRoster offered, TroopRoster source)
        {
            foreach (TroopRosterElement entry in offered.GetTroopRoster())
            {
                if (entry.Number > 0 && CanWorkEstate(entry.Character) && source.GetTroopCount(entry.Character) > 0)
                    return entry.Character;
            }
            return null;
        }
    }
}
