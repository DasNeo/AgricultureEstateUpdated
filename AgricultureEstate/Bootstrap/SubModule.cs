using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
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
        private MethodBase? clanIncomePatched;

        /// <summary>Adds <see cref="AgricultureEstateBehavior"/> when a campaign starts or loads.</summary>
        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            if (!(game.GameType is Campaign))
                return;
            ((CampaignGameStarter)gameStarterObject).AddBehavior(new AgricultureEstateBehavior());
        }

        /// <summary>
        /// Applies the clan income postfix (<see cref="ClanFiancePatch"/>) by hand, removing any copy
        /// from an earlier game this session first so it is never applied twice. The target is
        /// Bannerlord Coop's income method when Coop is loaded (<see cref="ClanIncomePatchTarget"/>).
        /// </summary>
        public override void OnAfterGameInitializationFinished(Game game, object starterObject)
        {
            base.OnAfterGameInitializationFinished(game, starterObject);

            // Unpatch as otherwise we add multiple postfixes
            if (clanIncomePatched != null)
                harmony.Unpatch(clanIncomePatched, HarmonyPatchType.Postfix, "AgricultureEstate");

            clanIncomePatched = ClanIncomePatchTarget.Resolve();
            if (clanIncomePatched != null)
                harmony.Patch(clanIncomePatched, postfix: new HarmonyMethod(typeof(ClanFiancePatch), "Postfix"));
        }

        /// <summary>Applies every <c>[HarmonyPatch]</c> class in this assembly.</summary>
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            harmony.PatchAll();
        }
    }
}
