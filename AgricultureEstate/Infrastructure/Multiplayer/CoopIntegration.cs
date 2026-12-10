using System;
using System.IO;
using System.Linq;
using System.Reflection;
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

        // Assemblies the adapter references; InstallResolver resolves only these.
        private static readonly string[] AdapterDependencies =
        {
            "Common", "GameInterface", "LiteNetLib", "protobuf-net", "protobuf-net.Core", "Autofac", "Serilog",
            "AgricultureEstate", "AgricultureEstate.Application", "AgricultureEstate.Domain"
        };

        private static bool _loadAttempted;
        private static bool _resolverInstalled;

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
                string? directory = Path.GetDirectoryName(typeof(CoopIntegration).Assembly.Location);
                string path = Path.Combine(directory ?? "", AdapterFile);
                if (!File.Exists(path))
                {
                    Debug.Print($"[AgricultureEstate] Coop is loaded but {AdapterFile} is missing; Coop guests get no estates.");
                    return null;
                }
                InstallResolver();
                Type? type = Assembly.LoadFrom(path).GetType(AdapterType, throwOnError: true);
                var bridge = (ICoopBridge)Activator.CreateInstance(type);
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

        /// <summary>
        /// Lets the adapter bind to the Coop assemblies already loaded from Coop's module folder; the
        /// runtime doesn't look there for references of an assembly in another folder.
        /// </summary>
        private static void InstallResolver()
        {
            if (_resolverInstalled)
                return;
            _resolverInstalled = true;
            AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
            {
                string name = new AssemblyName(args.Name).Name;
                if (!AdapterDependencies.Contains(name))
                    return null;
                return AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(assembly => !assembly.IsDynamic && assembly.GetName().Name == name);
            };
        }
    }
}
