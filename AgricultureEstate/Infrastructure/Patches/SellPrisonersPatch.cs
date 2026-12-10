using AgricultureEstate.l18n;
using HarmonyLib;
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
    /// Lets estates with "Buy Slaves" on buy eligible prisoners when a lord sells all prisoners at the
    /// estate village's bound town or castle, before the game's own sale runs.
    /// </summary>
    [HarmonyPatch(typeof(SellPrisonersAction), "ApplyForAllPrisoners")]
    class SellPrisonersPatch
    {
        /// <summary>Prefix on <c>SellPrisonersAction.ApplyForAllPrisoners</c>.</summary>
        private static void Prefix(PartyBase sellerParty)
        {
            if (CanBuyFrom(sellerParty))
                BuyFromSale(sellerParty, sellerParty.PrisonRoster.CloneRosterData());
        }

        /// <summary>
        /// Returns whether estates may buy from this sale: the seller is a lord's party other than the
        /// player's, standing in a town or castle.
        /// </summary>
        internal static bool CanBuyFrom(PartyBase? sellerParty)
        {
            var party = sellerParty?.MobileParty;
            var settlement = party?.CurrentSettlement;
            return party != null && party != MobileParty.MainParty && sellerParty!.LeaderHero != null
                && settlement != null && (settlement.IsTown || settlement.IsCastle);
        }

        /// <summary>
        /// For each estate around the sale's town or castle, buys offered prisoners at their ransom value
        /// until the estate is full or the player runs out of gold. Bought prisoners are removed from both
        /// rosters so the game's own sale does not sell or pay for them again. Manhunter makes it 20% cheaper.
        /// </summary>
        /// <param name="sellerParty">The selling lord's party.</param>
        /// <param name="offeredPrisoners">Prisoners in this sale; reduced in place as estates buy them.</param>
        internal static void BuyFromSale(PartyBase sellerParty, TroopRoster offeredPrisoners)
        {
            var currentSettlement = sellerParty.MobileParty.CurrentSettlement;
            var sellerPrisoners = sellerParty.PrisonRoster;
            foreach (Village boundVillage in currentSettlement.BoundVillages)
            {
                if (!AgricultureEstateBehavior.TryGetEstate(boundVillage.Settlement, AgricultureEstateBehavior.LocalOwnerId, out OwnerEstate land) || !land.BuySlaves)
                    continue;

                // Removes bought prisoners from both rosters: the native sale must not sell or pay for them again.
                (int bought, int cost) = EstatePrisonerTransfer.BuyForEstate(land, sellerPrisoners, offeredPrisoners, sellerParty.LeaderHero);
                if (bought == 0)
                    continue;

                InformationManager.DisplayMessage(new InformationMessage(
                    Localization.SetTextVariables("{=agricultureestate_boughtslaves}Your estate in {SETTLEMENT_NAME} bought a load of {SLAVE_BOUGHT_AMOUNT} slaves from {SELLER_LORD_NAME} in the markets of {SELLER_SETTLEMENT_NAME} at a cost of {PRICE}{GOLD_ICON} gold",
                    new KeyValuePair<string, string?>("SETTLEMENT_NAME", boundVillage.Name.ToString()),
                    new KeyValuePair<string, string?>("SLAVE_BOUGHT_AMOUNT", bought.ToString()),
                    new KeyValuePair<string, string?>("SELLER_LORD_NAME", sellerParty.LeaderHero.Name.ToString()),
                    new KeyValuePair<string, string?>("SELLER_SETTLEMENT_NAME", currentSettlement.Name.ToString()),
                    new KeyValuePair<string, string?>("PRICE", cost.ToString()),
                    new KeyValuePair<string, string?>("GOLD_ICON", null)).ToString()));
            }
        }
    }

    /// <summary>
    /// Same as <see cref="SellPrisonersPatch"/> for sales of selected prisoners only.
    /// </summary>
    [HarmonyPatch(typeof(SellPrisonersAction), "ApplyForSelectedPrisoners")]
    class SellSelectedPrisonersPatch
    {
        /// <summary>
        /// Prefix on <c>SellPrisonersAction.ApplyForSelectedPrisoners</c>. Works on a copy of the sale
        /// roster, so prisoners the estates buy are taken out of the sale.
        /// </summary>
        private static void Prefix(PartyBase sellerParty, ref TroopRoster prisoners)
        {
            if (!SellPrisonersPatch.CanBuyFrom(sellerParty) || prisoners == null)
                return;

            // Keep the sale roster independent even if a caller passes the seller's live roster.
            prisoners = prisoners.CloneRosterData();
            SellPrisonersPatch.BuyFromSale(sellerParty, prisoners);
        }
    }
}
