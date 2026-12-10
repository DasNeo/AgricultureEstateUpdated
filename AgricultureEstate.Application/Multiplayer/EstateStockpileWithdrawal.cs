using System;
using System.Collections.Generic;
using System.Linq;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>Plans a withdrawal across stockpile stacks before any goods move.</summary>
    public static class EstateStockpileWithdrawal
    {
        public static EstateRequestError Plan(IReadOnlyList<RosterEntry> stockpile, IReadOnlyList<RosterEntry> requested,
            out List<(int Stack, int Count)> moves)
        {
            moves = new List<(int Stack, int Count)>();
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (RosterEntry entry in requested)
            {
                if (string.IsNullOrEmpty(entry.Id) || entry.Count <= 0 || entry.Wounded != 0 || remaining.ContainsKey(entry.Id))
                    return EstateRequestError.InvalidRequest;
                remaining.Add(entry.Id, entry.Count);
            }

            for (int index = 0; index < stockpile.Count; index++)
            {
                RosterEntry stack = stockpile[index];
                if (requested.Count == 0)
                    moves.Add((index, stack.Count));
                else if (remaining.TryGetValue(stack.Id, out int wanted) && wanted > 0)
                {
                    int count = Math.Min(wanted, stack.Count);
                    moves.Add((index, count));
                    remaining[stack.Id] -= count;
                }
            }
            if (remaining.Values.Any(count => count > 0))
            {
                moves.Clear();
                return EstateRequestError.StockpileChanged;
            }
            return EstateRequestError.None;
        }
    }
}
