using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace AgricultureEstate
{
    /// <summary>
    /// The settings in the mod folder's <c>settings.xml</c>, used when MCM isn't loaded, as on Coop's
    /// dedicated server. A missing or invalid value keeps its default; a number outside the range MCM
    /// allows is moved into it. <see cref="Problems"/> lists both, for the log.
    /// </summary>
    public sealed class FileEstateSettings : IEstateSettings, IEstateSettingsSource
    {
        private readonly List<string> _problems = new List<string>();

        /// <summary>Reads the settings from XML text. Throws <see cref="System.Xml.XmlException"/> if it isn't valid XML.</summary>
        public FileEstateSettings(string xml)
        {
            XElement root = XDocument.Parse(xml).Root!;
            var defaults = new DefaultEstateSettings();
            // The ranges are those of the MCM page (Settings.cs).
            PlotBuyPrice = Int(root, nameof(PlotBuyPrice), defaults.PlotBuyPrice, 0, 100000);
            PlotSellPrice = Int(root, nameof(PlotSellPrice), defaults.PlotSellPrice, 0, 100000);
            UndevelopedPlotBuyPrice = Int(root, nameof(UndevelopedPlotBuyPrice), defaults.UndevelopedPlotBuyPrice, 0, 100000);
            UndevelopedPlotSellPrice = Int(root, nameof(UndevelopedPlotSellPrice), defaults.UndevelopedPlotSellPrice, 0, 100000);
            ProjectCost = Int(root, nameof(ProjectCost), defaults.ProjectCost, 0, 500000);
            ProjectTime = Int(root, nameof(ProjectTime), defaults.ProjectTime, 1, 100);
            LandRentScale = Float(root, nameof(LandRentScale), defaults.LandRentScale, 0f, 20f);
            SlaveProductionScale = Float(root, nameof(SlaveProductionScale), defaults.SlaveProductionScale, 0f, 20f);
            SlaveDeclineModifier = Float(root, nameof(SlaveDeclineModifier), defaults.SlaveDeclineModifier, 0f, 2f);
            DestroyPlotsOnWar = Bool(root, nameof(DestroyPlotsOnWar), defaults.DestroyPlotsOnWar);
            AllowAllPrisonersAsSlaves = Bool(root, nameof(AllowAllPrisonersAsSlaves), defaults.AllowAllPrisonersAsSlaves);
            InitialAvailablePlots = Int(root, nameof(InitialAvailablePlots), defaults.InitialAvailablePlots, 0, 1000);
            InitialAvailableUndevelopedPlots = Int(root, nameof(InitialAvailableUndevelopedPlots), defaults.InitialAvailableUndevelopedPlots, 0, 1000);
            EnableVillageGrowth = Bool(root, nameof(EnableVillageGrowth), defaults.EnableVillageGrowth);
        }

        public int PlotBuyPrice { get; }
        public int PlotSellPrice { get; }
        public int UndevelopedPlotBuyPrice { get; }
        public int UndevelopedPlotSellPrice { get; }
        public int ProjectCost { get; }
        public int ProjectTime { get; }
        public float LandRentScale { get; }
        public float SlaveProductionScale { get; }
        public float SlaveDeclineModifier { get; }
        public bool DestroyPlotsOnWar { get; }
        public bool AllowAllPrisonersAsSlaves { get; }
        public int InitialAvailablePlots { get; }
        public int InitialAvailableUndevelopedPlots { get; }
        public bool EnableVillageGrowth { get; }

        public IEstateSettings Current => this;

        /// <summary>One line for every value that was missing, invalid or out of range.</summary>
        public IReadOnlyList<string> Problems => _problems;

        private int Int(XElement root, string name, int fallback, int min, int max)
        {
            string? text = Text(root, name, fallback);
            if (text == null)
                return fallback;
            if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
                return Invalid(name, text, fallback);
            int allowed = Math.Max(min, Math.Min(max, value));
            if (allowed != value)
                _problems.Add(Line($"{name} must be from {min} to {max}; using {allowed} instead of {value}"));
            return allowed;
        }

        private float Float(XElement root, string name, float fallback, float min, float max)
        {
            string? text = Text(root, name, fallback);
            if (text == null)
                return fallback;
            // No thousands separators: "1,5" would otherwise be read as 15.
            if (!float.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float value)
                || float.IsNaN(value))
                return Invalid(name, text, fallback);
            float allowed = Math.Max(min, Math.Min(max, value));
            if (allowed != value)
                _problems.Add(Line($"{name} must be from {min} to {max}; using {allowed} instead of {value}"));
            return allowed;
        }

        private bool Bool(XElement root, string name, bool fallback)
        {
            string? text = Text(root, name, fallback);
            if (text == null)
                return fallback;
            return bool.TryParse(text, out bool value) ? value : Invalid(name, text, fallback);
        }

        private string? Text(XElement root, string name, object fallback)
        {
            string? text = root.Element(name)?.Value.Trim();
            if (!string.IsNullOrEmpty(text))
                return text;
            _problems.Add(Line($"{name} is missing; using the default {fallback}"));
            return null;
        }

        private T Invalid<T>(string name, string text, T fallback)
        {
            _problems.Add(Line($"{name} has the invalid value \"{text}\"; using the default {fallback}"));
            return fallback;
        }

        private static string Line(FormattableString text) => FormattableString.Invariant(text);
    }
}
