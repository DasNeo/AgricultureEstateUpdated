using HarmonyLib;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.CampaignSystem.GameComponents;
using System.Linq;

namespace AgricultureEstate
{
    /// <summary>
    /// The mod's entry point, named in <c>SubModule.xml</c> (do not rename or move it).
    /// Applies the Harmony patches and adds the estate campaign behavior to every campaign.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private static readonly List<Action> ActionsToExecuteNextTick = new List<Action>();
        public static int PlotBuyPrice => EstateConfiguration.PlotBuyPrice;
        public static int PlotSellPrice => EstateConfiguration.PlotSellPrice;
        public static int UndevelopedPlotBuyPrice => EstateConfiguration.UndevelopedPlotBuyPrice;
        public static int UndevelopedPlotSellPrice => EstateConfiguration.UndevelopedPlotSellPrice;
        public static int ProjectCost => EstateConfiguration.ProjectCost;
        public static float LandRentScale => EstateConfiguration.LandRentScale;
        public static float SlaveProductionScale => EstateConfiguration.SlaveProductionScale;
        private Harmony harmony = new Harmony("AgricultureEstate");

        protected override void OnBeforeInitialModuleScreenSetAsRoot() => base.OnBeforeInitialModuleScreenSetAsRoot();

        /// <summary>Adds <see cref="AgricultureEstateBehavior"/> when a campaign starts or loads.</summary>
        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            if (!(game.GameType is Campaign))
                return;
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
            harmony.PatchAll();
        }

        /// <summary>Runs <paramref name="action"/> once on the next application tick. Currently unused.</summary>
        public static void ExecuteActionOnNextTick(Action action)
        {
            if (action == null)
                return;
            ActionsToExecuteNextTick.Add(action);
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            foreach (Action action in ActionsToExecuteNextTick)
                action();
            ActionsToExecuteNextTick.Clear();
        }
    }
}