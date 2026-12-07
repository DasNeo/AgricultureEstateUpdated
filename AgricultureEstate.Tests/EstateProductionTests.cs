using AgricultureEstate.Domain;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class EstateProductionTests
    {
        [Theory]
        [InlineData("grain", false, true, false, false, 1.2f)]
        [InlineData("date_fruit", false, true, false, false, 1.2f)]
        [InlineData("grain", false, false, true, true, 1f)]
        [InlineData("silver", false, false, true, false, 1.2f)]
        [InlineData("silver", false, true, false, false, 1f)]
        [InlineData("sumpter_horse", true, false, false, true, 1.1f)]
        [InlineData("sumpter_horse", true, true, true, false, 1f)]
        [InlineData("wool", false, true, true, true, 1f)]
        [InlineData(null, false, true, true, true, 1f)]
        public void MultiplierMatchesPerkAndGood(string? good, bool horse, bool granary, bool tradeyard, bool breeder, float expected) =>
            Assert.Equal(expected, EstateProduction.CalculateMultiplier(good, horse, granary, tradeyard, breeder));

        [Theory]
        [InlineData(0, false, 0, 500, false, false)]
        [InlineData(10, false, 0, 500, false, true)]
        [InlineData(10, true, 0, 500, true, false)]
        [InlineData(10, false, 500, 500, false, false)]
        [InlineData(10, false, 500, 500, true, true)]
        public void ProducesOnlyWithPrisonersRoomAndPeace(int prisoners, bool raided, int stored, int capacity, bool sell, bool expected) =>
            Assert.Equal(expected, EstateProduction.IsProducing(prisoners, raided, stored, capacity, sell));

        [Fact]
        public void DailyOutputIsHourlyChanceTimesPrisonersOverOneDay()
        {
            // 10 prisoners, rate 5, +20%, scale 1: 24 h * 60 / 10000 * 10 = 1.44 per day.
            Assert.Equal(1.44f, EstateProduction.CalculateDailyOutput(10, 5f, 1.2f, 1f), 3);
            Assert.Equal(0f, EstateProduction.CalculateDailyOutput(0, 5f, 1.2f, 1f));
            Assert.Equal(0f, EstateProduction.CalculateDailyOutput(10, 0f, 1.2f, 1f));
        }
    }
}
