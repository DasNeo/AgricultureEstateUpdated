using System.Collections.Generic;
using TaleWorlds.Localization;

namespace AgricultureEstate.l18n
{
    /// <summary>Helpers for filling variables into translatable text.</summary>
    internal class Localization
    {
        /// <summary>Creates a TextObject from a "{=id}Fallback" string and sets its variables. A variable named GOLD_ICON is always replaced with the gold coin icon.</summary>
        public static TextObject SetTextVariables(string text, params KeyValuePair<string, string?>[] args)
        {
            TextObject textObject = new TextObject(text);
            foreach (var arg in args)
            {
                string? value = arg.Value;
                if (arg.Key == "GOLD_ICON")
                    value = "<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">";
                textObject.SetTextVariable(arg.Key, value);
            }
            return textObject;
        }
    }
}
