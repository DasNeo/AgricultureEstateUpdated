using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.l18n;
using TaleWorlds.Library;

namespace AgricultureEstate
{
    /// <summary>
    /// Tells an estate's owner what happened to it. The local player sees the message at once; a Coop
    /// guest's messages are sent to them by the host (<see cref="EstateNetwork"/>), so they never appear
    /// on the host's screen.
    /// </summary>
    internal static class EstateNotices
    {
        /// <summary>Shows or sends a localizable message to an estate's owner.</summary>
        /// <param name="ownerId">The estate owner.</param>
        /// <param name="template">A <c>{=id}Fallback</c> string with <c>{VARIABLE}</c>s.</param>
        /// <param name="variables">Values for the variables; <c>GOLD_ICON</c> needs none.</param>
        public static void Show(string ownerId, string template, params KeyValuePair<string, string?>[] variables)
        {
            if (EstatePlayers.IsLocal(ownerId))
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    Localization.SetTextVariables(template, variables).ToString()));
                return;
            }
            EstateNetwork.SendNotice(ownerId, new EstateNotice(template,
                variables.Select(pair => new KeyValuePair<string, string>(pair.Key, pair.Value ?? "")).ToList()));
        }

        /// <summary>Shows a message the host sent this guest.</summary>
        public static void ShowReceived(EstateNotice notice) =>
            InformationManager.DisplayMessage(new InformationMessage(Localization.SetTextVariables(notice.Template,
                notice.Variables.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)).ToArray()).ToString()));
    }
}
