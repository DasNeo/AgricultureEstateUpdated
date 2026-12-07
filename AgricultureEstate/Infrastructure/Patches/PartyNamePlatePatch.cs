using HarmonyLib;
using SandBox.ViewModelCollection.Nameplate;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Marks villages where the player owns land with a second production icon on the map nameplate,
    /// and removes it again once the land is gone.
    /// </summary>
    [HarmonyPatch(typeof(SettlementNameplateVM), "RefreshBindValues")]
    class PartyNamePlatePatch
    {
        /// <summary>Postfix on <c>SettlementNameplateVM.RefreshBindValues</c>: adds or removes the estate icon.</summary>
        private static void Postfix(SettlementNameplateVM __instance)
        {
            if (!__instance.Settlement.IsVillage)
                return;
            if (!HasTwo(__instance.SettlementEvents.EventsList) && OwnsLand(__instance.Settlement))
            {
                string stringId = __instance.Settlement.Village.VillageType.PrimaryProduction.StringId;
                string str = stringId.Contains("camel") ? "camel" : (stringId.Contains("horse") || stringId.Contains("mule") ? "horse" : stringId);
                __instance.SettlementEvents.EventsList.Add(new SettlementNameplateEventItemVM(str));
            }
            else
            {
                if (!HasTwo(__instance.SettlementEvents.EventsList) || OwnsLand(__instance.Settlement))
                    return;
                SettlementNameplateEventItemVM nameplateEventItemVm = __instance.SettlementEvents.EventsList.FirstOrDefault<SettlementNameplateEventItemVM>(e => e.EventType == SettlementNameplateEventItemVM.SettlementEventType.Production);
                __instance.SettlementEvents.EventsList.Remove(nameplateEventItemVm);
            }
        }

        /// <summary>Returns whether the player owns any plot, developed or not, in the village.</summary>
        private static bool OwnsLand(Settlement settlement)
        {
            if (AgricultureEstateBehavior.VillageLands == null)
            {
                AgricultureEstateBehavior.VillageLands = new Dictionary<Settlement, VillageLand>();
                return false;
            }
            VillageLand villageLand;
            return AgricultureEstateBehavior.VillageLands.TryGetValue(settlement, out villageLand) && (villageLand.OwnedPlots > 0 || villageLand.OwnedUndevelopedPlots > 0);
        }

        /// <summary>Returns whether the nameplate already shows two or more production icons.</summary>
        private static bool HasTwo(
          MBBindingList<SettlementNameplateEventItemVM> eventsList)
        {
            int num = 0;
            foreach (SettlementNameplateEventItemVM events in (Collection<SettlementNameplateEventItemVM>)eventsList)
            {
                if (events.EventType == SettlementNameplateEventItemVM.SettlementEventType.Production)
                    ++num;
            }
            return num >= 2;
        }
    }
}
