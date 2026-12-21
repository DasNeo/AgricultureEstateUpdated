using System;
using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Estates in a Bannerlord Coop session. The host owns every estate and runs every change; a guest
    /// sends requests and shows the copies of its own estates the host sends back.
    /// </summary>
    /// <remarks>
    /// <para>Host: a guest's request is decoded, attributed to the guest by the connection it came from
    /// (Coop's controller ID, never a value in the request), run by <see cref="EstateActions"/> with the
    /// guest's hero, and answered with an <see cref="EstateUpdate"/> listing all their estates. Guests
    /// connected at the daily tick get an update too, and simulation news is sent as it happens.</para>
    /// <para>Guest: an update replaces its copies in <see cref="AgricultureEstateBehavior.Estates"/>,
    /// shows the result and news, and raises <see cref="GuestEstatesChanged"/> so open screens refresh.</para>
    /// Without Coop nothing here is called.
    /// </remarks>
    internal static class EstateNetwork
    {
        /// <summary>Receives Coop messages; kept here so Coop's weak subscriptions stay alive.</summary>
        internal static readonly ICoopMessageReceiver Receiver = new MessageReceiver();

        private static readonly EstateVillageWatches VillageWatches = new EstateVillageWatches();

        internal static EstatePrices? HostPrices { get; private set; }
        internal static bool HostHasContractors { get; private set; }

        private static readonly HostAnswerWatch HostAnswers = new HostAnswerWatch();
        private static bool _silenceLogged;

        /// <summary>
        /// On a guest: true when the host never answered a request in time, which usually means the host runs
        /// an AgricultureEstate build without Coop support or without AgricultureEstate.Coop.dll.
        /// </summary>
        internal static bool HostSeemsSilent
        {
            get
            {
                if (!HostAnswers.IsHostSilent(DateTime.UtcNow))
                    return false;
                if (!_silenceLogged)
                {
                    _silenceLogged = true;
                    Debug.Print($"[AgricultureEstate] The Coop host has not answered estate requests for {HostAnswerWatch.Timeout.TotalSeconds:0} seconds. Check that the host runs the same AgricultureEstate version, including AgricultureEstate.Coop.dll.");
                }
                return true;
            }
        }

        internal static void Reset()
        {
            VillageWatches.Clear();
            HostPrices = null;
            HostHasContractors = false;
            HostAnswers.Reset();
            _silenceLogged = false;
        }

        /// <summary>On a guest: raised after the host's update replaced the guest's estates.</summary>
        public static event Action? GuestEstatesChanged;

        /// <summary>On a guest: sends a request to the host. Does nothing without a Coop adapter.</summary>
        public static bool Request(EstateRequest request)
        {
            ICoopBridge? bridge = CoopIntegration.Bridge;
            if (bridge == null || !CoopIntegration.IsGuest)
                return false;
            try
            {
                if (!bridge.SendToHost(EstateMessageCodec.Encode(request)))
                    return false;
                HostAnswers.RequestSent(DateTime.UtcNow);
                return true;
            }
            catch (Exception ex)
            {
                EstateLog.Error($"Sending an estate request to the Coop host failed. Request: {request.Kind} {request.SettlementId}", ex);
                return false;
            }
        }

        /// <summary>On the host: sends a guest owner a message along with their estates.</summary>
        public static void SendNotice(string ownerId, EstateNotice notice) =>
            SendUpdate(ownerId, new EstateUpdate { Notices = { notice } }, null);

        /// <summary>On the host: sends every connected guest their estates (daily, after the simulation).</summary>
        public static void SendToConnectedGuests()
        {
            ICoopBridge? bridge = CoopIntegration.Bridge;
            if (bridge == null || CoopIntegration.IsGuest)
                return;
            foreach (string controllerId in bridge.ConnectedGuests)
            {
                if (IsGuestOwnerId(controllerId))
                    SendUpdate(controllerId, new EstateUpdate(), null);
            }
        }

        /// <summary>Updates owners and guests with the changed village open.</summary>
        internal static void SendVillageChanges(IReadOnlyCollection<Settlement> changed, string? exceptGuest = null)
        {
            ICoopBridge? bridge = CoopIntegration.Bridge;
            if (bridge == null || CoopIntegration.IsGuest || changed.Count == 0)
                return;

            var ids = new HashSet<string>(changed.Select(settlement => settlement.StringId), StringComparer.Ordinal);
            foreach (string guest in VillageWatches.Recipients(bridge.ConnectedGuests, ids,
                guest => changed.Any(settlement => AgricultureEstateBehavior.TryGetEstate(settlement, guest, out _))))
            {
                if (guest != exceptGuest && IsGuestOwnerId(guest))
                    SendUpdate(guest, new EstateUpdate(), null);
            }
        }

        internal static void DuringHourlySimulation(Action simulate)
        {
            if (CoopIntegration.Bridge?.ConnectedGuests.Count is not > 0)
            {
                simulate();
                return;
            }

            var before = AgricultureEstateBehavior.Estates.ToDictionary(entry => entry.Key, entry => entry.Value.SharedState());
            simulate();
            SendVillageChanges(AgricultureEstateBehavior.Estates
                .Where(entry => !before.TryGetValue(entry.Key, out var previous) || entry.Value.SharedState() != previous)
                .Select(entry => entry.Key).ToList());
        }

        /// <summary>Whether an ID can name a Coop guest's estates (not the host's, not empty).</summary>
        private static bool IsGuestOwnerId(string? ownerId) =>
            !string.IsNullOrEmpty(ownerId) && ownerId != EstateOwners.Host && ownerId != "Server";

        /// <summary>Fills in the owner's estates and the villages they hold land in (plus <paramref name="asked"/>), then sends.</summary>
        private static void SendUpdate(string ownerId, EstateUpdate update, Settlement? asked)
        {
            ICoopBridge? bridge = CoopIntegration.Bridge;
            if (bridge == null || CoopIntegration.IsGuest || !IsGuestOwnerId(ownerId))
                return;
            try
            {
                update.Prices = EstateComposition.CurrentPrices();
                update.HasContractors = EstatePlayers.HeroOf(ownerId)?.GetPerkValue(DefaultPerks.Steward.Contractors) ?? false;
                var villages = new Dictionary<Settlement, VillageEstate>();
                foreach (KeyValuePair<Settlement, VillageEstate> entry in AgricultureEstateBehavior.Estates)
                {
                    OwnerEstate? land = entry.Value.Find(ownerId);
                    if (land == null)
                        continue;
                    update.Estates.Add(land.ToSnapshot(entry.Key.StringId));
                    villages[entry.Key] = entry.Value;
                }
                if (asked?.Village != null && !villages.ContainsKey(asked))
                    villages[asked] = AgricultureEstateBehavior.FindOrPreviewEstate(asked, ownerId).Shared;
                if (VillageWatches.VillageOf(ownerId) is string watched && FindVillage(watched) is Settlement open
                    && !villages.ContainsKey(open))
                    villages[open] = AgricultureEstateBehavior.FindOrPreviewEstate(open, ownerId).Shared;
                foreach (KeyValuePair<Settlement, VillageEstate> entry in villages)
                    update.Villages.Add(entry.Value.ToSnapshot(entry.Key.StringId, ownerId));
                bridge.SendToGuest(ownerId, EstateMessageCodec.Encode(update));
            }
            catch (Exception ex)
            {
                EstateLog.Error($"Sending estates to Coop guest {ownerId} failed.", ex);
            }
        }

        /// <summary>On the host: runs a guest's request and answers it.</summary>
        private static void HandleRequest(string controllerId, byte[] data)
        {
            if (CoopIntegration.IsGuest || Campaign.Current == null || !IsGuestOwnerId(controllerId))
                return;
            EstateRequest request;
            try
            {
                request = EstateMessageCodec.DecodeRequest(data);
            }
            catch (FormatException ex)
            {
                // Usually a guest with another AgricultureEstate version.
                Debug.Print($"[AgricultureEstate] Ignored an unreadable estate request from Coop guest {controllerId}: {ex.Message}");
                return;
            }

            var update = new EstateUpdate { AnsweredRequest = request.Kind };
            Settlement? asked = string.IsNullOrEmpty(request.SettlementId) ? null : Settlement.Find(request.SettlementId);
            Hero? owner = EstatePlayers.HeroOf(controllerId);
            if (request.Kind == EstateRequestKind.WatchVillage)
            {
                if (!string.IsNullOrEmpty(request.SettlementId) && asked?.Village == null)
                    update.Error = EstateRequestError.UnknownVillage;
                else
                    VillageWatches.Set(controllerId, request.SettlementId);
            }
            else if (owner == null)
            {
                update.Error = EstateRequestError.UnknownPlayer;
            }
            else
            {
                try
                {
                    EstateActions.Outcome outcome = EstateActions.Execute(controllerId, owner, request, requirePriceQuote: true);
                    update.Error = outcome.Error;
                    update.Result = outcome.Result;
                }
                catch (Exception ex)
                {
                    EstateLog.Error($"Running an estate request from Coop guest {controllerId} failed. Request: {request.Kind} {request.SettlementId}", ex);
                    update.Error = EstateRequestError.InvalidRequest;
                }
            }
            SendUpdate(controllerId, update, asked);
        }

        /// <summary>On a guest: replaces its estate copies with the host's update.</summary>
        private static void HandleUpdate(byte[] data)
        {
            if (!CoopIntegration.IsGuest || Campaign.Current == null)
                return;
            string? ownerId = EstatePlayers.LocalOwnerId;
            if (ownerId == null)
                return;
            EstateUpdate update;
            try
            {
                update = EstateMessageCodec.DecodeUpdate(data);
            }
            catch (FormatException ex)
            {
                Debug.Print($"[AgricultureEstate] Ignored an unreadable estate update from the Coop host: {ex.Message}");
                return;
            }

            HostAnswers.AnswerReceived();
            HostPrices = update.Prices;
            HostHasContractors = update.HasContractors;
            ApplyUpdate(ownerId, update);
            foreach (EstateNotice notice in update.Notices)
                EstateNotices.ShowReceived(notice);
            if (update.AnsweredRequest.HasValue)
                EstateResultMessages.Show(update.Error, update.Result);
            GuestEstatesChanged?.Invoke();
        }

        /// <summary>
        /// Copies the host's view into this guest's <see cref="AgricultureEstateBehavior.Estates"/>, keeping
        /// the existing objects so open screens stay bound, and drops estates the host no longer lists.
        /// </summary>
        private static void ApplyUpdate(string ownerId, EstateUpdate update)
        {
            Dictionary<Settlement, VillageEstate> estates = AgricultureEstateBehavior.Estates;
            foreach (VillageEstateSnapshot snapshot in update.Villages)
            {
                if (FindVillage(snapshot.SettlementId) is Settlement settlement)
                    GetOrAdd(estates, settlement).ApplySnapshot(snapshot);
            }

            var listed = new HashSet<Settlement>();
            foreach (OwnerEstateSnapshot snapshot in update.Estates)
            {
                if (!(FindVillage(snapshot.SettlementId) is Settlement settlement))
                    continue;
                listed.Add(settlement);
                VillageEstate village = GetOrAdd(estates, settlement);
                OwnerEstate? land = village.Find(ownerId);
                if (land == null)
                {
                    land = new OwnerEstate(village, ownerId);
                    village.Add(land);
                }
                land.ApplySnapshot(snapshot);
            }
            foreach (KeyValuePair<Settlement, VillageEstate> entry in estates)
            {
                if (!listed.Contains(entry.Key))
                    entry.Value.Remove(ownerId);
            }
        }

        private static Settlement? FindVillage(string settlementId)
        {
            Settlement? settlement = Settlement.Find(settlementId);
            return settlement?.Village != null ? settlement : null;
        }

        private static VillageEstate GetOrAdd(Dictionary<Settlement, VillageEstate> estates, Settlement settlement)
        {
            if (!estates.TryGetValue(settlement, out VillageEstate estate))
            {
                estate = new VillageEstate(settlement.Village);
                estates.Add(settlement, estate);
            }
            return estate;
        }

        private sealed class MessageReceiver : ICoopMessageReceiver
        {
            public void OnRequestFromGuest(string controllerId, byte[] data) => HandleRequest(controllerId, data);

            public void OnUpdateFromHost(byte[] data) => HandleUpdate(data);
        }
    }
}
