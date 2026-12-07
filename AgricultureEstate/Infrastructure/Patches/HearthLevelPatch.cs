using AgricultureEstate.Domain;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Settlements;

namespace AgricultureEstate
{
    // Optional "Estate village growth" setting: villages of 1000+ hearths get levels above vanilla's 2,
    // which raises their production and the food they give their town. Affects every village.
    [HarmonyPatch(typeof(Village), nameof(Village.GetHearthLevel))]
    class HearthLevelPatch
    {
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
