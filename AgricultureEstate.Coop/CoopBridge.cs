using System;
using System.Collections.Generic;
using System.Linq;
using Common;
using Common.Messaging;
using Common.Network;
using GameInterface;
using GameInterface.Services.Entity;
using GameInterface.Services.ObjectManager;
using GameInterface.Services.Players;
using GameInterface.Services.Players.Data;
using LiteNetLib;
using TaleWorlds.CampaignSystem;

namespace AgricultureEstate.Coop
{
    /// <summary>
    /// <see cref="ICoopBridge"/> over Bannerlord Coop: finds players through Coop's <c>IPlayerManager</c> and
    /// carries encoded estate messages as two Coop network messages. Created by
    /// <c>AgricultureEstate.CoopIntegration</c> through reflection, so keep the name and the public
    /// parameterless constructor.
    /// </summary>
    /// <remarks>
    /// Coop publishes a received network message to <see cref="MessageBroker.Instance"/> with the sending
    /// <see cref="NetPeer"/> as the source, possibly off the game thread, and holds subscribers weakly:
    /// the handlers are instance methods of this object, which AgricultureEstate keeps alive, and they
    /// pass messages on through <see cref="GameThread.RunSafe"/>.
    /// </remarks>
    public sealed class CoopBridge : ICoopBridge
    {
        private ICoopMessageReceiver? _receiver;

        /// <inheritdoc />
        public string? LocalControllerId =>
            ContainerProvider.TryResolve(out IControllerIdProvider provider) && !string.IsNullOrEmpty(provider.ControllerId)
                ? provider.ControllerId
                : null;

        /// <inheritdoc />
        public IReadOnlyList<string> ConnectedGuests
        {
            get
            {
                if (!ModInformation.IsServer || !ContainerProvider.TryResolve(out IPlayerManager players))
                    return Array.Empty<string>();
                return players.Players
                    .Where(player => player != null && !string.IsNullOrEmpty(player.ControllerId) && players.IsConnected(player))
                    .Select(player => player.ControllerId)
                    .Distinct()
                    .ToList();
            }
        }

        /// <inheritdoc />
        /// <remarks>Coop's hero IDs are its object manager's, so the hero is looked up there.</remarks>
        public bool TryGetHero(string controllerId, out Hero hero)
        {
            hero = null!;
            if (string.IsNullOrEmpty(controllerId)
                || !ContainerProvider.TryResolve(out IPlayerManager players)
                || !ContainerProvider.TryResolve(out IObjectManager objects)
                || !players.TryGetPlayer(controllerId, out Player player) || string.IsNullOrEmpty(player?.HeroId)
                || !objects.TryGetObject(player!.HeroId, out Hero found) || found == null)
                return false;
            hero = found;
            return true;
        }

        /// <inheritdoc />
        public bool TryGetControllerId(Hero hero, out string controllerId)
        {
            controllerId = "";
            if (hero == null || !ContainerProvider.TryResolve(out IPlayerManager players)
                || !players.TryGetPlayer(hero, out Player player) || string.IsNullOrEmpty(player?.ControllerId))
                return false;
            controllerId = player!.ControllerId;
            return true;
        }

        /// <inheritdoc />
        public bool SendToHost(byte[] data)
        {
            if (ModInformation.IsServer || !ContainerProvider.TryResolve(out INetwork network))
                return false;
            network.SendAll(new AgricultureEstateRequest { Data = data });
            return true;
        }

        /// <inheritdoc />
        public bool SendToGuest(string controllerId, byte[] data)
        {
            if (!ModInformation.IsServer || !ContainerProvider.TryResolve(out INetwork network)
                || !ContainerProvider.TryResolve(out IPlayerManager players)
                || !players.TryGetPeer(controllerId, out NetPeer peer) || peer?.ConnectionState != ConnectionState.Connected)
                return false;
            network.Send(peer, new AgricultureEstateUpdate { Data = data });
            return true;
        }

        /// <inheritdoc />
        public void Listen(ICoopMessageReceiver receiver)
        {
            _receiver = receiver;
            // Subscribing twice is ignored by the broker.
            MessageBroker.Instance.Subscribe<AgricultureEstateRequest>(OnRequest);
            MessageBroker.Instance.Subscribe<AgricultureEstateUpdate>(OnUpdate);
        }

        private void OnRequest(MessagePayload<AgricultureEstateRequest> payload)
        {
            // Only network messages carry a peer; the sender is who the connection says, nothing else.
            if (!ModInformation.IsServer || !(payload.Who is NetPeer peer) || payload.What?.Data == null
                || !ContainerProvider.TryResolve(out IPlayerManager players)
                || !players.TryGetCurrentController(peer, out string controllerId) || string.IsNullOrEmpty(controllerId))
                return;
            byte[] data = payload.What.Data;
            GameThread.RunSafe(() => _receiver?.OnRequestFromGuest(controllerId, data), context: "AgricultureEstate request");
        }

        private void OnUpdate(MessagePayload<AgricultureEstateUpdate> payload)
        {
            if (ModInformation.IsServer || !(payload.Who is NetPeer) || payload.What?.Data == null)
                return;
            byte[] data = payload.What.Data;
            GameThread.RunSafe(() => _receiver?.OnUpdateFromHost(data), context: "AgricultureEstate update");
        }
    }
}
