using System;
using System.Collections.Generic;
using System.Linq;

namespace AgricultureEstate.Domain
{
    /// <summary>The ledger columns the player can sort by.</summary>
    public enum LedgerColumn
    {
        /// <summary>Village name.</summary>
        Estate,
        /// <summary>Owned developed plots, then undeveloped plots.</summary>
        Land,
        /// <summary>Slaves working the estate.</summary>
        Workers,
        /// <summary>Goods in the stockpile.</summary>
        Stockpile,
        /// <summary>Yesterday's income.</summary>
        Income,
        /// <summary>The running project's progress; idle estates last.</summary>
        Project
    }

    /// <summary>One estate's figures as the ledger shows them, independent of the game.</summary>
    public sealed class LedgerEntry
    {
        /// <summary>Village name, as displayed.</summary>
        public string Name { get; set; } = "";
        /// <summary>Owned developed plots.</summary>
        public int OwnedPlots { get; set; }
        /// <summary>Owned undeveloped plots.</summary>
        public int OwnedUndevelopedPlots { get; set; }
        /// <summary>Slaves working the estate.</summary>
        public int Workers { get; set; }
        /// <summary>How many slaves the estate can hold.</summary>
        public int WorkerCapacity { get; set; }
        /// <summary>Goods in the stockpile.</summary>
        public int Stored { get; set; }
        /// <summary>Stockpile capacity.</summary>
        public int StorageCapacity { get; set; }
        /// <summary>Yesterday's income: production sales plus rent.</summary>
        public int LastDayIncome { get; set; }
        /// <summary>Whether a project is running.</summary>
        public bool HasProject { get; set; }
        /// <summary>Hours the running project has progressed.</summary>
        public int ProjectProgress { get; set; }
        /// <summary>Projects waiting after the running one.</summary>
        public int QueuedProjects { get; set; }
    }

    /// <summary>Totals across all ledger entries, shown above the table.</summary>
    public sealed class LedgerTotals
    {
        /// <summary>Number of estates.</summary>
        public int Estates { get; set; }
        /// <summary>Owned developed plots.</summary>
        public int OwnedPlots { get; set; }
        /// <summary>Owned undeveloped plots.</summary>
        public int OwnedUndevelopedPlots { get; set; }
        /// <summary>Slaves working all estates.</summary>
        public int Workers { get; set; }
        /// <summary>Slave capacity of all estates.</summary>
        public int WorkerCapacity { get; set; }
        /// <summary>Goods in all stockpiles.</summary>
        public int Stored { get; set; }
        /// <summary>Capacity of all stockpiles.</summary>
        public int StorageCapacity { get; set; }
        /// <summary>Yesterday's income of all estates.</summary>
        public int LastDayIncome { get; set; }
        /// <summary>Estates with a running project.</summary>
        public int ActiveProjects { get; set; }
    }

    /// <summary>Rules for the estate ledger: totals, fill ratios and sorting.</summary>
    public static class EstateLedger
    {
        /// <summary>Slaves one developed plot can hold.</summary>
        public const int WorkersPerPlot = 10;

        /// <summary>Returns the slave capacity for a number of developed plots.</summary>
        public static int WorkerCapacity(int ownedPlots) => Math.Max(0, ownedPlots) * WorkersPerPlot;

        /// <summary>Returns <paramref name="value"/>/<paramref name="maximum"/> clamped to 0–1; 0 when the maximum is not positive.</summary>
        public static float Ratio(int value, int maximum) =>
            maximum <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (float)value / maximum));

        /// <summary>Whole days until a project finishes, rounded up; 0 once it is done.</summary>
        /// <param name="progressHours">Hours the project has run.</param>
        /// <param name="durationHours">Hours a project takes.</param>
        public static int DaysLeft(int progressHours, int durationHours) =>
            (Math.Max(0, durationHours - progressHours) + 23) / 24;

        /// <summary>Adds up all entries.</summary>
        public static LedgerTotals Totals(IEnumerable<LedgerEntry> entries)
        {
            var totals = new LedgerTotals();
            foreach (LedgerEntry entry in entries)
            {
                totals.Estates++;
                totals.OwnedPlots += entry.OwnedPlots;
                totals.OwnedUndevelopedPlots += entry.OwnedUndevelopedPlots;
                totals.Workers += entry.Workers;
                totals.WorkerCapacity += entry.WorkerCapacity;
                totals.Stored += entry.Stored;
                totals.StorageCapacity += entry.StorageCapacity;
                totals.LastDayIncome += entry.LastDayIncome;
                if (entry.HasProject)
                    totals.ActiveProjects++;
            }
            return totals;
        }

        /// <summary>
        /// The direction a column sorts in when first chosen: names A–Z, figures largest first.
        /// </summary>
        public static bool DefaultAscending(LedgerColumn column) => column == LedgerColumn.Estate;

        /// <summary>
        /// Returns the entries ordered by <paramref name="column"/>. Ties are broken by name so the
        /// order is stable. Idle estates always sort after estates with a project.
        /// </summary>
        public static List<T> Sort<T>(IEnumerable<T> items, Func<T, LedgerEntry> entryOf, LedgerColumn column, bool ascending)
        {
            List<T> list = items.ToList();
            list.Sort((x, y) =>
            {
                LedgerEntry a = entryOf(x), b = entryOf(y);
                if (column == LedgerColumn.Project && a.HasProject != b.HasProject)
                    return a.HasProject ? -1 : 1;
                int result = Compare(a, b, column);
                if (!ascending)
                    result = -result;
                return result != 0 ? result : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        private static int Compare(LedgerEntry a, LedgerEntry b, LedgerColumn column)
        {
            switch (column)
            {
                case LedgerColumn.Estate:
                    return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                case LedgerColumn.Land:
                    int plots = a.OwnedPlots.CompareTo(b.OwnedPlots);
                    return plots != 0 ? plots : a.OwnedUndevelopedPlots.CompareTo(b.OwnedUndevelopedPlots);
                case LedgerColumn.Workers:
                    return a.Workers.CompareTo(b.Workers);
                case LedgerColumn.Stockpile:
                    return a.Stored.CompareTo(b.Stored);
                case LedgerColumn.Income:
                    return a.LastDayIncome.CompareTo(b.LastDayIncome);
                case LedgerColumn.Project:
                    int progress = a.ProjectProgress.CompareTo(b.ProjectProgress);
                    return progress != 0 ? progress : a.QueuedProjects.CompareTo(b.QueuedProjects);
                default:
                    return 0;
            }
        }
    }
}
