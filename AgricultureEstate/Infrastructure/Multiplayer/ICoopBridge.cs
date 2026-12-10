using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// What AgricultureEstate needs from Bannerlord Coop, implemented by the optional
    /// <c>AgricultureEstate.Coop.dll</c> (see <see cref="CoopIntegration"/>). Only strings and bytes cross
    /// it (and game types), so this assembly never references Coop; the estate protocol itself is
    /// <see cref="AgricultureEstate.Application.Multiplayer.EstateMessageCodec"/>.
    /// </summary>
    /// <remarks>
    /// Public because the adapter assembly implements it. Members that look up players work only while a
    /// Coop session is active and return false or null otherwise.
    /// </remarks>
    public interface ICoopBridge
    {
        /// <summary>The Coop controller ID of the player on this machine, or null if Coop has none.</summary>
        string? LocalControllerId { get; }

        /// <summary>The controller IDs of the guests connected right now (host only).</summary>
        IReadOnlyList<string> ConnectedGuests { get; }

        /// <summary>Returns the hero a player controls now (Coop keeps the controller ID across heirs).</summary>
        bool TryGetHero(string controllerId, out Hero hero);

        /// <summary>Returns the controller ID of the player controlling a hero, if a player does.</summary>
        bool TryGetControllerId(Hero hero, out string controllerId);

        /// <summary>Sends an encoded estate request from this guest to the host.</summary>
        bool SendToHost(byte[] data);

        /// <summary>Sends an encoded estate update from the host to one guest, if they are connected.</summary>
        /// <returns>Whether the guest was connected.</returns>
        bool SendToGuest(string controllerId, byte[] data);

        /// <summary>
        /// Starts delivering estate messages to <paramref name="receiver"/> on the game thread. Safe to call
        /// again, for example after a new Coop session replaced Coop's message subscriptions.
        /// </summary>
        void Listen(ICoopMessageReceiver receiver);
    }

    /// <summary>Receives estate messages from the Coop network, always on the game thread.</summary>
    public interface ICoopMessageReceiver
    {
        /// <summary>On the host: a guest, identified by the connection it came from, sent a request.</summary>
        void OnRequestFromGuest(string controllerId, byte[] data);

        /// <summary>On a guest: the host sent an update.</summary>
        void OnUpdateFromHost(byte[] data);
    }
}
