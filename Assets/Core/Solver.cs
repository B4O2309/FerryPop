using System;
using System.Collections.Generic;

namespace FerryPop
{
    public sealed class SolveResult
    {
        // Use Puzzle.TryMove to replay. Negative entries refer to reserve slots.
        public int[] Moves { get; internal set; }
        public int Visited { get; internal set; }
        public bool Exhausted { get; internal set; }
    }

    public static class Solver
    {
        // The solver only boards cars. It never assumes access to another booster.
        // A peak limit restricts the cars left waiting *after* each triple has cleared.
        public static SolveResult Solve(Puzzle puzzle, int budget = 50000, int peakLimit = LevelData.MaxCapacity - 1)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));
            if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
            if (peakLimit < 0 || peakLimit >= LevelData.MaxCapacity) throw new ArgumentOutOfRangeException(nameof(peakLimit));
            peakLimit = Math.Min(peakLimit, puzzle.Capacity - 1);

            var p = puzzle.Clone();
            var result = new SolveResult();
            var path = new int[p.Remaining + p.ReserveCount];
            var visited = new HashSet<(ulong cars, string reserve)>();

            bool Search(int depth)
            {
                if (p.Status == GameStatus.Won) return true;
                // For this fixed layout, the map plus lower deck determine each tray
                // color count modulo three. Tray order never affects legal boardings.
                var key = (p.Cars, p.Reserve);
                if (visited.Contains(key)) return false;
                if (visited.Count >= budget) { result.Exhausted = true; return false; }
                visited.Add(key);
                if (p.Status == GameStatus.Lost || p.Tray.Length > peakLimit) return false;

                int[] choices = p.Choices(includeReserve: true);
                for (int priority = 2; priority >= 0; priority--)
                {
                    foreach (int index in choices)
                    {
                        char color = p.SourceColor(index);
                        int last = p.Tray.LastIndexOf(color);
                        int copies = last < 0 ? 0 : last > 0 && p.Tray[last - 1] == color ? 2 : 1;
                        if (copies != priority) continue;

                        path[depth] = index;
                        p.Apply(index, out _, out _);
                        if (Search(depth + 1)) return true;
                        p.Rollback();
                        if (result.Exhausted) return false;
                    }
                }
                return false;
            }

            if (Search(0)) result.Moves = path;
            result.Visited = visited.Count;
            return result;
        }
    }
}
