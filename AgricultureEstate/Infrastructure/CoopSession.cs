using System;
using System.Reflection;

namespace AgricultureEstate
{
    /// <summary>
    /// Detects a Bannerlord Coop session without referencing Coop: the mod runs with or without it.
    /// </summary>
    /// <remarks>
    /// Coop only applies gold, prisoner, roster and hearth changes made on the host; a guest's changes
    /// are skipped or stay on the guest's machine. Every estate change therefore runs on the host, and
    /// a guest asks the host for it (<see cref="EstateNetwork"/>). Coop sets
    /// <c>GameInterface.ContainerProvider</c>'s container when a session starts and clears it when the
    /// session ends; <c>Common.ModInformation.IsServer</c> is true only on the host.
    /// </remarks>
    internal static class CoopSession
    {
        /// <summary>True when the Bannerlord Coop mod is loaded, whether or not a session is running.</summary>
        public static bool IsCoopLoaded => FindType("GameInterface", "GameInterface.ContainerProvider") != null;

        /// <summary>True when this game joined someone else's Coop session.</summary>
        public static bool IsGuest => IsActive && !IsHost();

        /// <summary>
        /// True on the server of a Coop session. Nobody plays there: the hosting player joins as a guest too,
        /// and Coop removes the main party.
        /// </summary>
        public static bool IsServer => IsActive && IsHost();

        public static bool IsActive
        {
            get
            {
                MethodInfo? tryGetContainer = FindType("GameInterface", "GameInterface.ContainerProvider")
                    ?.GetMethod("TryGetContainer", BindingFlags.Public | BindingFlags.Static);
                if (tryGetContainer == null)
                    return false;
                object?[] args = { null };
                return tryGetContainer.Invoke(null, args) is true;
            }
        }

        private static bool IsHost() =>
            FindType("Common", "Common.ModInformation")
                ?.GetProperty("IsServer", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) is true;

        private static Type? FindType(string assemblyName, string typeName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!assembly.IsDynamic && assembly.GetName().Name == assemblyName)
                    return assembly.GetType(typeName, throwOnError: false);
            }
            return null;
        }
    }
}
