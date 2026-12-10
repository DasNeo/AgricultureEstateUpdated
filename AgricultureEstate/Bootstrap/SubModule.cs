using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace AgricultureEstate
{
    /// <summary>
    /// The mod's entry point, named in <c>SubModule.xml</c> (do not rename or move it).
    /// Applies the Harmony patches and adds the estate campaign behavior to every campaign.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private readonly Harmony harmony = new Harmony("AgricultureEstate");

        /// <summary>
        /// Reads the Bannerlord Coop role and connects to Coop if it is loaded (<see cref="CoopIntegration"/>),
        /// then adds <see cref="AgricultureEstateBehavior"/> when a campaign starts or loads. On a Coop
        /// guest the behavior only shows the estates the host sends.
        /// </summary>
        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            if (!(game.GameType is Campaign))
                return;
            // Drop estates left from an earlier game this session; loading or the host fills them again.
            AgricultureEstateBehavior.Estates.Clear();
            EstateNetwork.Reset();
            CoopIntegration.OnGameStart();
            ((CampaignGameStarter)gameStarterObject).AddBehavior(new AgricultureEstateBehavior());
        }

        /// <summary>
        /// Applies the clan income postfix (<see cref="ClanFiancePatch"/>) by hand, removing any copy
        /// from an earlier game this session first so it is never applied twice.
        /// </summary>
        public override void OnAfterGameInitializationFinished(Game game, object starterObject)
        {
            harmony.Unpatch(AccessTools.Method(typeof(DefaultClanFinanceModel), "CalculateClanIncomeInternal"),
                    HarmonyPatchType.Postfix, "AgricultureEstate"); // Unpatch as otherwise we add multiple postfixes

            base.OnAfterGameInitializationFinished(game, starterObject);
            harmony.Patch(AccessTools.Method(typeof(DefaultClanFinanceModel), "CalculateClanIncomeInternal"),
                postfix: new HarmonyMethod(typeof(ClanFiancePatch), "Postfix"));
        }

        /// <summary>Applies every <c>[HarmonyPatch]</c> class in this assembly.</summary>
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            harmony.PatchAll(typeof(SubModule).Assembly);
        }
    }
}
