using System;
using System.IO;
using System.Linq;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Loads the optional <c>AgricultureEstate.Settings.dll</c> beside this assembly when MCM is loaded. It holds
    /// the settings page, which MCM finds when it scans the loaded assemblies before the main menu.
    /// Without MCM the settings come from <c>settings.xml</c> in the mod folder (<see cref="FileEstateSettings"/>).
    /// </summary>
    internal static class McmIntegration
    {
        private const string AdapterFile = "AgricultureEstate.Settings.dll";
        private const string AdapterType = "AgricultureEstate.McmSettingsSource";
        private const string SettingsFile = "settings.xml";

        /// <summary>Connects to MCM, or reads the settings file without it. Call from <c>OnSubModuleLoad</c>, when every mod's DLL is loaded.</summary>
        public static void Load()
        {
            try
            {
                if (!AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "MCMv5"))
                {
                    UseSettingsFile("MCM is not loaded");
                    return;
                }
                string path = OptionalAssembly.PathOf(AdapterFile);
                if (!File.Exists(path))
                {
                    UseSettingsFile($"{AdapterFile} is missing");
                    return;
                }
                EstateConfiguration.Source = OptionalAssembly.Create<IEstateSettingsSource>(path, AdapterType);
            }
            catch (Exception ex)
            {
                Debug.Print($"[AgricultureEstate] Loading the MCM settings failed.{Environment.NewLine}{ex}");
                UseSettingsFile("The MCM settings could not be loaded");
            }
        }

        /// <summary>Reads settings.xml once; changes need a restart. Keeps the defaults if it is missing or broken.</summary>
        private static void UseSettingsFile(string reason)
        {
            // The DLLs are in bin/Win64_Shipping_Client or bin/Win64_Shipping_Server.
            string path = Path.GetFullPath(OptionalAssembly.PathOf(Path.Combine("..", "..", SettingsFile)));
            try
            {
                if (!File.Exists(path))
                {
                    Debug.Print($"[AgricultureEstate] {reason} and {path} doesn't exist; using the default settings.");
                    return;
                }
                var settings = new FileEstateSettings(File.ReadAllText(path));
                EstateConfiguration.Source = settings;
                Debug.Print($"[AgricultureEstate] {reason}; using the settings in {path}.");
                foreach (string problem in settings.Problems)
                    Debug.Print($"[AgricultureEstate] {SettingsFile}: {problem}.");
            }
            catch (Exception ex)
            {
                Debug.Print($"[AgricultureEstate] {reason} and {path} could not be read; using the default settings.{Environment.NewLine}{ex}");
            }
        }
    }
}
