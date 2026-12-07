using System;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// Reports mod errors: the full details go to the game log (rgl_log), the player sees one short line.
    /// </summary>
    internal static class EstateLog
    {
        /// <summary>Logs <paramref name="context"/> and the exception, and tells the player something failed.</summary>
        /// <param name="context">What failed, with any values that help diagnose it. Logged only, in English.</param>
        /// <param name="ex">The exception.</param>
        public static void Error(string context, Exception ex)
        {
            Debug.Print($"[AgricultureEstate] {context}{Environment.NewLine}{ex}");
            InformationManager.DisplayMessage(new InformationMessage(
                new TextObject("{=agricultureestate_error}Agriculture Estate ran into an error. Details are in the game log.").ToString(),
                Colors.Red));
        }
    }
}
