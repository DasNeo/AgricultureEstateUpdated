using AgricultureEstate.Domain;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    // Optional "Estate village growth" setting. The game uses this one method both for the
    // daily hearth change (Village.HearthChange) and for its tooltip (HearthChangeExplanation),
    // so the value and the explanation always agree.
    [HarmonyPatch(typeof(DefaultSettlementProsperityModel), nameof(DefaultSettlementProsperityModel.CalculateHearthChange))]
    class HearthChangePatch
    {
        private static readonly TextObject LandClearanceText = new TextObject("{=agricultureestate_hearth_land_clearance}Estate land clearance");
        private static readonly TextObject OverpopulationText = new TextObject("{=agricultureestate_hearth_overpopulation}Overpopulation and land scarcity");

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
