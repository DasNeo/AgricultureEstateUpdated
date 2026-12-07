namespace AgricultureEstate.Application
{
    /// <summary>
    /// Outcome of an <see cref="EstateManagement"/> command. Anything other than
    /// <see cref="Success"/> means nothing was changed and no gold moved.
    /// </summary>
    public enum EstateCommandResult
    {
        /// <summary>The command was applied.</summary>
        Success,

        /// <summary>The player cannot afford the price or project cost.</summary>
        NotEnoughGold,

        /// <summary>The village has no plots of the requested kind left to buy.</summary>
        NoAvailablePlots,

        /// <summary>The player owns no plots of the requested kind to sell.</summary>
        NoOwnedPlots,

        /// <summary>Selling the developed plot would leave more prisoners than the remaining plots hold.</summary>
        PrisonerCapacityExceeded,

        /// <summary>Every owned undeveloped plot is reserved by a running or queued Land Clearance.</summary>
        LandReservedForClearance,

        /// <summary>The project queue is at its Steward-based limit.</summary>
        QueueFull,

        /// <summary>No owned undeveloped plot is left for another Land Clearance.</summary>
        NotEnoughUndevelopedPlots,

        /// <summary>Patrols are already at, or queued up to, the maximum level.</summary>
        MaximumPatrolLevel,

        /// <summary>The project identifier is not one of the <c>EstateProjects</c> values.</summary>
        InvalidProject
    }
}
