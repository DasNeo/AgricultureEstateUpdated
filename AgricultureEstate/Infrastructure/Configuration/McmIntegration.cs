using System;
using System.IO;
using System.Linq;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Loads the optional <c>AgricultureEstate.Settings.dll</c> beside this assembly when MCM is loaded. It holds
    /// the settings page, which MCM finds when it scans the loaded assemblies before the main menu.
    /// Without MCM the default settings apply.
    /// </summary>
    internal static class McmIntegration
    {
        private const string AdapterFile = "AgricultureEstate.Settings.dll";
        private const string AdapterType = "AgricultureEstate.McmSettingsSource";

        /// <summary>Connects to MCM. Call from <c>OnSubModuleLoad</c>, when every mod's DLL is loaded.</summary>
        public static void Load()
        {
            try
            {
                if (!AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "MCMv5"))
                {
                    Debug.Print("[AgricultureEstate] MCM is not loaded; using the default settings.");
                    return;
                }
                string path = OptionalAssembly.PathOf(AdapterFile);
                if (!File.Exists(path))
                {
                    Debug.Print($"[AgricultureEstate] {AdapterFile} is missing; using the default settings.");
                    return;
                }
                EstateConfiguration.Source = OptionalAssembly.Create<IEstateSettingsSource>(path, AdapterType);
            }
            catch (Exception ex)
            {
                Debug.Print($"[AgricultureEstate] Loading the MCM settings failed; using the default settings.{Environment.NewLine}{ex}");
            }
        }
    }
}
