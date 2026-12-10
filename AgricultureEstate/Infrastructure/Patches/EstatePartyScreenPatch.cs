using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;

namespace AgricultureEstate
{
    [HarmonyPatch(typeof(PartyScreenLogic))]
    internal static class EstatePartyScreenPatch
    {
        private sealed class Commit
        {
            public readonly Func<TroopRoster, bool> Submit;
            public bool Submitted;

            public Commit(Func<TroopRoster, bool> submit) => Submit = submit;
        }

        private static readonly ConditionalWeakTable<PartyScreenLogic, Commit> EstateScreens =
            new ConditionalWeakTable<PartyScreenLogic, Commit>();

        internal static void Register(PartyScreenLogic screen, Func<TroopRoster, bool> submit) =>
            EstateScreens.Add(screen, new Commit(submit));

        // A successful Done lets the game close the screen. Skip Coop's ordinary Done prefix so it
        // cannot also send a party-roster delta for this estate transfer.
        [HarmonyPatch(nameof(PartyScreenLogic.DoneLogic))]
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        internal static bool DonePrefix(PartyScreenLogic __instance, ref bool __result)
        {
            if (!EstateScreens.TryGetValue(__instance, out Commit commit))
                return true;

            if (!commit.Submitted)
                commit.Submitted = commit.Submit(__instance.PrisonerRosters[(int)PartyScreenLogic.PartyRosterSide.Left]);
            __result = commit.Submitted;
            return false;
        }

        [HarmonyPatch(nameof(PartyScreenLogic.ValidateCommand))]
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        internal static bool ValidatePrefix(PartyScreenLogic __instance, PartyScreenLogic.PartyCommand command, ref bool __result)
        {
            if (!EstateScreens.TryGetValue(__instance, out _) ||
                command.Code is not (PartyScreenLogic.PartyCommandCode.RecruitTroop or PartyScreenLogic.PartyCommandCode.ExecuteTroop))
                return true;

            __result = false;
            return false;
        }
    }
}
