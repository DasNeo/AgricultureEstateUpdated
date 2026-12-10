using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using Xunit;

namespace TaleWorlds.CampaignSystem.Party
{
    internal sealed class PartyScreenLogic
    {
        public enum PartyRosterSide { Left, Right }
        public enum PartyCommandCode { TransferTroop, RecruitTroop, ExecuteTroop }
        public struct PartyCommand { public PartyCommandCode Code; }

        public TroopRoster[] PrisonerRosters { get; } = new[] { new TroopRoster(), new TroopRoster() };
        public int CoopCommits { get; set; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool DoneLogic(bool isForced) => throw new InvalidOperationException("The patches should handle this commit.");

        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool ValidateCommand(PartyCommand command) => true;
    }
}

namespace AgricultureEstate.Tests
{
    public class CoopPartyScreenTests
    {
        [Fact]
        public void EstateDoneRunsOnlyTheEstateCommitAndOrdinaryScreensStillRunCoop()
        {
            var estateHarmony = new Harmony("AgricultureEstate.Tests.EstatePartyScreen");
            var coopHarmony = new Harmony("AgricultureEstate.Tests.CoopPartyScreen");
            MethodInfo target = AccessTools.Method(typeof(PartyScreenLogic), nameof(PartyScreenLogic.DoneLogic));
            MethodInfo validate = AccessTools.Method(typeof(PartyScreenLogic), nameof(PartyScreenLogic.ValidateCommand));
            coopHarmony.Patch(target, prefix: new HarmonyMethod(AccessTools.Method(typeof(CoopPartyScreenTests), nameof(CoopPrefix))));
            try
            {
                estateHarmony.CreateClassProcessor(typeof(EstatePartyScreenPatch)).Patch();
                var estateScreen = new PartyScreenLogic();
                int submissions = 0;
                EstatePartyScreenPatch.Register(estateScreen, roster =>
                {
                    Assert.Same(estateScreen.PrisonerRosters[0], roster);
                    return ++submissions > 1;
                });

                Assert.False(estateScreen.DoneLogic(false));
                Assert.True(estateScreen.DoneLogic(false));
                Assert.True(estateScreen.DoneLogic(false));
                Assert.Equal(2, submissions);
                Assert.Equal(0, estateScreen.CoopCommits);
                var recruit = new PartyScreenLogic.PartyCommand { Code = PartyScreenLogic.PartyCommandCode.RecruitTroop };
                var transfer = new PartyScreenLogic.PartyCommand { Code = PartyScreenLogic.PartyCommandCode.TransferTroop };
                Assert.False(estateScreen.ValidateCommand(recruit));
                Assert.True(estateScreen.ValidateCommand(transfer));

                var ordinaryScreen = new PartyScreenLogic();
                Assert.True(ordinaryScreen.DoneLogic(false));
                Assert.Equal(1, ordinaryScreen.CoopCommits);
                Assert.True(ordinaryScreen.ValidateCommand(recruit));
            }
            finally
            {
                estateHarmony.Unpatch(target, HarmonyPatchType.Prefix, estateHarmony.Id);
                estateHarmony.Unpatch(validate, HarmonyPatchType.Prefix, estateHarmony.Id);
                coopHarmony.Unpatch(target, HarmonyPatchType.Prefix, coopHarmony.Id);
            }

        }

        private static bool CoopPrefix(PartyScreenLogic __instance, ref bool __result)
        {
            __instance.CoopCommits++;
            __result = true;
            return false;
        }
    }
}
