using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Picks the method <see cref="ClanFiancePatch"/> is applied to.
    /// </summary>
    /// <remarks>
    /// Bannerlord Coop (module <c>Coop</c>) skips <c>DefaultClanFinanceModel.CalculateClanIncomeInternal</c>
    /// with a prefix and computes clan income in its own <c>DefaultClanFinanceModelInterface</c> instead,
    /// so with Coop loaded the postfix goes on Coop's method. Coop is found by type name only: the mod
    /// has no reference to Coop and runs without it. Coop's method takes the vanilla parameters
    /// (<c>clan</c>, <c>goldChange</c>, <c>applyWithdrawals</c>, <c>includeDetails</c>) after a leading
    /// <c>model</c>, so the same postfix binds to both.
    /// </remarks>
    internal static class ClanIncomePatchTarget
    {
        private const string MethodName = "CalculateClanIncomeInternal";
        private const string CoopFinanceType = "GameInterface.Services.Clans.Interfaces.DefaultClanFinanceModelInterface";

        /// <summary>Coop's income method when Coop is loaded, otherwise the vanilla one.</summary>
        public static MethodInfo? Resolve()
        {
            MethodInfo? coop = FindCoopMethod();
            if (coop != null)
            {
                Debug.Print($"[AgricultureEstate] Bannerlord Coop detected: clan income patch applied to {CoopFinanceType}.{MethodName}");
                return coop;
            }
            return AccessTools.Method(typeof(DefaultClanFinanceModel), MethodName);
        }

        private static MethodInfo? FindCoopMethod()
        {
            foreach (Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic || assembly.GetName().Name != "GameInterface")
                    continue;
                System.Type? type = assembly.GetType(CoopFinanceType, throwOnError: false);
                if (type != null)
                    return AccessTools.Method(type, MethodName);
            }
            return null;
        }
    }
}
