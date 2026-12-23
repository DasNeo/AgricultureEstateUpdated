using System;
using System.Linq;
using System.Runtime.CompilerServices;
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
        // Created on first use: Harmony may not be loadable yet when the game creates this object.
        private Harmony? _harmony;
        private Harmony harmony => _harmony ??= new Harmony("AgricultureEstate");
        private bool _patched;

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

        /// <summary>
        /// Connects to MCM if it is loaded and applies the patches. On Coop's dedicated server Harmony isn't
        /// available yet: Coop's server module loads last and only then lets other mods find its copy. The
        /// patches then wait for <see cref="OnBeforeInitialModuleScreenSetAsRoot"/>.
        /// </summary>
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            McmIntegration.Load();
            if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "0Harmony"))
                ApplyPatches();
        }

        /// <summary>Applies the patches if Harmony wasn't loaded in <see cref="OnSubModuleLoad"/>. Every mod has loaded by now.</summary>
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (!_patched)
                ApplyPatches();
        }

        /// <summary>
        /// Applies every <c>[HarmonyPatch]</c> class in this assembly. Not inlined, so that the callers run
        /// without Harmony.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void ApplyPatches()
        {
            harmony.PatchAll(typeof(SubModule).Assembly);
            _patched = true;
            TaleWorlds.Library.Debug.Print("[AgricultureEstate] Harmony patches applied.");
        }
    }
}
