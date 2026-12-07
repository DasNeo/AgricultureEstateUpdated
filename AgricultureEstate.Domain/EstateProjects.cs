namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Estate upgrade project identifiers and the rules for finishing them.
    /// </summary>
    public static class EstateProjects
    {
        // Keep these identifiers stable: existing saves contain these strings.

        /// <summary>No project is running.</summary>
        public const string None = "None";

        /// <summary>Converts one owned undeveloped plot into a developed plot.</summary>
        public const string LandClearance = "Land Clearance";

        /// <summary>Raises the patrol level, lowering prisoner escape and revolt risk.</summary>
        public const string IncreasePatrols = "Increase Patrols";

        /// <summary>Adds 500 stockpile capacity.</summary>
        public const string ExpandStorehouse = "Expand Storehouse";

        /// <summary>The highest patrol level Increase Patrols can reach.</summary>
        public const int MaximumPatrolLevel = 8;

        /// <summary>
        /// Advances the current project by one hour. When it reaches <paramref name="durationHours"/>,
        /// applies its effect and starts the next queued project.
        /// </summary>
        /// <param name="estate">The estate to advance; modified in place.</param>
        /// <param name="durationHours">Hours a project takes to finish.</param>
        /// <returns>
        /// <c>true</c> only when a Land Clearance finished and actually cleared a plot,
        /// so the game layer can apply the Foreman perk.
        /// </returns>
        public static bool Advance(EstateState estate, int durationHours)
        {
            if (estate.CurrentProject == None)
                return false;

            estate.ProjectProgress++;
            if (estate.ProjectProgress < durationHours)
                return false;

            bool clearedLand = false;
            switch (estate.CurrentProject)
            {
                case LandClearance:
                    if (estate.OwnedUndevelopedPlots > 0)
                    {
                        estate.OwnedUndevelopedPlots--;
                        estate.OwnedPlots++;
                        clearedLand = true;
                    }
                    break;
                case IncreasePatrols:
                    if (estate.PatrolLevel < MaximumPatrolLevel)
                        estate.PatrolLevel++;
                    break;
                case ExpandStorehouse:
                    estate.StorageCapacity += 500;
                    break;
            }

            estate.CancelCurrentProject();
            return clearedLand;
        }
    }
}
