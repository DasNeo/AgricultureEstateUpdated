using AgricultureEstate.Domain;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>One row of the estate ledger (EstateTuple.xml): an estate's figures, or the column headings when it is the title row.</summary>
    public class EstateEntryVM : ViewModel
    {
        /// <summary>The estate shown; null for the title row.</summary>
        public VillageLand? _village_land;
        private bool _is_title;

        /// <summary>Creates a ledger row for an estate, or the heading row when Title is true.</summary>
        public EstateEntryVM(VillageLand? land, bool Title)
        {
            this._village_land = land;
            this._is_title = Title;
        }

        /// <summary>Village name, or the column heading.</summary>
        public string Name => this._is_title ? new TextObject("{=agricultureestate_estate_village}Village").ToString() : (this._village_land?.Village?.Name ?? new TextObject("")).ToString();

        /// <summary>Owned developed plots, or the column heading.</summary>
        public string OwnedPlots => this._is_title ? new TextObject("{=agricultureestate_owned_plots}Owned Plots").ToString() : this._village_land?.OwnedPlots.ToString() ?? new TextObject("").ToString();

        /// <summary>Owned undeveloped plots, or the column heading.</summary>
        public string OwnedUndevelopedPlots => this._is_title ? new TextObject("{=agricultureestate_owned_undev_plots}Owned Undeveloped Plots").ToString() : this._village_land?.OwnedUndevelopedPlots.ToString() ?? new TextObject("").ToString();

        /// <summary>Yesterday's income, or the column heading.</summary>
        public string LastDayIncome => this._is_title ? new TextObject("{=agricultureestate_last_day_income}Last Day Income").ToString() : this._village_land?.LastDayIncome.ToString() ?? new TextObject("").ToString();

        /// <summary>Prisoners over capacity ("12/30"), or the column heading.</summary>
        public string Slaves
        {
            get
            {
                if (this._is_title)
                    return new TextObject("{=agricultureestate_slaves}Slaves").ToString();
                int num = this._village_land?.Prisoners.TotalManCount ?? 0;
                string str1 = num.ToString();
                num = (this._village_land?.OwnedPlots ?? 0) * 10;
                string str2 = num.ToString();
                return str1 + "/" + str2;
            }
        }

        /// <summary>Stockpiled goods over capacity, or the column heading.</summary>
        public string Stockpile
        {
            get
            {
                if (this._is_title)
                    return new TextObject("{=agricultureestate_stockpile}Stockpile").ToString();
                int num = 0;
                if (_village_land is not null)
                {
                    foreach (ItemRosterElement itemRosterElement in _village_land.Stockpile)
                        num += itemRosterElement.Amount;
                }
                return num.ToString() + "/" + this._village_land?.StorageCapacity.ToString();
            }
        }

        /// <summary>The village's main good, or the column heading.</summary>
        public string PrimaryProduction => this._is_title ? new TextObject("{=agricultureestate_primary_production}Primary Production").ToString() : (_village_land?.Village?.VillageType.PrimaryProduction.Name ?? new TextObject("")).ToString();

        /// <summary>The running project, or the column heading.</summary>
        public string CurrentProject => this._is_title ? new TextObject("{=agricultureestate_current_project}Current Project").ToString() : _village_land?.CurrentProjectL18N.ToString() ?? "";

        /// <summary>Hours done over the project duration, or the column heading.</summary>
        public string CurrentProjectProgress => this._is_title ? new TextObject("{=agricultureestate_current_project_progress}Current Project Progress").ToString()             : this._village_land is null || this._village_land.CurrentProject == EstateProjects.None
                ? "0/0"
                : this._village_land.ProjectProgress.ToString() + "/" + EstateConfiguration.ProjectDurationHours;

        /// <summary>Closes the ledger and opens Land Management for this estate.</summary>
        public void Click()
        {
            EstateScreenController.DeleteVMLayer();
            EstateScreenController.DeleteVMLayer2();
            EstateScreenController.CreateVMLayer(this._village_land);
            //Campaign.Current.EncyclopediaManager.GoToLink(_village_land?.Village?.Settlement.EncyclopediaLink);
        }
    }
}
