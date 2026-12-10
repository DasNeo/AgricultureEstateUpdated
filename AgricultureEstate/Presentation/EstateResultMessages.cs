using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>Tells the local player why an estate command was refused.</summary>
    internal static class EstateResultMessages
    {
        /// <summary>Shows the message for a refused command or request; shows nothing on success.</summary>
        public static void Show(EstateRequestError error, EstateCommandResult result)
        {
            string? message = error switch
            {
                EstateRequestError.UnknownPlayer => "{=agricultureestate_coop_unknown_player}The host doesn't know your character yet. Try again in a moment",
                EstateRequestError.UnknownVillage => "{=agricultureestate_coop_unknown_village}The host doesn't know this village",
                EstateRequestError.InvalidRequest => "{=agricultureestate_coop_invalid_request}The host refused this estate change",
                EstateRequestError.PrisonersChanged => "{=agricultureestate_coop_prisoners_changed}The prisoners changed while you were editing. Reopen the prisoner screen and try again.",
                EstateRequestError.PartyPrisonerCapacityExceeded => "{=agricultureestate_coop_party_prisoner_capacity}Your party has no room for all the prisoners you selected.",
                EstateRequestError.EstatePrisonerCapacityExceeded => "{=agricultureestate_coop_estate_prisoner_capacity}The estate has no room for all the prisoners you selected.",
                EstateRequestError.PriceChanged => "{=agricultureestate_coop_price_changed}The estate price changed. Check the current price and try again.",
                EstateRequestError.StockpileChanged => "{=agricultureestate_coop_stockpile_changed}The selected goods are no longer available. Reopen the stockpile and try again.",
                _ => result switch
                {
                    EstateCommandResult.NotEnoughGold => "{=agricultureestate_not_enough_gold}Not enough gold",
                    EstateCommandResult.PrisonerCapacityExceeded => "{=agricultureestate_slave_capacity_exceed_when_land_sold}Selling land will cause slaves to exceed capacity. Remove slaves before selling",
                    EstateCommandResult.LandReservedForClearance => "{=agricultureestate_tried_selling_clearing_land}All owned land is being cleared.\nCancel land clearance project before selling",
                    EstateCommandResult.NotEnoughUndevelopedPlots => "{=agricultureestate_not_enough_undev_plots}Not enough owned undeveloped plots",
                    EstateCommandResult.MaximumPatrolLevel => "{=agricultureestate_max_patrol_upgrade}Can only be upgraded a max of 8 times",
                    EstateCommandResult.QueueFull => "{=agricultureestate_project_queue_limit}Project queue limit {QUEUE_LIMIT}\nIncrease steward skill to increase project queue limit",
                    EstateCommandResult.NoAvailablePlots => "{=agricultureestate_no_available_plots}There are no plots left to buy in this village",
                    EstateCommandResult.NoOwnedPlots => "{=agricultureestate_no_owned_plots}You do not own any plots of this kind to sell",
                    EstateCommandResult.InvalidProject => "{=agricultureestate_invalid_project}Unknown project",
                    _ => null
                }
            };
            if (message == null)
                return;
            InformationManager.DisplayMessage(new InformationMessage(new TextObject(message)
                .SetTextVariable("QUEUE_LIMIT", EstateManagement.QueueLimit(Hero.MainHero.GetSkillValue(DefaultSkills.Steward))).ToString()));
        }
    }
}
