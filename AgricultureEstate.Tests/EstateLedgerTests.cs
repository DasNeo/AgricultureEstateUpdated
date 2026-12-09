using System.Linq;
using AgricultureEstate.Domain;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class EstateLedgerTests
    {
        private static LedgerEntry Entry(string name, int plots = 0, int undeveloped = 0, int workers = 0, int stored = 0,
            int income = 0, bool project = false, int progress = 0, int queued = 0) => new LedgerEntry
        {
            Name = name,
            OwnedPlots = plots,
            OwnedUndevelopedPlots = undeveloped,
            Workers = workers,
            WorkerCapacity = EstateLedger.WorkerCapacity(plots),
            Stored = stored,
            StorageCapacity = 500,
            LastDayIncome = income,
            HasProject = project,
            ProjectProgress = progress,
            QueuedProjects = queued
        };

        private static string[] Names(LedgerColumn column, bool ascending, params LedgerEntry[] entries) =>
            EstateLedger.Sort(entries, e => e, column, ascending).Select(e => e.Name).ToArray();

        [Fact]
        public void TotalsAddUpEveryEstate()
        {
            LedgerTotals totals = EstateLedger.Totals(new[]
            {
                Entry("A", plots: 3, undeveloped: 1, workers: 20, stored: 100, income: 50, project: true),
                Entry("B", plots: 2, workers: 5, stored: 10, income: 7)
            });

            Assert.Equal(2, totals.Estates);
            Assert.Equal(5, totals.OwnedPlots);
            Assert.Equal(1, totals.OwnedUndevelopedPlots);
            Assert.Equal(25, totals.Workers);
            Assert.Equal(50, totals.WorkerCapacity);
            Assert.Equal(110, totals.Stored);
            Assert.Equal(1000, totals.StorageCapacity);
            Assert.Equal(57, totals.LastDayIncome);
            Assert.Equal(1, totals.ActiveProjects);
        }

        [Fact]
        public void TotalsOfNoEstatesAreZero()
        {
            LedgerTotals totals = EstateLedger.Totals(new LedgerEntry[0]);
            Assert.Equal(0, totals.Estates);
            Assert.Equal(0, totals.WorkerCapacity);
        }

        [Theory]
        [InlineData(0, 0, 0f)]
        [InlineData(5, 0, 0f)] // No capacity: an empty bar, not a division by zero.
        [InlineData(25, 100, 0.25f)]
        [InlineData(150, 100, 1f)] // Over capacity is shown as full.
        [InlineData(-3, 100, 0f)]
        public void RatioIsClampedToTheBar(int value, int maximum, float expected) =>
            Assert.Equal(expected, EstateLedger.Ratio(value, maximum), 3);

        [Theory]
        [InlineData(0, 240, 10)]
        [InlineData(1, 240, 10)] // Partial days round up.
        [InlineData(217, 240, 1)]
        [InlineData(240, 240, 0)]
        [InlineData(300, 240, 0)]
        public void DaysLeftRoundsUp(int progress, int duration, int expected) =>
            Assert.Equal(expected, EstateLedger.DaysLeft(progress, duration));

        [Fact]
        public void NamesSortAlphabeticallyAndReverse()
        {
            var a = Entry("Akkalat");
            var b = Entry("baltakhand");
            var c = Entry("Car");
            Assert.Equal(new[] { "Akkalat", "baltakhand", "Car" }, Names(LedgerColumn.Estate, true, c, a, b));
            Assert.Equal(new[] { "Car", "baltakhand", "Akkalat" }, Names(LedgerColumn.Estate, false, c, a, b));
        }

        [Fact]
        public void FiguresSortLargestFirstByDefaultWithNameAsTieBreak()
        {
            Assert.True(EstateLedger.DefaultAscending(LedgerColumn.Estate));
            Assert.False(EstateLedger.DefaultAscending(LedgerColumn.Income));

            string[] names = Names(LedgerColumn.Income, false,
                Entry("B", income: 100), Entry("C", income: 900), Entry("A", income: 100));
            Assert.Equal(new[] { "C", "A", "B" }, names);
        }

        [Fact]
        public void LandSortsByDevelopedThenUndevelopedPlots()
        {
            string[] names = Names(LedgerColumn.Land, false,
                Entry("A", plots: 2, undeveloped: 5), Entry("B", plots: 3), Entry("C", plots: 2, undeveloped: 9));
            Assert.Equal(new[] { "B", "C", "A" }, names);
        }

        [Fact]
        public void IdleEstatesSortLastInEitherDirection()
        {
            var idle = Entry("Idle");
            var early = Entry("Early", project: true, progress: 10);
            var late = Entry("Late", project: true, progress: 200);

            Assert.Equal(new[] { "Late", "Early", "Idle" }, Names(LedgerColumn.Project, false, idle, early, late));
            Assert.Equal(new[] { "Early", "Late", "Idle" }, Names(LedgerColumn.Project, true, idle, early, late));
        }

        [Fact]
        public void WorkerCapacityIsTenPerDevelopedPlot()
        {
            Assert.Equal(120, EstateLedger.WorkerCapacity(12));
            Assert.Equal(0, EstateLedger.WorkerCapacity(-1));
        }
    }
}
