using System;
using System.Collections.Generic;
using System.Linq;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>Validates an estate roster edit before the host moves any prisoners.</summary>
    public static class EstatePrisonerEdit
    {
        public static EstateRequestError Plan(
            IReadOnlyList<RosterEntry> original, IReadOnlyList<RosterEntry> current,
            IReadOnlyList<RosterEntry> desired, IReadOnlyList<RosterEntry> party,
            int estateCapacity, int partyCapacity, out List<(string Id, int Count, int Wounded)> changes)
        {
            changes = new List<(string Id, int Count, int Wounded)>();
            if (!TryIndex(original, out var baseline) || !TryIndex(current, out var estate)
                || !TryIndex(desired, out var target) || !TryIndex(party, out var partyById))
                return EstateRequestError.InvalidRequest;

            if (baseline.Count != estate.Count || baseline.Any(pair =>
                !estate.TryGetValue(pair.Key, out RosterEntry entry)
                || entry.Count != pair.Value.Count || entry.Wounded != pair.Value.Wounded))
                return EstateRequestError.PrisonersChanged;

            long currentTotal = current.Sum(entry => (long)entry.Count);
            long desiredTotal = desired.Sum(entry => (long)entry.Count);
            if (desiredTotal > estateCapacity && desiredTotal > currentTotal)
                return EstateRequestError.EstatePrisonerCapacityExceeded;

            long partyTotal = party.Sum(entry => (long)entry.Count);
            if (currentTotal > desiredTotal && partyTotal + currentTotal - desiredTotal > partyCapacity)
                return EstateRequestError.PartyPrisonerCapacityExceeded;

            foreach (string id in estate.Keys.Union(target.Keys))
            {
                estate.TryGetValue(id, out RosterEntry from);
                target.TryGetValue(id, out RosterEntry to);
                partyById.TryGetValue(id, out RosterEntry held);

                int count = (to?.Count ?? 0) - (from?.Count ?? 0);
                int wounded = (to?.Wounded ?? 0) - (from?.Wounded ?? 0);
                if (wounded > (held?.Wounded ?? 0) || (long)count - wounded > (held?.Count ?? 0) - (held?.Wounded ?? 0))
                {
                    changes.Clear();
                    return EstateRequestError.PrisonersChanged;
                }
                if (count != 0 || wounded != 0)
                    changes.Add((id, count, wounded));
            }

            return EstateRequestError.None;
        }

        private static bool TryIndex(IReadOnlyList<RosterEntry> roster, out Dictionary<string, RosterEntry> entries)
        {
            entries = new Dictionary<string, RosterEntry>(StringComparer.Ordinal);
            foreach (RosterEntry entry in roster)
            {
                if (string.IsNullOrEmpty(entry.Id) || entry.Count <= 0 || entry.Wounded < 0
                    || entry.Wounded > entry.Count || entries.ContainsKey(entry.Id))
                    return false;
                entries.Add(entry.Id, entry);
            }
            return true;
        }
    }
}
