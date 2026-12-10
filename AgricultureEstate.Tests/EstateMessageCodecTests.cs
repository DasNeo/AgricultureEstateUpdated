using System;
using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class EstateMessageCodecTests
    {
        [Fact]
        public void RequestSurvivesTheRoundTrip()
        {
            var request = new EstateRequest
            {
                Kind = EstateRequestKind.SetPrisoners,
                SettlementId = "village_E1_1",
                Undeveloped = true,
                Project = "Land Clearance",
                Value = true,
                AllEstates = true,
                QuotedPrice = 800,
                OriginalPrisoners = { new RosterEntry("looter", 3, 1) },
                StockpileItems = { new RosterEntry("grain", 25) },
                Prisoners = { new RosterEntry("looter", 5, 2), new RosterEntry("sea_raiders_bandit", 1) }
            };

            EstateRequest decoded = EstateMessageCodec.DecodeRequest(EstateMessageCodec.Encode(request));

            Assert.Equal(request.Kind, decoded.Kind);
            Assert.Equal(request.SettlementId, decoded.SettlementId);
            Assert.True(decoded.Undeveloped);
            Assert.Equal(request.Project, decoded.Project);
            Assert.True(decoded.Value);
            Assert.True(decoded.AllEstates);
            Assert.Equal(800, decoded.QuotedPrice);
            Assert.Equal(3, Assert.Single(decoded.OriginalPrisoners).Count);
            Assert.Equal(25, Assert.Single(decoded.StockpileItems).Count);
            Assert.Equal(2, decoded.Prisoners.Count);
            Assert.Equal("looter", decoded.Prisoners[0].Id);
            Assert.Equal(5, decoded.Prisoners[0].Count);
            Assert.Equal(2, decoded.Prisoners[0].Wounded);
        }

        [Fact]
        public void UpdateSurvivesTheRoundTrip()
        {
            var update = new EstateUpdate
            {
                AnsweredRequest = EstateRequestKind.StartProject,
                Error = EstateRequestError.None,
                Result = EstateCommandResult.QueueFull,
                HasContractors = true,
                Prices = new EstatePrices
                {
                    PlotBuyPrice = 1700, PlotSellPrice = 400, UndevelopedPlotBuyPrice = 450,
                    UndevelopedPlotSellPrice = 100, ProjectCost = 3210
                },
                Estates =
                {
                    new OwnerEstateSnapshot
                    {
                        SettlementId = "village_E1_1",
                        OwnedPlots = 3,
                        OwnedUndevelopedPlots = 2,
                        Prisoners = { new RosterEntry("looter", 12, 1) },
                        Stockpile = { new RosterEntry("grain", 40) },
                        StorageCapacity = 1000,
                        SellToMarket = true,
                        BuySlaves = true,
                        Gold = 77,
                        CurrentProject = "Increase Patrols",
                        ProjectQueue = { "Land Clearance", "Expand Storehouse" },
                        ProjectProgress = 13,
                        LastDayIncome = 250,
                        LastDaySales = 200
                    }
                },
                Villages =
                {
                    new VillageEstateSnapshot
                    {
                        SettlementId = "village_E1_1", AvailablePlots = 7, AvailableUndevelopedPlots = 8,
                        PatrolLevel = 2, StartingDevelopedPlots = 10, OtherOwnersPlots = 4, OtherOwnersPatrolProjects = 1
                    }
                },
                Notices = { new EstateNotice("{=id}Text {NAME}", new[] { new KeyValuePair<string, string>("NAME", "Ab") }) }
            };

            EstateUpdate decoded = EstateMessageCodec.DecodeUpdate(EstateMessageCodec.Encode(update));

            Assert.Equal(EstateRequestKind.StartProject, decoded.AnsweredRequest);
            Assert.Equal(EstateCommandResult.QueueFull, decoded.Result);
            Assert.Equal(1700, decoded.Prices.PlotBuyPrice);
            Assert.Equal(400, decoded.Prices.PlotSellPrice);
            Assert.Equal(450, decoded.Prices.UndevelopedPlotBuyPrice);
            Assert.Equal(100, decoded.Prices.UndevelopedPlotSellPrice);
            Assert.Equal(3210, decoded.Prices.ProjectCost);
            Assert.True(decoded.HasContractors);
            OwnerEstateSnapshot estate = Assert.Single(decoded.Estates);
            Assert.Equal(3, estate.OwnedPlots);
            Assert.Equal(2, estate.OwnedUndevelopedPlots);
            Assert.Equal(12, Assert.Single(estate.Prisoners).Count);
            Assert.Equal("grain", Assert.Single(estate.Stockpile).Id);
            Assert.Equal(1000, estate.StorageCapacity);
            Assert.True(estate.SellToMarket);
            Assert.True(estate.BuySlaves);
            Assert.Equal(77, estate.Gold);
            Assert.Equal("Increase Patrols", estate.CurrentProject);
            Assert.Equal(new[] { "Land Clearance", "Expand Storehouse" }, estate.ProjectQueue);
            Assert.Equal(13, estate.ProjectProgress);
            Assert.Equal(250, estate.LastDayIncome);
            Assert.Equal(200, estate.LastDaySales);
            VillageEstateSnapshot village = Assert.Single(decoded.Villages);
            Assert.Equal(7, village.AvailablePlots);
            Assert.Equal(4, village.OtherOwnersPlots);
            Assert.Equal(1, village.OtherOwnersPatrolProjects);
            EstateNotice notice = Assert.Single(decoded.Notices);
            Assert.Equal("Ab", Assert.Single(notice.Variables).Value);
        }

        [Fact]
        public void UnsolicitedUpdateHasNoAnsweredRequestOrSales()
        {
            var update = new EstateUpdate { Estates = { new OwnerEstateSnapshot { SettlementId = "v" } } };

            EstateUpdate decoded = EstateMessageCodec.DecodeUpdate(EstateMessageCodec.Encode(update));

            Assert.Null(decoded.AnsweredRequest);
            Assert.Null(Assert.Single(decoded.Estates).LastDaySales);
            Assert.Null(EstateMessageCodec.DecodeRequest(EstateMessageCodec.Encode(new EstateRequest())).QuotedPrice);
        }

        [Fact]
        public void RejectsAnotherFormatVersion()
        {
            byte[] data = EstateMessageCodec.Encode(new EstateRequest());
            data[0] = EstateMessageCodec.FormatVersion - 1;
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data));
        }

        [Fact]
        public void RejectsAnUpdateDecodedAsARequest()
        {
            byte[] data = EstateMessageCodec.Encode(new EstateUpdate());
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data));
        }

        [Fact]
        public void RejectsTruncatedAndPaddedMessages()
        {
            byte[] data = EstateMessageCodec.Encode(new EstateRequest { SettlementId = "village" });
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data.Take(data.Length - 1).ToArray()));
            var padded = new byte[data.Length + 1];
            data.CopyTo(padded, 0);
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(padded));
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(Array.Empty<byte>()));
        }

        [Fact]
        public void RejectsUnknownRequestKinds()
        {
            byte[] data = EstateMessageCodec.Encode(new EstateRequest());
            data[2] = 200;
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data));
        }

        [Fact]
        public void RejectsHugeListLengths()
        {
            byte[] data = EstateMessageCodec.Encode(new EstateRequest());
            // The prisoner count is the last field: an int32 at the end.
            BitConverter.GetBytes(int.MaxValue).CopyTo(data, data.Length - 4);
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data));
        }

        [Fact]
        public void RejectsMoreWoundedThanTroops()
        {
            var request = new EstateRequest { Prisoners = { new RosterEntry("looter", 1, 1) } };
            byte[] data = EstateMessageCodec.Encode(request);
            // Wounded is the last int32 of the only roster entry, at the end of the message.
            BitConverter.GetBytes(2).CopyTo(data, data.Length - 4);
            Assert.Throws<FormatException>(() => EstateMessageCodec.DecodeRequest(data));
        }
    }
}
