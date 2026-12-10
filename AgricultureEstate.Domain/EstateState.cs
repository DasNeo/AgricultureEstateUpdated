using System.Collections.Generic;

namespace AgricultureEstate.Domain
{
    /// <summary>
    /// A detached snapshot of one village estate that the rules work on.
    /// Game-specific persistence stays in the adapter that loads and saves it.
    /// </summary>
    public sealed class EstateState
    {
        /// <summary>Developed plots the village still has for sale.</summary>
        public int AvailablePlots { get; set; }

        /// <summary>Developed plots this owner has; each holds up to 10 prisoner workers.</summary>
        public int OwnedPlots { get; set; }

        /// <summary>Undeveloped plots the village still has for sale.</summary>
        public int AvailableUndevelopedPlots { get; set; }

        /// <summary>Undeveloped plots this owner has, waiting for Land Clearance.</summary>
        public int OwnedUndevelopedPlots { get; set; }

        /// <summary>Prisoners working the estate.</summary>
        public int PrisonerCount { get; set; }

        /// <summary>
        /// The village's completed Increase Patrols upgrades (0 to <see cref="EstateProjects.MaximumPatrolLevel"/>).
        /// Shared by every owner in the village.
        /// </summary>
        public int PatrolLevel { get; set; }

        /// <summary>
        /// Increase Patrols projects running or queued by the village's other owners. They count toward
        /// the village's patrol limit. Read only by the rules; not saved back.
        /// </summary>
        public int OtherOwnersPatrolProjects { get; set; }

        /// <summary>How many goods the estate stockpile can hold.</summary>
        public int StorageCapacity { get; set; }

        /// <summary>The running project, one of the <see cref="EstateProjects"/> identifiers.</summary>
        public string CurrentProject { get; set; } = EstateProjects.None;

        /// <summary>Paid-for projects waiting to start after the current one.</summary>
        public Queue<string> ProjectQueue { get; set; } = new Queue<string>();

        /// <summary>Hours of work done on the current project.</summary>
        public int ProjectProgress { get; set; }

        /// <summary>
        /// Returns how many times <paramref name="project"/> is running or queued.
        /// </summary>
        public int CountProjects(string project)
        {
            int count = CurrentProject == project ? 1 : 0;
            foreach (string queuedProject in ProjectQueue)
                if (queuedProject == project)
                    count++;
            return count;
        }

        /// <summary>
        /// Ends the current project without applying it and starts the next queued one.
        /// Its progress is lost; nothing is refunded.
        /// </summary>
        public void CancelCurrentProject()
        {
            ProjectProgress = 0;
            CurrentProject = ProjectQueue.Count > 0 ? ProjectQueue.Dequeue() : EstateProjects.None;
        }

        /// <summary>
        /// Drops every running and queued instance of <paramref name="project"/>,
        /// keeping the rest of the queue in order. Nothing is refunded.
        /// </summary>
        public void RemoveProject(string project)
        {
            var remaining = new Queue<string>();
            foreach (string queuedProject in ProjectQueue)
                if (queuedProject != project)
                    remaining.Enqueue(queuedProject);
            ProjectQueue = remaining;
            if (CurrentProject == project)
                CancelCurrentProject();
        }
    }
}
