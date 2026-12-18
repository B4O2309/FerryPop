using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FerryPop;

internal static class Program
{
    private const int Budget = 250_000;
    private const int Trials = 1000;

    private static int Main(string[] args)
    {
        try
        {
            RuleTests.Run();
            Console.WriteLine("PASS  Core rules and solver regression tests");

            bool campaign = args.Contains("--campaign");
            bool simulate = args.Contains("--simulate");
            var paths = args.Where(s => s != "--simulate" && s != "--campaign").ToArray();
            if (paths.Length > 1 || paths.Any(s => s.StartsWith("--", StringComparison.Ordinal)))
                throw new ArgumentException("Usage: FerryCheck [level.json|folder] [--simulate] [--campaign]");
            var source = paths.Length == 0 ? DefaultFolder() : paths[0];
            string[] files = Directory.Exists(source)
                ? Directory.GetFiles(source, "*.json", SearchOption.AllDirectories)
                : new[] { source };
            if (files.Length == 0) throw new InvalidDataException($"No levels found in {source}.");

            var levels = new SortedDictionary<int, LevelData>();
            var options = new JsonSerializerOptions { IncludeFields = true };
            foreach (string file in files)
            {
                var data = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(file), options);
                if (data == null) throw new InvalidDataException($"Missing data in {file}.");
                data.Validate();
                if (!levels.TryAdd(data.id, data)) throw new InvalidDataException($"Duplicate id {data.id} in {file}.");
            }

            Console.WriteLine("Route indices start at zero and run left to right, top to bottom.");
            var minima = new Dictionary<int, int>();
            foreach (var level in levels.Values)
                if (Check(level, simulate) is int berths) minima.Add(level.id, berths);
            if (minima.Count != levels.Count) return 1;
            if (campaign)
            {
                string stockPath = Path.Combine(Path.GetDirectoryName(DefaultFolder()), "BoosterStock.json");
                var stock = JsonSerializer.Deserialize<BoosterStock>(File.ReadAllText(stockPath), options)
                    ?? throw new InvalidDataException($"Missing stock in {stockPath}.");
                stock.Validate();
                CampaignTests.Run(levels, minima, Budget, stock);
            }
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"ERROR  {e.Message}");
            return 1;
        }
    }

    private static string DefaultFolder()
    {
        for (var root = new DirectoryInfo(AppContext.BaseDirectory); root != null; root = root.Parent)
        {
            var folder = Path.Combine(root.FullName, "Assets", "Resources", "Levels");
            if (Directory.Exists(folder)) return folder;
        }
        throw new DirectoryNotFoundException("Pass a levels folder or JSON file.");
    }

    // Returns the smallest proved capacity, or null if the level could not be verified.
    private static int? Check(LevelData level, bool simulate)
    {
        var puzzle = new Puzzle(level);
        var solution = Solver.Solve(puzzle, Budget);
        string name = $"{level.id:00} {level.title} ({puzzle.Width}x{puzzle.Height}, {puzzle.Capacity} berths)";
        if (solution.Moves == null)
        {
            string reason = solution.Exhausted ? "UNKNOWN (budget reached)" : "UNSOLVABLE";
            Console.Error.WriteLine($"{reason}  {name}, visited {solution.Visited}");
            return null;
        }
        RuleTests.Replay(puzzle, solution.Moves);

        // Test smaller limits to establish a lower bound even with optimal play.
        int peak = LevelData.MinCapacity - 1;
        for (; peak < puzzle.Capacity - 1; peak++)
        {
            var constrained = Solver.Solve(puzzle, Budget, peak);
            if (constrained.Exhausted)
            {
                Console.Error.WriteLine($"UNKNOWN  {name}, budget reached testing peak {peak}");
                return null;
            }
            if (constrained.Moves != null)
            {
                RuleTests.Replay(puzzle, constrained.Moves, peak);
                break;
            }
        }

        // One berth must still be open to take the car that completes a triple.
        Console.WriteLine($"PASS  {name}, moves {solution.Moves.Length}, min peak {peak}, min berths {peak + 1}, visited {solution.Visited}");
        Console.WriteLine("      " + string.Join(" ", solution.Moves));
        if (simulate)
        {
            int randomWins = Simulate(puzzle, level.id, false);
            int greedyWins = Simulate(puzzle, level.id, true);
            Console.WriteLine($"      {Trials} trials: uniform {randomWins} wins, greedy {greedyWins} wins");
        }
        return peak + 1;
    }

    private static int Simulate(Puzzle puzzle, int id, bool greedy)
    {
        var rng = new Random(2026 + id);
        int wins = 0;
        for (int sample = 0; sample < Trials; sample++)
        {
            var p = puzzle.Clone();
            while (p.Status == GameStatus.Playing)
            {
                int[] candidates = p.Available();
                if (greedy)
                {
                    int Rank(int i) => p.Tray.Count(c => c == p[i]);
                    int best = candidates.Max(Rank);
                    candidates = candidates.Where(i => Rank(i) == best).ToArray();
                }
                p.TryMove(candidates[rng.Next(candidates.Length)], out _);
            }
            if (p.Status == GameStatus.Won) wins++;
        }
        return wins;
    }
}
