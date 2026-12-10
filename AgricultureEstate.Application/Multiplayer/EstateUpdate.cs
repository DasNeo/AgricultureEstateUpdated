using System.Collections.Generic;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>Why the host refused a request before running it, if it did.</summary>
    public enum EstateRequestError : byte
    {
        /// <summary>The request ran; see <see cref="EstateUpdate.Result"/>.</summary>
        None = 0,

        /// <summary>The host doesn't know the sender's hero.</summary>
        UnknownPlayer = 1,

        /// <summary>The settlement doesn't exist or isn't a village.</summary>
        UnknownVillage = 2,

        /// <summary>The request was malformed or asked for something not allowed.</summary>
        InvalidRequest = 3,

        PrisonersChanged = 4,
        PartyPrisonerCapacityExceeded = 5,
        PriceChanged = 6,
        StockpileChanged = 7,
        EstatePrisonerCapacityExceeded = 8
    }

    /// <summary>
    /// What the host sends a Coop guest: all of their estates, the shared state of the villages they
    /// hold land in (and of the village they asked about), the result of their last request, and any
    /// news from the simulation.
    /// </summary>
    public sealed class EstateUpdate
    {
        /// <summary>The request this answers; null for an update the host sent on its own.</summary>
        public EstateRequestKind? AnsweredRequest { get; set; }

        /// <summary>Why the request was refused before it ran; <see cref="EstateRequestError.None"/> if it ran.</summary>
        public EstateRequestError Error { get; set; }

        /// <summary>The result of the request if it ran.</summary>
        public EstateCommandResult Result { get; set; }

        /// <summary>Current plot and project prices configured on the host.</summary>
        public EstatePrices Prices { get; set; } = new EstatePrices();

        /// <summary>Whether this owner receives the host's Contractors discount.</summary>
        public bool HasContractors { get; set; }

        /// <summary>Every estate the player holds, complete: estates missing here are gone.</summary>
        public List<OwnerEstateSnapshot> Estates { get; set; } = new List<OwnerEstateSnapshot>();

        /// <summary>The shared state of each village in <see cref="Estates"/>, plus the one asked about.</summary>
        public List<VillageEstateSnapshot> Villages { get; set; } = new List<VillageEstateSnapshot>();

        /// <summary>Messages for the player, as localizable templates.</summary>
        public List<EstateNotice> Notices { get; set; } = new List<EstateNotice>();
    }

    /// <summary>A village's estate state shared by every owner there.</summary>
    public sealed class VillageEstateSnapshot
    {
        /// <summary>The village settlement's string ID.</summary>
        public string SettlementId { get; set; } = "";

        /// <summary>Developed plots for sale.</summary>
        public int AvailablePlots { get; set; }

        /// <summary>Undeveloped plots for sale.</summary>
        public int AvailableUndevelopedPlots { get; set; }

        /// <summary>Completed Increase Patrols upgrades.</summary>
        public int PatrolLevel { get; set; }

        /// <summary>The developed-plot setting the village's availability is based on.</summary>
        public int StartingDevelopedPlots { get; set; }

        /// <summary>Developed plots held by the village's other owners.</summary>
        public int OtherOwnersPlots { get; set; }

        /// <summary>Increase Patrols projects running or queued by the village's other owners.</summary>
        public int OtherOwnersPatrolProjects { get; set; }
    }

    /// <summary>One owner's estate in one village.</summary>
    public sealed class OwnerEstateSnapshot
    {
        /// <summary>The village settlement's string ID.</summary>
        public string SettlementId { get; set; } = "";

        /// <summary>Developed plots owned.</summary>
        public int OwnedPlots { get; set; }

        /// <summary>Undeveloped plots owned.</summary>
        public int OwnedUndevelopedPlots { get; set; }

        /// <summary>Prisoners working the estate, by character ID.</summary>
        public List<RosterEntry> Prisoners { get; set; } = new List<RosterEntry>();

        /// <summary>Stockpiled goods, by item ID.</summary>
        public List<RosterEntry> Stockpile { get; set; } = new List<RosterEntry>();

        /// <summary>Stockpile capacity.</summary>
        public int StorageCapacity { get; set; }

        /// <summary>Whether goods are sold to the village market.</summary>
        public bool SellToMarket { get; set; }

        /// <summary>Whether the estate buys prisoners automatically.</summary>
        public bool BuySlaves { get; set; }

        /// <summary>Market sales collected since the last daily tick.</summary>
        public int Gold { get; set; }

        /// <summary>The running project.</summary>
        public string CurrentProject { get; set; } = "";

        /// <summary>Queued projects, in order.</summary>
        public List<string> ProjectQueue { get; set; } = new List<string>();

        /// <summary>Hours of work done on the running project.</summary>
        public int ProjectProgress { get; set; }

        /// <summary>Yesterday's income.</summary>
        public int LastDayIncome { get; set; }

        /// <summary>Production sales at the last daily tick, if known.</summary>
        public int? LastDaySales { get; set; }
    }

    /// <summary>
    /// A message for a player: a localization template (<c>{=id}Fallback {NAME}</c>) and its variables,
    /// rendered on the player's machine in their language.
    /// </summary>
    public sealed class EstateNotice
    {
        /// <summary>Creates a notice.</summary>
        public EstateNotice(string template, IReadOnlyList<KeyValuePair<string, string>> variables)
        {
            Template = template;
            Variables = variables;
        }

        /// <summary>The localization template.</summary>
        public string Template { get; }

        /// <summary>Variables to set in the template.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Variables { get; }
    }
}
