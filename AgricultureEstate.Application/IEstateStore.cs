using AgricultureEstate.Domain;

namespace AgricultureEstate.Application
{
    /// <summary>
    /// Loads and saves one village estate as an <see cref="EstateState"/> snapshot.
    /// The game implementation copies to and from the saved <c>VillageLand</c>.
    /// </summary>
    public interface IEstateStore
    {
        /// <summary>Returns a fresh snapshot of the estate; changing it has no effect until <see cref="Save"/>.</summary>
        EstateState Load();

        /// <summary>Writes the snapshot back to the estate.</summary>
        void Save(EstateState estate);
    }
}
