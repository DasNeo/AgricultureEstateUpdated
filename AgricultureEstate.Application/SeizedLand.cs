namespace AgricultureEstate.Application
{
    public readonly struct SeizedLand
    {
        public SeizedLand(int plots, int undevelopedPlots)
        {
            Plots = plots;
            UndevelopedPlots = undevelopedPlots;
        }

        public int Plots { get; }
        public int UndevelopedPlots { get; }
    }
}
