using System;
using System.Collections.Generic;
using AgricultureEstate.Application;
using AgricultureEstate.Domain;

namespace AgricultureEstate.Infrastructure
{
    /// <summary>
    /// Copies the fields the estate rules need between an owner's <see cref="OwnerEstate"/> (with its
    /// village's shared state) and an <see cref="EstateState"/> snapshot.
    /// </summary>
    internal sealed class OwnerEstateStore : IEstateStore
    {
        private readonly OwnerEstate _land;

        /// <summary>Creates a store for one owner's estate.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="land"/> is null.</exception>
        public OwnerEstateStore(OwnerEstate land) => _land = land ?? throw new ArgumentNullException(nameof(land));

        /// <inheritdoc />
        public EstateState Load() => new EstateState
        {
            AvailablePlots = _land.AvailablePlots,
            OwnedPlots = _land.OwnedPlots,
            AvailableUndevelopedPlots = _land.AvailableUndevelopedPlots,
            OwnedUndevelopedPlots = _land.OwnedUndevelopedPlots,
            PrisonerCount = _land.Prisoners.TotalManCount,
            PatrolLevel = _land.PatrolLevel,
            OtherOwnersPatrolProjects = _land.Shared.CountPatrolProjectsExcept(_land.OwnerId),
            StorageCapacity = _land.StorageCapacity,
            CurrentProject = _land.CurrentProject,
            ProjectQueue = new Queue<string>(_land.ProjectQueue ?? new Queue<string>()),
            ProjectProgress = _land.ProjectProgress
        };

        /// <inheritdoc />
        /// <remarks>Prisoners are not written back; the rules only read their count.</remarks>
        public void Save(EstateState estate)
        {
            _land.AvailablePlots = estate.AvailablePlots;
            _land.OwnedPlots = estate.OwnedPlots;
            _land.AvailableUndevelopedPlots = estate.AvailableUndevelopedPlots;
            _land.OwnedUndevelopedPlots = estate.OwnedUndevelopedPlots;
            _land.PatrolLevel = estate.PatrolLevel;
            _land.StorageCapacity = estate.StorageCapacity;
            _land.CurrentProject = estate.CurrentProject;
            _land.ProjectQueue = new Queue<string>(estate.ProjectQueue);
            _land.ProjectProgress = estate.ProjectProgress;
        }
    }
}
