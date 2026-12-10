using System;
using System.Collections.Generic;
using System.Linq;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>Tracks the shared village each guest currently has open.</summary>
    public sealed class EstateVillageWatches
    {
        private readonly Dictionary<string, string> _watches = new Dictionary<string, string>(StringComparer.Ordinal);

        public string? VillageOf(string guest) => _watches.TryGetValue(guest, out string village) ? village : null;

        public void Set(string guest, string village)
        {
            if (string.IsNullOrEmpty(village))
                _watches.Remove(guest);
            else
                _watches[guest] = village;
        }

        public void Clear() => _watches.Clear();

        public IEnumerable<string> Recipients(IReadOnlyCollection<string> connected, ISet<string> changedVillages,
            Func<string, bool> ownsInChangedVillage)
        {
            var connectedIds = new HashSet<string>(connected, StringComparer.Ordinal);
            foreach (string guest in _watches.Keys.Where(guest => !connectedIds.Contains(guest)).ToList())
                _watches.Remove(guest);
            return connected.Where(guest =>
                (VillageOf(guest) is string watched && changedVillages.Contains(watched)) || ownsInChangedVillage(guest));
        }
    }
}
