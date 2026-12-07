using AgricultureEstate.Domain;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// "Estate village growth" setting: adds the Land Clearance bonus and the overpopulation penalty to
    /// a village's daily hearth change. The game uses this one method both for the daily change
    /// (<c>Village.HearthChange</c>) and for its tooltip (<c>Village.HearthChangeExplanation</c>),
    /// so the value and the explanation always agree. Has no effect if another mod replaces the model.
    /// </summary>
    [HarmonyPatch(typeof(DefaultSettlementProsperityModel), nameof(DefaultSettlementProsperityModel.CalculateHearthChange))]
    class HearthChangePatch
    {
        private static readonly TextObject LandClearanceText = new TextObject("{=agricultureestate_hearth_land_clearance}Estate land clearance");
        private static readonly TextObject OverpopulationText = new TextObject("{=agricultureestate_hearth_overpopulation}Overpopulation and land scarcity");

        /// <summary>
        /// Postfix on <c>DefaultSettlementProsperityModel.CalculateHearthChange</c>. Only for villages in
        /// their normal state, and only while the setting is on.
        /// </summary>
        private static void Postfix(Village village, ref ExplainedNumber __result)
        {
            if (!EstateConfiguration.EnableVillageGrowth || village?.Settlement == null
                || village.VillageState != Village.VillageStates.Normal)
                return;

            if (AgricultureEstateBehavior.VillageLands != null
                && AgricultureEstateBehavior.VillageLands.TryGetValue(village.Settlement, out VillageLand land))
            {
                float bonus = VillageGrowth.LandClearanceBonus(land.AvaliblePlots + land.OwnedPlots, land.StartingDevelopedPlots);
                if (bonus > 0f)
                    __result.Add(bonus, LandClearanceText);
            }

            float penalty = VillageGrowth.OverpopulationPenalty(village.Hearth);
            if (penalty < 0f)
                __result.Add(penalty, OverpopulationText);
        }
    }
}
