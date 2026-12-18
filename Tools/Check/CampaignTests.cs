using System;
using System.Collections.Generic;
using System.Linq;
using FerryPop;

// These design targets apply only to the five shipped levels. Keep the default
// validation path open to new layouts and to drafts that reuse an existing id.
internal static class CampaignTests
{
    private static readonly (string rim, int obstacles, int cars, int berths, int[] opening)[] Targets =
    {
        ("XX.XX",   1,  9, 5, new[] { 6, 8, 12 }),
        ("X.X.X",   1, 15, 5, new[] { 5, 7, 9, 11, 13 }),
        ("X..XXX",  2, 21, 6, new[] { 7, 9 }),
        ("X.X.X.X", 4, 30, 7, new[] { 8, 9, 11, 12, 17 }),
        ("XXX.XXX", 3, 39, 7, new[] { 10 })
    };

    public static void Run(IReadOnlyDictionary<int, LevelData> levels, IReadOnlyDictionary<int, int> minima,
        int budget, BoosterStock stock)
    {
        var empty = new BoosterStock { undo = 0, shuffle = 0, reserve = 0, magnet = 0 };
        int won = 0, lost = 0;
        for (int id = 1; id <= Targets.Length; id++)
        {
            void Require(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException($"Campaign {id:00}: {message}");
            }

            if (!levels.TryGetValue(id, out var level))
                throw new InvalidOperationException($"Campaign level {id:00} is missing.");
            var target = Targets[id - 1];
            var p = new Puzzle(level, stock);
            Require(p.Remaining == target.cars && p.Capacity == target.berths, "car or berth count changed.");
            Require(level.rows.Sum(row => row.Count(c => c == '#')) == target.obstacles, "obstacle count changed.");
            Require(level.border?.mask?.FirstOrDefault() == target.rim, $"expected top rim {target.rim}.");
            Require(p.Available().SequenceEqual(target.opening), "opening cars changed.");
            var exits = new HashSet<int>();
            foreach (int i in target.opening)
            {
                Require(p.TryPlan(i, out var move), $"cannot preview car {i}.");
                exits.Add(move.Path[^1]);
                if (id == 1) Require(move.Color == 'R', "the tutorial must open with three red cars.");
            }
            var gates = Enumerable.Range(0, p.Width).Where(x => target.rim[x] == '.').ToArray();
            Require(exits.SetEquals(gates), "opening routes must use every exit column.");
            Console.WriteLine($"PASS  Campaign {id:00}, exit columns (1-based) {string.Join(", ", gates.Select(x => x + 1))}, opening cars {target.opening.Length}");

            // The five designs need exactly 3, 4, 5, 6 and 7 berths. Cross-check the
            // post-match peak calculation by changing the actual capacity, including
            // values above the one shipped. Never mutate a loaded level in place.
            int minimum = 3 + id - 1;
            Require(minima[id] == minimum, $"expected {minimum} minimum berths, measured {minima[id]}.");
            for (int n = LevelData.MinCapacity; n <= LevelData.MaxCapacity; n++)
            {
                var variant = new Puzzle(new LevelData
                {
                    id = id, title = level.title, rows = level.rows, border = level.border, trayCapacity = n
                }, empty);
                var result = Solver.Solve(variant, budget);
                Require(!result.Exhausted, $"budget reached testing {n} berths.");
                Require((result.Moves != null) == (n >= minimum), $"unexpected outcome with {n} berths.");
                if (result.Moves == null) lost++;
                else
                {
                    RuleTests.Replay(variant, result.Moves);
                    won++;
                }
            }
        }
        CheckLastBerth(new Puzzle(levels[5], stock), budget);
        CheckOpeningTree(new Puzzle(levels[5], empty), budget);
        BoosterTests.CheckCampaign(levels, budget, stock);
        ProgressTests.CheckCampaign(levels, budget, stock);
        Console.WriteLine($"PASS  Campaign minimum berths 3/4/5/6/7, capacity sweep {won} solvable, {lost} unsolvable");
    }

    // Count ordered legal tap sequences, not unique states or player win rates.
    private static void CheckOpeningTree(Puzzle board, int budget)
    {
        int paths = 0, triples = 0, live = 0;
        void Visit()
        {
            foreach (int cell in board.Available())
            {
                if (!board.TryMove(cell, out var step))
                    throw new InvalidOperationException("Campaign 05: listed move was illegal.");
                if (board.Turns < board.Capacity)
                {
                    if (step.Matched)
                        throw new InvalidOperationException("Campaign 05: early triple bypasses the final berth.");
                    Visit();
                }
                else
                {
                    paths++;
                    if (step.Matched)
                    {
                        triples++;
                        var result = Solver.Solve(board, budget);
                        if (result.Exhausted) throw new InvalidOperationException("Opening search limit reached.");
                        if (result.Moves != null) live++;
                    }
                }
                if (!board.Rollback()) throw new InvalidOperationException("Opening rollback failed.");
            }
        }
        Visit();
        if (paths != 502 || triples != 25 || live != 10)
            throw new InvalidOperationException($"Campaign 05: changed openings ({paths}, {triples}, {live}).");
        Console.WriteLine($"PASS  Campaign 05: {paths} opening sequences, {triples} first triples on move 7, {live} winning continuations");
    }

    private static void CheckLastBerth(Puzzle p, int budget)
    {
        if (!p.TryMove(10, out _) || !p.Available().SequenceEqual(new[] { 9, 11 }))
            throw new InvalidOperationException("Campaign 05: first orange must open left and right branches.");
        Follow(p, 9, 8);
        var yellow = p.Clone();

        // Branch the simulation independently of the player's undo allowance.
        Follow(p, 15, 22, 23);
        var blue = p.Clone();
        if (p.Tray != "OOPPGR" || !blue.TryMove(11, out _) || blue.Status != GameStatus.Lost)
            throw new InvalidOperationException("Campaign 05: taking blue in the final berth must lose.");
        bool allowed = p.UndoLeft > 0;
        if (blue.CanUndo != allowed || blue.Undo() != allowed ||
            (allowed && (blue.UndoLeft != p.UndoLeft - 1 || blue.Tray != p.Tray || blue.Cars != p.Cars)))
            throw new InvalidOperationException("Campaign 05: undo after a loss ignored the shared stock.");
        if (!p.TryMove(24, out var move) || !move.Path.SequenceEqual(new[] { 24, 23, 22, 15, 8, 9, 10, 3 }) ||
            !move.Matched || p.Tray != "PPGR" || p.Status != GameStatus.Playing)
            throw new InvalidOperationException("Campaign 05: orange must detour left and clear three cars before loss.");
        var continuation = Solver.Solve(p, budget);
        if (continuation.Moves == null)
            throw new InvalidOperationException("Campaign 05: no winning continuation found after the orange triple.");
        RuleTests.Replay(p, continuation.Moves);

        // The same number of berths is freed by yellow, but its remaining layout is a dead end.
        Follow(yellow, 7, 14, 11);
        if (yellow.Tray != "OPGYYB" || !yellow.TryMove(12, out var triple) || !triple.Matched ||
            yellow.Tray != "OPGB" || yellow.Status != GameStatus.Playing)
            throw new InvalidOperationException("Campaign 05: yellow must also clear the last berth on move seven.");
        var deadEnd = Solver.Solve(yellow, budget);
        if (deadEnd.Exhausted || deadEnd.Moves != null)
            throw new InvalidOperationException("Campaign 05: expected a proved dead end after the yellow triple.");
        Console.WriteLine($"PASS  Campaign 05 turn 7: blue loses, orange wins in {continuation.Moves.Length} more moves, yellow unsolvable ({deadEnd.Visited} states)");
    }

    private static void Follow(Puzzle p, params int[] indices)
    {
        foreach (int i in indices)
            if (!p.TryMove(i, out _)) throw new InvalidOperationException($"Campaign 05: blocked at {i}.");
    }
}
