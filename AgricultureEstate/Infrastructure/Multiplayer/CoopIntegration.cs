using System;
using System.IO;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Connects AgricultureEstate to Bannerlord Coop when Coop is loaded: loads the optional
    /// <c>AgricultureEstate.Coop.dll</c> beside this assembly, which implements <see cref="ICoopBridge"/>
    /// against Coop's DLLs. Without Coop, or if the adapter fails to load, estates work as in single
    /// player and Coop guests get none (<see cref="EstatePlayers.LocalOwnerId"/> is null).
    /// </summary>
    internal static class CoopIntegration
    {
        private const string AdapterFile = "AgricultureEstate.Coop.dll";
        private const string AdapterType = "AgricultureEstate.Coop.CoopBridge";

        private static bool _loadAttempted;

        /// <summary>The Coop adapter, or null without Coop or before <see cref="OnGameStart"/>.</summary>
        public static ICoopBridge? Bridge { get; private set; }

        /// <summary>
        /// Whether this game joined someone else's Coop session, read when the campaign started.
        /// A guest's estates live in the host's campaign; this game only shows them.
        /// </summary>
        public static bool IsGuest { get; private set; }

        /// <summary>
        /// Reads the Coop role for the campaign that is starting, loads the adapter the first time Coop is
        /// seen, and (re)subscribes to estate messages.
        /// </summary>
        public static void OnGameStart()
        {
            IsGuest = CoopSession.IsGuest;
            if (!_loadAttempted && CoopSession.IsCoopLoaded)
            {
                _loadAttempted = true;
                Bridge = LoadAdapter();
            }
            try
            {
                Bridge?.Listen(EstateNetwork.Receiver);
            }
            catch (Exception ex)
            {
                Debug.Print($"[AgricultureEstate] Could not subscribe to Coop messages; Coop estates are off.{Environment.NewLine}{ex}");
                Bridge = null;
            }
        }

        private static ICoopBridge? LoadAdapter()
        {
            try
            {
                string path = OptionalAssembly.PathOf(AdapterFile);
                if (!File.Exists(path))
                {
                    Debug.Print($"[AgricultureEstate] Coop is loaded but {AdapterFile} is missing; Coop guests get no estates.");
                    return null;
                }
                var bridge = OptionalAssembly.Create<ICoopBridge>(path, AdapterType);
                Debug.Print("[AgricultureEstate] Coop adapter loaded.");
                return bridge;
            }
            catch (Exception ex)
            {
                // Typically a Coop version whose types changed. Estates stay host-only.
                Debug.Print($"[AgricultureEstate] Loading the Coop adapter failed; Coop guests get no estates.{Environment.NewLine}{ex}");
                return null;
            }
        }
    }
}
