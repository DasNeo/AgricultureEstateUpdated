using System;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.Data;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace AgricultureEstate
{
    /// <summary>Opens and closes the mod's two screens as Gauntlet layers on the current screen: Land Management (layer 1) and the estate ledger (layer 2).</summary>
    internal static class EstateScreenController
    {
        private static GauntletLayer? layer;
        private static IGauntletMovie? gauntletMovie;
        private static GauntletMovieIdentifier? gauntletMovieIdentifier;

        private static LandManagementVM? landManagementVM;
        private static GauntletLayer? layer2;
        private static IGauntletMovie? gauntletMovie2;

        private static GauntletMovieIdentifier? gauntletMovie2Identifier;

        /// <summary>The open ledger's view model, or null while the ledger is closed.</summary>
        public static EstateListVM? estateListVM;
        /// <summary>Opens Land Management for an estate, or for the current village's estate when none is given. Does nothing if it is already open.</summary>
        public static void CreateVMLayer(VillageLand? village = null)
        {
            village ??= AgricultureEstateBehavior.FindOrPreviewVillageLand(Settlement.CurrentSettlement);
            village.ApplyPlotAvailabilitySettings();
            try
            {
                if (layer != null)
                    return;
                layer = new GauntletLayer("GauntletLayer", 1000, false);
                if (landManagementVM == null)
                    landManagementVM = new LandManagementVM(village);
                landManagementVM.RefreshValues();
                gauntletMovieIdentifier = layer.LoadMovie("LandManagement", landManagementVM);
                gauntletMovie = gauntletMovieIdentifier.Movie;
                layer.InputRestrictions.SetInputRestrictions(true, (InputUsageMask)7);
                ScreenManager.TopScreen.AddLayer(layer);
                layer.IsFocusLayer = true;
                ScreenManager.TrySetFocus(layer);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(ex.ToString()));
                Console.WriteLine(ex);
            }
        }

        /// <summary>Closes Land Management, if open.</summary>
        public static void DeleteVMLayer()
        {
            ScreenBase topScreen = ScreenManager.TopScreen;
            if (layer != null)
            {
                layer.InputRestrictions.ResetInputRestrictions();
                layer.IsFocusLayer = false;
                if (gauntletMovie != null)
                    layer.ReleaseMovie(gauntletMovieIdentifier);
                topScreen.RemoveLayer(layer);
            }
            layer = null;
            gauntletMovie = null;
            landManagementVM = null;
        }

        /// <summary>Opens the estate ledger. Does nothing if it is already open.</summary>
        public static void CreateVMLayer2()
        {
            try
            {
                if (layer2 != null)
                    return;
                layer2 = new GauntletLayer("GauntletLayer", 1200, false);
                if (estateListVM == null)
                    estateListVM = new EstateListVM();
                estateListVM.RefreshValues();
                gauntletMovie2Identifier = layer2.LoadMovie("EstateList", estateListVM);
                gauntletMovie2 = gauntletMovie2Identifier.Movie;

                layer2.InputRestrictions.SetInputRestrictions(true, (InputUsageMask)7);
                ScreenManager.TopScreen.AddLayer(layer2);
                layer2.IsFocusLayer = true;
                ScreenManager.TrySetFocus(layer2);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(ex.ToString()));
                Console.WriteLine(ex);
            }
        }

        /// <summary>Closes the estate ledger, if open.</summary>
        public static void DeleteVMLayer2()
        {
            ScreenBase topScreen = ScreenManager.TopScreen;
            if (layer2 != null)
            {
                layer2.InputRestrictions.ResetInputRestrictions();
                layer2.IsFocusLayer = false;
                if (gauntletMovie2 != null)
                    layer2.ReleaseMovie(gauntletMovie2Identifier);
                topScreen.RemoveLayer(layer2);
            }
            layer2 = null;
            gauntletMovie2 = null;
            estateListVM = null;
        }

    }
}
