using System.Collections.Generic;
using System.Linq;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// View model for the estate ledger (EstateList.xml): totals for all estates, and one row per
    /// estate where the player owns land, sortable by clicking a column heading.
    /// </summary>
    public class EstateListVM : ViewModel
    {
        // SortButtonWidget states, as CampaignUIHelper.SortState: 0 unsorted, 1 ascending, 2 descending.
        private const int Unsorted = 0, Ascending = 1, Descending = 2;

        // The chosen order is kept while the game runs, so reopening the ledger keeps it.
        private static LedgerColumn _sortColumn = LedgerColumn.Estate;
        private static bool _sortAscending = true;

        private LedgerTotals _totals = new LedgerTotals();

        /// <summary>Builds the rows from all estates where the player owns land.</summary>
        public EstateListVM()
        {
            Estates = new MBBindingList<EstateEntryVM>();
            RefreshEstates();
        }

        internal void StartGuestSync()
        {
            EstateNetwork.GuestEstatesChanged += RefreshEstates;
            EstateNetwork.Request(new EstateRequest { Kind = EstateRequestKind.Refresh });
        }

        public override void OnFinalize()
        {
            EstateNetwork.GuestEstatesChanged -= RefreshEstates;
            base.OnFinalize();
        }

        private void RefreshEstates()
        {
            var rows = AgricultureEstateBehavior.OwnedBy(AgricultureEstateBehavior.LocalOwnerId)
                .Where(land => land.OwnedPlots > 0 || land.OwnedUndevelopedPlots > 0)
                .Select(land => new EstateEntryVM(land))
                .ToList();
            this._totals = EstateLedger.Totals(rows.Select(row => row.Entry));
            this.Fill(rows);
            OnPropertyChanged(nameof(HasEstates));
            OnPropertyChanged(nameof(HasNoEstates));
            OnPropertyChanged(nameof(EstatesTotalText));
            OnPropertyChanged(nameof(LandTotalText));
            OnPropertyChanged(nameof(WorkersTotalText));
            OnPropertyChanged(nameof(StockpileTotalText));
            OnPropertyChanged(nameof(IncomeTotalText));
            OnPropertyChanged(nameof(ProjectsTotalText));
        }

        /// <summary>One row per estate where the player owns any plot, in the chosen order.</summary>
        [DataSourceProperty]
        public MBBindingList<EstateEntryVM> Estates { get; }

        /// <summary>Whether the player owns land anywhere.</summary>
        [DataSourceProperty]
        public bool HasEstates => this._totals.Estates > 0;

        /// <summary>Whether the empty-ledger message shows.</summary>
        [DataSourceProperty]
        public bool HasNoEstates => !this.HasEstates;

        // ---- Texts -------------------------------------------------------------------------------

        [DataSourceProperty]
        public string TitleText => new TextObject("{=agricultureestate_ledger_title}Estate Ledger").ToString();
        [DataSourceProperty]
        public string HintText => new TextObject("{=agricultureestate_ledger_hint}Click an estate to open its Land Management.").ToString();
        [DataSourceProperty]
        public string EmptyText => new TextObject("{=agricultureestate_ledger_empty}You do not own land in any village yet. Buy plots from a village's Land Management to start an estate.").ToString();
        [DataSourceProperty]
        public string CloseString => new TextObject("{=agricultureestate_ui_close}Close").ToString();

        [DataSourceProperty]
        public string EstateHeader => new TextObject("{=agricultureestate_ledger_col_estate}Estate").ToString();
        [DataSourceProperty]
        public string LandHeader => new TextObject("{=agricultureestate_ledger_col_land}Plots").ToString();
        [DataSourceProperty]
        public string WorkersHeader => new TextObject("{=agricultureestate_slaves}Slaves").ToString();
        [DataSourceProperty]
        public string StockpileHeader => new TextObject("{=agricultureestate_stockpile}Stockpile").ToString();
        [DataSourceProperty]
        public string IncomeHeader => new TextObject("{=agricultureestate_last_day_income}Last Day Income").ToString();
        [DataSourceProperty]
        public string IncomeColumnHeader => new TextObject("{=agricultureestate_ledger_col_income}Income").ToString();
        [DataSourceProperty]
        public string ProjectHeader => new TextObject("{=agricultureestate_ledger_col_project}Project").ToString();

        // ---- Totals ------------------------------------------------------------------------------

        [DataSourceProperty]
        public string EstatesTotalLabel => new TextObject("{=agricultureestate_ledger_total_estates}Estates").ToString();
        [DataSourceProperty]
        public string EstatesTotalText => this._totals.Estates.ToString();
        [DataSourceProperty]
        public string LandTotalLabel => new TextObject("{=agricultureestate_ledger_total_plots}Plots").ToString();
        [DataSourceProperty]
        public string LandTotalText => this._totals.OwnedUndevelopedPlots > 0
            ? new TextObject("{=agricultureestate_ledger_total_plots_value}{PLOTS} (+{UNDEVELOPED})")
                .SetTextVariable("PLOTS", this._totals.OwnedPlots)
                .SetTextVariable("UNDEVELOPED", this._totals.OwnedUndevelopedPlots).ToString()
            : this._totals.OwnedPlots.ToString();
        [DataSourceProperty]
        public string WorkersTotalText => $"{this._totals.Workers} / {this._totals.WorkerCapacity}";
        [DataSourceProperty]
        public string StockpileTotalText => $"{this._totals.Stored} / {this._totals.StorageCapacity}";
        [DataSourceProperty]
        public string IncomeTotalText => this._totals.LastDayIncome.ToString();
        [DataSourceProperty]
        public string ProjectsTotalLabel => new TextObject("{=agricultureestate_ledger_total_projects}Projects").ToString();
        [DataSourceProperty]
        public string ProjectsTotalText => this._totals.ActiveProjects.ToString();

        // ---- Sorting -----------------------------------------------------------------------------

        [DataSourceProperty]
        public int EstateSortState => this.StateOf(LedgerColumn.Estate);
        [DataSourceProperty]
        public int LandSortState => this.StateOf(LedgerColumn.Land);
        [DataSourceProperty]
        public int WorkersSortState => this.StateOf(LedgerColumn.Workers);
        [DataSourceProperty]
        public int StockpileSortState => this.StateOf(LedgerColumn.Stockpile);
        [DataSourceProperty]
        public int IncomeSortState => this.StateOf(LedgerColumn.Income);
        [DataSourceProperty]
        public int ProjectSortState => this.StateOf(LedgerColumn.Project);

        [DataSourceProperty]
        public bool IsEstateSortSelected => _sortColumn == LedgerColumn.Estate;
        [DataSourceProperty]
        public bool IsLandSortSelected => _sortColumn == LedgerColumn.Land;
        [DataSourceProperty]
        public bool IsWorkersSortSelected => _sortColumn == LedgerColumn.Workers;
        [DataSourceProperty]
        public bool IsStockpileSortSelected => _sortColumn == LedgerColumn.Stockpile;
        [DataSourceProperty]
        public bool IsIncomeSortSelected => _sortColumn == LedgerColumn.Income;
        [DataSourceProperty]
        public bool IsProjectSortSelected => _sortColumn == LedgerColumn.Project;

        public void ExecuteSortByEstate() => this.SortBy(LedgerColumn.Estate);
        public void ExecuteSortByLand() => this.SortBy(LedgerColumn.Land);
        public void ExecuteSortByWorkers() => this.SortBy(LedgerColumn.Workers);
        public void ExecuteSortByStockpile() => this.SortBy(LedgerColumn.Stockpile);
        public void ExecuteSortByIncome() => this.SortBy(LedgerColumn.Income);
        public void ExecuteSortByProject() => this.SortBy(LedgerColumn.Project);

        /// <summary>Closes the ledger.</summary>
        public void Close() => EstateScreenController.DeleteVMLayer2();

        private int StateOf(LedgerColumn column) =>
            _sortColumn != column ? Unsorted : _sortAscending ? Ascending : Descending;

        /// <summary>Sorts by a column; choosing the sorted column again reverses the order.</summary>
        private void SortBy(LedgerColumn column)
        {
            _sortAscending = _sortColumn == column ? !_sortAscending : EstateLedger.DefaultAscending(column);
            _sortColumn = column;
            this.Fill(this.Estates.ToList());
            foreach (string name in new[] { "Estate", "Land", "Workers", "Stockpile", "Income", "Project" })
            {
                this.OnPropertyChanged(name + "SortState");
                this.OnPropertyChanged("Is" + name + "SortSelected");
            }
        }

        private void Fill(List<EstateEntryVM> rows)
        {
            List<EstateEntryVM> sorted = EstateLedger.Sort(rows, row => row.Entry, _sortColumn, _sortAscending);
            this.Estates.Clear();
            foreach (EstateEntryVM row in sorted)
                this.Estates.Add(row);
        }
    }
}
