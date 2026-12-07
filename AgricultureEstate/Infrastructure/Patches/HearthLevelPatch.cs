using AgricultureEstate.Domain;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Settlements;

namespace AgricultureEstate
{
    /// <summary>
    /// "Estate village growth" setting: villages of 1000+ hearths get levels above vanilla's 2,
    /// which raises their production and the food they give their town. Affects every village.
    /// </summary>
    [HarmonyPatch(typeof(Village), nameof(Village.GetHearthLevel))]
    class HearthLevelPatch
    {
        /// <summary>
        /// Prefix on <c>Village.GetHearthLevel</c>: returns the extended level and skips the game's
        /// method for 1000+ hearths; otherwise lets the game decide.
        /// </summary>
        private static bool Prefix(Village __instance, ref int __result)
        {
            if (!EstateConfiguration.EnableVillageGrowth)
                return true;
            int? level = VillageGrowth.ExtendedHearthLevel(__instance.Hearth);
            if (level == null)
                return true;
            __result = level.Value;
            return false;
        }
    }
}
