using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AgricultureEstate
{
    /// <summary>
    /// Loads the mod's optional adapter DLLs, which reference other mods, from the folder of this assembly.
    /// </summary>
    internal static class OptionalAssembly
    {
        // Assemblies the adapters reference; the resolver answers only for these.
        private static readonly string[] Dependencies =
        {
            "Common", "GameInterface", "LiteNetLib", "protobuf-net", "protobuf-net.Core", "Autofac", "Serilog",
            "MCMv5", "AgricultureEstate", "AgricultureEstate.Application", "AgricultureEstate.Domain"
        };

        private static bool _resolverInstalled;

        /// <summary>Returns the full path of a file beside this assembly.</summary>
        public static string PathOf(string file) =>
            Path.Combine(Path.GetDirectoryName(typeof(OptionalAssembly).Assembly.Location) ?? "", file);

        /// <summary>Loads an adapter DLL and creates its entry type. Throws if either fails.</summary>
        public static T Create<T>(string path, string typeName)
        {
            InstallResolver();
            Type type = Assembly.LoadFrom(path).GetType(typeName, throwOnError: true)!;
            return (T)Activator.CreateInstance(type)!;
        }

        /// <summary>
        /// Lets an adapter bind to the assemblies already loaded from another mod's folder, whatever their
        /// version; the runtime doesn't look there for references of an assembly in another folder.
        /// </summary>
        private static void InstallResolver()
        {
            if (_resolverInstalled)
                return;
            _resolverInstalled = true;
            AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
            {
                string? name = new AssemblyName(args.Name).Name;
                if (!Dependencies.Contains(name))
                    return null;
                return AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(assembly => !assembly.IsDynamic && assembly.GetName().Name == name);
            };
        }
    }
}
