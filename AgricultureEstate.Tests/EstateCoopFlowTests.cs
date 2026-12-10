using System;
using System.Collections.Generic;
using AgricultureEstate.Application;
using AgricultureEstate.Application.Multiplayer;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class EstateCoopFlowTests
    {
        private static readonly RosterEntry[] None = Array.Empty<RosterEntry>();

        [Theory]
        [InlineData(2, 1)] // automatic purchase
        [InlineData(0, 0)] // escape
        [InlineData(1, 0)] // healing
        public void UnchangedScreenCannotOverwriteAnEstateChangedOnTheHost(int count, int wounded)
        {
            var original = new[] { new RosterEntry("looter", 1, 1) };
            RosterEntry[] current = count == 0 ? None : new[] { new RosterEntry("looter", count, wounded) };
            var result = EstatePrisonerEdit.Plan(original, current, original, None, 10, 10, out var changes);

            Assert.Equal(EstateRequestError.PrisonersChanged, result);
            Assert.Empty(changes);
        }

        [Fact]
        public void TransfersOnlyTheRequestedPrisonersAndRejectsAnAlreadyAppliedEdit()
        {
            var original = new[] { new RosterEntry("looter", 4, 1), new RosterEntry("raider", 1) };
            var desired = new[] { new RosterEntry("raider", 2, 1), new RosterEntry("looter", 2, 1) };
            var party = new[] { new RosterEntry("raider", 3, 1) };
            var result = EstatePrisonerEdit.Plan(original, original, desired, party, 10, 10, out var changes);

            Assert.Equal(EstateRequestError.None, result);
            Assert.Equal(new[] { ("looter", -2, 0), ("raider", 1, 1) }, changes);
            result = EstatePrisonerEdit.Plan(original, desired, desired, party, 10, 10, out changes);
            Assert.Equal(EstateRequestError.PrisonersChanged, result);
            Assert.Empty(changes);
        }

        [Fact]
        public void ValidatesEveryPrisonerBeforeChangingEitherRoster()
        {
            var desired = new[] { new RosterEntry("looter", 1), new RosterEntry("raider", 1, 1) };
            var party = new[] { new RosterEntry("looter", 1), new RosterEntry("raider", 1) };
            var result = EstatePrisonerEdit.Plan(None, None, desired, party, 10, 10, out var changes);

            Assert.Equal(EstateRequestError.PrisonersChanged, result);
            Assert.Empty(changes);
        }

        [Fact]
        public void RefusesPrisonerWithdrawalsWhenThePartyWouldOverflow()
        {
            var estate = new[] { new RosterEntry("looter", 3) };
            var party = new[] { new RosterEntry("raider", 9) };
            var result = EstatePrisonerEdit.Plan(estate, estate, None, party, 10, 10, out var changes);

            Assert.Equal(EstateRequestError.PartyPrisonerCapacityExceeded, result);
            Assert.Empty(changes);
        }

        [Fact]
        public void RefusesPrisonerDepositsWhenTheEstateWouldOverflow()
        {
            var party = new[] { new RosterEntry("looter", 11) };

            var result = EstatePrisonerEdit.Plan(None, None, party, party, 10, 20, out var changes);

            Assert.Equal(EstateRequestError.EstatePrisonerCapacityExceeded, result);
            Assert.Empty(changes);
        }

        [Fact]
        public void SharedVillageChangesReachOwnersAndVisitorsButNotOtherGuests()
        {
            var watches = new EstateVillageWatches();
            watches.Set("visitor", "village-a");
            watches.Set("other-view", "village-b");
            watches.Set("offline", "village-a");
            var connected = new[] { "owner", "visitor", "other-view", "elsewhere" };
            var changed = new HashSet<string> { "village-a" };

            Assert.Equal(new[] { "owner", "visitor" },
                watches.Recipients(connected, changed, guest => guest == "owner"));
            Assert.Null(watches.VillageOf("offline"));

            watches.Set("visitor", "village-b");
            Assert.Equal(new[] { "owner" }, watches.Recipients(connected, changed, guest => guest == "owner"));
            watches.Set("other-view", "");
            Assert.Null(watches.VillageOf("other-view"));
        }

        [Fact]
        public void GuestMustQuoteTheCurrentHostPriceIncludingThePerkDiscount()
        {
            var request = new EstateRequest { Kind = EstateRequestKind.StartProject };
            var hostPrices = new EstatePrices { ProjectCost = 1000 };

            Assert.False(request.AcceptsPrice(hostPrices, contractors: true));
            request.QuotedPrice = request.PriceAt(hostPrices, contractors: true);
            Assert.Equal(850, request.QuotedPrice);
            Assert.True(request.AcceptsPrice(hostPrices, contractors: true));
            Assert.False(request.AcceptsPrice(hostPrices, contractors: false));
            hostPrices.ProjectCost = 2000;
            Assert.False(request.AcceptsPrice(hostPrices, contractors: true));
        }

        [Fact]
        public void StockpileSelectionCanSpanStacksWithoutTakingOtherGoods()
        {
            var stockpile = new[] { new RosterEntry("grain", 4), new RosterEntry("fish", 5), new RosterEntry("grain", 3) };

            Assert.Equal(EstateRequestError.None,
                EstateStockpileWithdrawal.Plan(stockpile, new[] { new RosterEntry("grain", 6) }, out var selected));
            Assert.Equal(new[] { (0, 4), (2, 2) }, selected);

            Assert.Equal(EstateRequestError.None, EstateStockpileWithdrawal.Plan(stockpile, None, out var all));
            Assert.Equal(new[] { (0, 4), (1, 5), (2, 3) }, all);
        }

        [Fact]
        public void StaleStockpileSelectionMovesNothing()
        {
            var stockpile = new[] { new RosterEntry("grain", 4), new RosterEntry("fish", 5) };
            var selected = new[] { new RosterEntry("grain", 4), new RosterEntry("fish", 6) };

            Assert.Equal(EstateRequestError.StockpileChanged, EstateStockpileWithdrawal.Plan(stockpile, selected, out var moves));
            Assert.Empty(moves);
        }
    }
}
