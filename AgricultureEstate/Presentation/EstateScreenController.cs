using System;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.Data;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Opens and closes the mod's two screens as Gauntlet layers on the current screen: Land Management
    /// and the estate ledger. Each layer is removed from the screen it was added to, and its view model
    /// is finalized when it closes.
    /// </summary>
    internal static class EstateScreenController
    {
        /// <summary>One open screen: its layer, the screen it sits on, its movie and view model.</summary>
        private sealed class OpenLayer
        {
            public GauntletLayer Layer = null!;
            public ScreenBase Screen = null!;
            public GauntletMovieIdentifier Movie = null!;
            public ViewModel ViewModel = null!;
        }

        private static OpenLayer? _landManagement;
        private static OpenLayer? _ledger;

        /// <summary>The open ledger's view model, or null while the ledger is closed.</summary>
        public static EstateListVM? estateListVM => _ledger?.ViewModel as EstateListVM;

        /// <summary>
        /// Opens Land Management for an estate, or for the current village's estate when none is given. Does
        /// nothing if it is already open, or for a Coop guest without a player ID.
        /// </summary>
        public static void CreateVMLayer(OwnerEstate? village = null)
        {
            string? ownerId = AgricultureEstateBehavior.LocalOwnerId;
            if (_landManagement != null || ownerId == null)
                return;
            try
            {
                village ??= AgricultureEstateBehavior.FindOrPreviewEstate(Settlement.CurrentSettlement, ownerId);
                // A guest's plots for sale come from the host, whose settings count.
                if (!CoopIntegration.IsGuest)
                {
                    var previous = village.Shared.SharedState();
                    village.Shared.ApplyPlotAvailabilitySettings();
                    if (village.Shared.SharedState() != previous && village.Village?.Settlement is Settlement changed)
                        EstateNetwork.SendVillageChanges(new[] { changed });
                }
                var viewModel = new LandManagementVM(village);
                _landManagement = Open("LandManagement", viewModel, 1000);
                if (CoopIntegration.IsGuest)
                    viewModel.StartGuestSync();
            }
            catch (Exception ex)
            {
                EstateLog.Error("Opening Land Management failed.", ex);
            }
        }

        /// <summary>Closes Land Management, if open.</summary>
        public static void DeleteVMLayer()
        {
            Close(_landManagement);
            _landManagement = null;
        }

        /// <summary>
        /// Opens the estate ledger. A Coop guest's open ledger refreshes whenever the host sends estates.
        /// </summary>
        public static void CreateVMLayer2()
        {
            if (_ledger != null)
                return;
            try
            {
                var viewModel = new EstateListVM();
                _ledger = Open("EstateList", viewModel, 1200);
                if (CoopIntegration.IsGuest)
                    viewModel.StartGuestSync();
            }
            catch (Exception ex)
            {
                EstateLog.Error("Opening the estate ledger failed.", ex);
            }
        }

        /// <summary>Closes the estate ledger, if open.</summary>
        public static void DeleteVMLayer2()
        {
            Close(_ledger);
            _ledger = null;
        }

        /// <summary>Loads <paramref name="movie"/> into a new focused layer on the top screen.</summary>
        private static OpenLayer Open(string movie, ViewModel viewModel, int order)
        {
            var layer = new GauntletLayer("GauntletLayer", order, false);
            viewModel.RefreshValues();
            GauntletMovieIdentifier identifier = layer.LoadMovie(movie, viewModel);
            layer.InputRestrictions.SetInputRestrictions(true, (InputUsageMask)7);
            ScreenBase screen = ScreenManager.TopScreen;
            screen.AddLayer(layer);
            layer.IsFocusLayer = true;
            ScreenManager.TrySetFocus(layer);
            return new OpenLayer { Layer = layer, Screen = screen, Movie = identifier, ViewModel = viewModel };
        }

        /// <summary>Removes the layer from the screen it was added to and finalizes its view model.</summary>
        private static void Close(OpenLayer? open)
        {
            if (open == null)
                return;
            open.Layer.InputRestrictions.ResetInputRestrictions();
            open.Layer.IsFocusLayer = false;
            ScreenManager.TryLoseFocus(open.Layer);
            open.Layer.ReleaseMovie(open.Movie);
            open.Screen.RemoveLayer(open.Layer);
            open.ViewModel.OnFinalize();
        }
    }
}
