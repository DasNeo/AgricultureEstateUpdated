namespace AgricultureEstate.Application
{
    /// <summary>
    /// Plot and project prices for <see cref="EstateManagement"/>, normally taken from the mod settings.
    /// The defaults match the settings' defaults. All prices must be zero or more.
    /// </summary>
    public sealed class EstatePrices
    {
        /// <summary>Gold paid to the village for one developed plot.</summary>
        public int PlotBuyPrice { get; set; } = 800;

        /// <summary>Gold the village pays back for one developed plot.</summary>
        public int PlotSellPrice { get; set; } = 200;

        /// <summary>Gold paid to the village for one undeveloped plot.</summary>
        public int UndevelopedPlotBuyPrice { get; set; } = 400;

        /// <summary>Gold the village pays back for one undeveloped plot.</summary>
        public int UndevelopedPlotSellPrice { get; set; } = 200;

        /// <summary>Base cost of one project, before the Contractors discount.</summary>
        public int ProjectCost { get; set; } = 20000;
    }
}
