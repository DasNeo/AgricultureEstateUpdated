using System;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class FileEstateSettingsTests
    {
        private static FileEstateSettings Read(string values) => new FileEstateSettings($"<Settings>{values}</Settings>");

        [Fact]
        public void The_shipped_file_has_every_setting_at_its_default()
        {
            var shipped = new FileEstateSettings(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.xml")));

            Assert.Empty(shipped.Problems);
            AssertDefaultsExcept(shipped);
        }

        [Fact]
        public void Values_in_the_file_are_used()
        {
            FileEstateSettings settings = Read("<PlotBuyPrice> 1 </PlotBuyPrice><LandRentScale>1.5</LandRentScale><DestroyPlotsOnWar>false</DestroyPlotsOnWar>");

            Assert.Equal(1, settings.PlotBuyPrice);
            Assert.Equal(1.5f, settings.LandRentScale);
            Assert.False(settings.DestroyPlotsOnWar);
            AssertDefaultsExcept(settings, "PlotBuyPrice", "LandRentScale", "DestroyPlotsOnWar");
        }

        [Fact]
        public void Missing_values_keep_their_defaults_and_are_reported()
        {
            FileEstateSettings settings = Read("");

            AssertDefaultsExcept(settings);
            Assert.Equal(typeof(IEstateSettings).GetProperties().Length, settings.Problems.Count);
        }

        [Theory]
        [InlineData("PlotBuyPrice", "cheap")]
        [InlineData("PlotBuyPrice", "1.5")]
        [InlineData("LandRentScale", "1,5")]
        [InlineData("LandRentScale", "NaN")]
        [InlineData("EnableVillageGrowth", "yes")]
        public void Invalid_values_keep_their_defaults_and_are_reported(string name, string value)
        {
            FileEstateSettings settings = Read($"<{name}>{value}</{name}>");

            AssertDefaultsExcept(settings);
            Assert.Contains(settings.Problems, problem => problem.StartsWith(name) && problem.Contains($"\"{value}\""));
        }

        [Fact]
        public void Numbers_outside_the_MCM_range_are_moved_into_it_and_reported()
        {
            FileEstateSettings settings = Read("<PlotSellPrice>-5</PlotSellPrice><ProjectTime>0</ProjectTime><SlaveDeclineModifier>9</SlaveDeclineModifier>");

            Assert.Equal(0, settings.PlotSellPrice);
            Assert.Equal(1, settings.ProjectTime);
            Assert.Equal(2f, settings.SlaveDeclineModifier);
            Assert.Equal(3, settings.Problems.Count(problem => problem.Contains("must be from")));
        }

        [Fact]
        public void Broken_XML_is_refused() =>
            Assert.Throws<XmlException>(() => new FileEstateSettings("<Settings><PlotBuyPrice>1</Settings>"));

        private static void AssertDefaultsExcept(IEstateSettings settings, params string[] changed)
        {
            foreach (var property in typeof(IEstateSettings).GetProperties().Where(property => !changed.Contains(property.Name)))
                Assert.Equal((property.Name, property.GetValue(new DefaultEstateSettings())), (property.Name, property.GetValue(settings)));
        }
    }
}
