using System.Collections.Generic;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>What a player asks the host to do with one of their estates.</summary>
    public enum EstateRequestKind : byte
    {
        /// <summary>Send me my estates (and the requested village's shared state); changes nothing.</summary>
        Refresh = 0,

        /// <summary>Buy one plot; <see cref="EstateRequest.Undeveloped"/> picks the kind.</summary>
        BuyPlot = 1,

        /// <summary>Sell one plot; <see cref="EstateRequest.Undeveloped"/> picks the kind.</summary>
        SellPlot = 2,

        /// <summary>Pay for <see cref="EstateRequest.Project"/> and start or queue it.</summary>
        StartProject = 3,

        /// <summary>Cancel the running project without a refund.</summary>
        CancelProject = 4,

        /// <summary>Set selling to market to <see cref="EstateRequest.Value"/>.</summary>
        SetSellToMarket = 5,

        /// <summary>Set automatic prisoner buying to <see cref="EstateRequest.Value"/>.</summary>
        SetBuySlaves = 6,

        /// <summary>Move as many eligible prisoners as fit from the player's party into the estate.</summary>
        DepositPrisoners = 7,

        /// <summary>
        /// Make the estate's prisoners <see cref="EstateRequest.Prisoners"/>, moving the difference
        /// between the estate and the player's party (the party screen's result).
        /// </summary>
        SetPrisoners = 8,

        /// <summary>Move every stockpiled good into the player's party inventory.</summary>
        WithdrawStockpile = 9
    }

    /// <summary>
    /// One player's request about one estate, sent by a Coop guest to the host. The host decides who
    /// sent it from the connection, never from the request, and checks every rule again.
    /// </summary>
    public sealed class EstateRequest
    {
        /// <summary>What to do.</summary>
        public EstateRequestKind Kind { get; set; }

        /// <summary>
        /// The village settlement's string ID. Empty for <see cref="EstateRequestKind.Refresh"/> without a
        /// village, and for toggles applied to all estates.
        /// </summary>
        public string SettlementId { get; set; } = "";

        /// <summary>For plot trades: an undeveloped plot instead of a developed one.</summary>
        public bool Undeveloped { get; set; }

        /// <summary>For <see cref="EstateRequestKind.StartProject"/>: one of the <c>EstateProjects</c> identifiers.</summary>
        public string Project { get; set; } = "";

        /// <summary>For toggles: the new value.</summary>
        public bool Value { get; set; }

        /// <summary>For toggles: apply to every estate of the player instead of one.</summary>
        public bool AllEstates { get; set; }

        /// <summary>For <see cref="EstateRequestKind.SetPrisoners"/>: the estate's prisoners as they should be.</summary>
        public List<RosterEntry> Prisoners { get; set; } = new List<RosterEntry>();
    }

    /// <summary>One troop or item kind in a roster, by its game object string ID.</summary>
    public sealed class RosterEntry
    {
        /// <summary>Creates an entry.</summary>
        public RosterEntry(string id, int count, int wounded = 0)
        {
            Id = id;
            Count = count;
            Wounded = wounded;
        }

        /// <summary>The character's or item's string ID.</summary>
        public string Id { get; }

        /// <summary>How many.</summary>
        public int Count { get; }

        /// <summary>How many of <see cref="Count"/> are wounded; always 0 for items.</summary>
        public int Wounded { get; }
    }
}
