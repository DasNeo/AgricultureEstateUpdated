using Xunit;

namespace AgricultureEstate.Tests
{
    /// <summary>
    /// Tests that change the game doubles' static state (Hero.MainHero, estates, settings).
    /// One collection, so xUnit never runs them in parallel.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class GameStaticsCollection
    {
        public const string Name = "Game statics";
    }
}
