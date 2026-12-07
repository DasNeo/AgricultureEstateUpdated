namespace AgricultureEstate.Application
{
    /// <summary>
    /// The plots lost when an estate was seized in war, used to work out the perk refund.
    /// </summary>
    public readonly struct SeizedLand
    {
        /// <summary>Creates a record of seized plots.</summary>
        public SeizedLand(int plots, int undevelopedPlots)
        {
            Plots = plots;
            UndevelopedPlots = undevelopedPlots;
        }

        /// <summary>Developed plots that were seized.</summary>
        public int Plots { get; }

        /// <summary>Undeveloped plots that were seized.</summary>
        public int UndevelopedPlots { get; }
    }
}
