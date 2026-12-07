using AgricultureEstate.Domain;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class VillageGrowthTests
    {
        [Theory]
        [InlineData(10, 10, 0f)]
        [InlineData(8, 10, 0f)]
        [InlineData(13, 10, 0.3f)]
        [InlineData(23, 20, 0.3f)]
        public void LandClearanceBonusCountsPlotsAboveTheStartingAmount(int developed, int starting, float expected) =>
            Assert.Equal(expected, VillageGrowth.LandClearanceBonus(developed, starting), 5);

        [Theory]
        [InlineData(200f, 0f)]
        [InlineData(599f, 0f)]
        [InlineData(600f, 0f)]
        [InlineData(1000f, -0.4f)]
        [InlineData(1600f, -1f)]
        public void OverpopulationPenaltyOnlyAppliesFromSixHundredHearths(float hearth, float expected) =>
            Assert.Equal(expected, VillageGrowth.OverpopulationPenalty(hearth), 5);

        [Theory]
        [InlineData(999f, null)]
        [InlineData(1000f, 3)]
        [InlineData(1399f, 3)]
        [InlineData(1400f, 4)]
        [InlineData(1800f, 5)]
        public void ExtendedHearthLevelStartsAtOneThousandHearths(float hearth, int? expected) =>
            Assert.Equal(expected, VillageGrowth.ExtendedHearthLevel(hearth));
    }
}
