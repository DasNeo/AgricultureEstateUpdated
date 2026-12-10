using AgricultureEstate.Domain;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>One estate row of the ledger (EstateTuple.xml). Clicking it opens that estate's Land Management.</summary>
    public class EstateEntryVM : ViewModel
    {
        /// <summary>Inner width of the workers and stockpile bars in EstateTuple.xml.</summary>
        private const float CapacityBarWidth = 148f;

        /// <summary>Inner width of the project bar in EstateTuple.xml.</summary>
        private const float ProjectBarWidth = 188f;

        private readonly OwnerEstate _village_land;

        /// <summary>Creates the row for an estate.</summary>
        public EstateEntryVM(OwnerEstate land)
        {
            this._village_land = land;
            this.Entry = CreateEntry(land);
        }

        /// <summary>The estate's figures, used for sorting and totals.</summary>
        public LedgerEntry Entry { get; }

        /// <summary>Reads an estate's figures from the game.</summary>
        internal static LedgerEntry CreateEntry(OwnerEstate land)
        {
            bool hasProject = land.CurrentProject != EstateProjects.None;
            return new LedgerEntry
            {
                Name = land.Village?.Name?.ToString() ?? "",
                OwnedPlots = land.OwnedPlots,
                OwnedUndevelopedPlots = land.OwnedUndevelopedPlots,
                Workers = land.Prisoners.TotalManCount,
                WorkerCapacity = EstateLedger.WorkerCapacity(land.OwnedPlots),
                Stored = EstateOutput.CountStored(land),
                StorageCapacity = land.StorageCapacity,
                LastDayIncome = land.LastDayIncome,
                HasProject = hasProject,
                ProjectProgress = hasProject ? land.ProjectProgress : 0,
                QueuedProjects = land.ProjectQueue?.Count ?? 0
            };
        }

        /// <summary>Village name.</summary>
        [DataSourceProperty]
        public string Name => this.Entry.Name;

        /// <summary>The village's main good.</summary>
        [DataSourceProperty]
        public string ProductionText => this._village_land.Village?.VillageType?.PrimaryProduction?.Name?.ToString() ?? "";

        /// <summary>Thumbnail picture for the village's culture, the same one Land Management shows.</summary>
        [DataSourceProperty]
        public string SettlementImageID => LandManagementVM.VillageImageFor(this._village_land);

        /// <summary>Owned developed plots.</summary>
        [DataSourceProperty]
        public string PlotsText => this.Entry.OwnedPlots.ToString();

        /// <summary>"+4 undeveloped", or empty when the estate has none.</summary>
        [DataSourceProperty]
        public string UndevelopedText => this.Entry.OwnedUndevelopedPlots <= 0
            ? ""
            : new TextObject("{=agricultureestate_ledger_undeveloped_count}+{COUNT} undeveloped")
                .SetTextVariable("COUNT", this.Entry.OwnedUndevelopedPlots).ToString();

        /// <summary>Slaves over capacity, "37 / 120".</summary>
        [DataSourceProperty]
        public string WorkersText => $"{this.Entry.Workers} / {this.Entry.WorkerCapacity}";

        /// <summary>Fill width of the workers bar.</summary>
        [DataSourceProperty]
        public float WorkersFillWidth => CapacityBarWidth * EstateLedger.Ratio(this.Entry.Workers, this.Entry.WorkerCapacity);

        /// <summary>Stored goods over capacity, "210 / 500".</summary>
        [DataSourceProperty]
        public string StockpileText => $"{this.Entry.Stored} / {this.Entry.StorageCapacity}";

        /// <summary>Fill width of the stockpile bar.</summary>
        [DataSourceProperty]
        public float StockpileFillWidth => CapacityBarWidth * EstateLedger.Ratio(this.Entry.Stored, this.Entry.StorageCapacity);

        /// <summary>Whether the estate sells its production to the village market.</summary>
        [DataSourceProperty]
        public bool SellsToMarket => this._village_land.SellToMarket;

        /// <summary>Yesterday's income.</summary>
        [DataSourceProperty]
        public string IncomeText => this.Entry.LastDayIncome.ToString();

        /// <summary>Whether a project is running.</summary>
        [DataSourceProperty]
        public bool HasProject => this.Entry.HasProject;

        /// <summary>Running project's name, or "Idle".</summary>
        [DataSourceProperty]
        public string ProjectText => this.Entry.HasProject
            ? this._village_land.CurrentProjectL18N.ToString()
            : new TextObject("{=agricultureestate_ledger_idle}Idle").ToString();

        /// <summary>Fill width of the project bar.</summary>
        [DataSourceProperty]
        public float ProjectFillWidth => ProjectBarWidth * EstateLedger.Ratio(this.Entry.ProjectProgress, EstateConfiguration.ProjectDurationHours);

        /// <summary>Days left on the running project and queued projects, e.g. "6 days left · 2 queued".</summary>
        [DataSourceProperty]
        public string ProjectDetailText
        {
            get
            {
                string queued = this.Entry.QueuedProjects <= 0
                    ? ""
                    : new TextObject("{=agricultureestate_ledger_queued}{COUNT} queued")
                        .SetTextVariable("COUNT", this.Entry.QueuedProjects).ToString();
                if (!this.Entry.HasProject)
                    return queued;
                int daysLeft = EstateLedger.DaysLeft(this.Entry.ProjectProgress, EstateConfiguration.ProjectDurationHours);
                string left = daysLeft <= 1
                    ? new TextObject("{=agricultureestate_ledger_day_left}1 day left").ToString()
                    : new TextObject("{=agricultureestate_ledger_days_left}{DAYS} days left").SetTextVariable("DAYS", daysLeft).ToString();
                return queued.Length == 0 ? left : left + ", " + queued;
            }
        }

        /// <summary>Closes the ledger and opens Land Management for this estate.</summary>
        public void ExecuteOpen()
        {
            EstateScreenController.DeleteVMLayer();
            EstateScreenController.DeleteVMLayer2();
            EstateScreenController.CreateVMLayer(this._village_land);
        }
    }
}
