using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using FerryPop;

internal static class BoosterTests
{
    private static void Expect(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Boosters: " + message);
    }

    private static Puzzle Board(int capacity, params string[] rows) =>
        new Puzzle(new LevelData { id = 1, title = "Boosters", rows = rows, trayCapacity = capacity },
            new BoosterStock { undo = 3, shuffle = 1, reserve = 3, magnet = 2 });

    private static void Tap(Puzzle p, params int[] cells)
    {
        foreach (int cell in cells)
            Expect(p.TryMove(cell, out _), $"Expected a legal move at {cell}.");
    }

    private static string Layout(Puzzle p) =>
        new string(Enumerable.Range(0, p.Width * p.Height).Select(i => p[i]).ToArray());

    // Include visible colors as two shuffled boards can have the same occupancy mask.
    private static string State(Puzzle p) =>
        $"{Layout(p)}|{p.Cars}|{p.Tray}|{p.Reserve}|{p.ReserveCount}|{p.Remaining}|{p.Turns}|{p.Status}|{string.Join(",", p.Available())}";

    private static (int undo, int shuffle, int reserve, int magnet) Left(Puzzle p) =>
        (p.UndoLeft, p.ShuffleLeft, p.ReserveLeft, p.MagnetLeft);

    private static void CheckUndo(Puzzle p, string before)
    {
        string after = State(p);
        var left = Left(p);
        var copy = p.Clone();
        Expect(State(copy) == after && Left(copy) == left && copy.Undo() && State(copy) == before &&
            copy.UndoLeft == left.undo - 1, "Single undo did not restore " + before);
        Expect(State(p) == after && Left(p) == left, "Undo in a copy changed the live game.");
    }

    public static void Run()
    {
        CheckStock();
        var empty = Board(3, "RRR");
        string initial = State(empty);
        var left = Left(empty);
        Expect(!empty.TryReserve(out _) && !empty.TryMagnet(out _) && !empty.TryReturn(0, out _) &&
            !empty.TryReturn(-1, out _) && !empty.TryReturn(empty.Capacity, out _) &&
            !empty.TryShuffle(new Random(1)) && !empty.CanUndo && !empty.Undo() &&
            State(empty) == initial && Left(empty) == left,
            "Empty source or single-color shuffle changed the board.");
        CheckReserve();
        CheckReserveEndgame();
        CheckMagnet();
        CheckShuffle();
        Console.WriteLine("PASS  Booster rules, full-tray rescue, reserve holes, magnet sources, shuffle and undo");
    }

    private static void CheckStock()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var level = new LevelData { id = 1, title = "Stock", rows = new[] { "RRRBBB" }, trayCapacity = 3 };
        var defaults = new BoosterStock();
        Expect(Left(new Puzzle(level)) == (defaults.undo, defaults.shuffle, defaults.reserve, defaults.magnet),
            "Puzzle without a campaign must use a fresh default stock.");
        var stock = new BoosterStock { undo = 0, shuffle = 1, reserve = 2, magnet = 99 };
        var saved = JsonSerializer.Serialize(stock, options);
        var loaded = JsonSerializer.Deserialize<BoosterStock>(saved, options);
        Expect(Left(new Puzzle(level, loaded)) == (0, 1, 2, 99), "JSON changed the saved stock.");

        foreach (int invalid in new[] { -1, 100 })
        foreach (var bad in new[]
        {
            new BoosterStock { undo = invalid }, new BoosterStock { shuffle = invalid },
            new BoosterStock { reserve = invalid }, new BoosterStock { magnet = invalid }
        })
        {
            try { bad.Validate(); }
            catch (ArgumentException) { continue; }
            throw new InvalidOperationException($"Invalid booster stock accepted: {invalid}");
        }

        var off = new Puzzle(level, new BoosterStock { undo = 0, shuffle = 0, reserve = 0, magnet = 0 });
        Tap(off, 0);
        string first = State(off);
        Expect(!off.CanUndo && !off.Undo() && !off.TryShuffle(new Random(5)) && !off.TryReserve(out _) &&
            !off.TryMagnet(out _) && State(off) == first && Left(off) == (0, 0, 0, 0),
            "Empty stock must block otherwise legal boosters.");
        RuleTests.Replay(off, Solver.Solve(off).Moves);

        CheckSharedStock(level);
        Console.WriteLine("PASS  Shared stock, restart, level changes, free rejections and undo boundaries");
    }

    private static void CheckSharedStock(LevelData level)
    {
        var stock = new BoosterStock { undo = 3, shuffle = 1, reserve = 2, magnet = 1 };
        var p = new Puzzle(level, stock);
        Tap(p, 0);
        var sandbox = p.Clone();
        Expect(sandbox.TryReserve(out _) && sandbox.ReserveLeft == 1 && p.ReserveLeft == 2,
            "Clone spent a live booster.");
        ShuffleAndReplay(p, 6);
        Expect(p.Turns == 2 && Left(p) == (3, 0, 2, 1) && sandbox.ShuffleLeft == 1,
            "Shuffle was not isolated from the clone.");

        var retry = new Puzzle(level, stock);
        Expect(retry.Turns == 0 && !retry.CanUndo && Left(retry) == (3, 0, 2, 1),
            "Restart must clear moves but retain spending.");
        Tap(retry, 0, 1, 3);
        Expect(retry.Status == GameStatus.Lost && retry.TryMagnet(out var pair) && pair.Length == 2 &&
            retry.Tray == "RR" && retry.Turns == 4 && Left(retry) == (3, 0, 2, 0),
            "Full-tray rescue must charge once for two sources.");
        CheckBarrier(retry);
        RuleTests.Replay(retry, Solver.Solve(retry).Moves);

        var next = new Puzzle(new LevelData
        {
            id = 2, title = "Next", rows = new[] { "YYYGGG" }, trayCapacity = 3
        }, stock);
        Tap(next, 0, 1, 3);
        Expect(Left(next) == (3, 0, 2, 0) && next.TryReserve(out var all) && all.Length == 3 &&
            next.Turns == 4 && Left(next) == (3, 0, 1, 0), "Level change reset the stock or reserve charged per car.");
        CheckBarrier(next);
        string parked = State(next);
        Tap(next, -1, -2);
        Expect(!next.TryMagnet(out _) && !next.TryShuffle(new Random(7)) && next.CanUndo &&
            next.Undo() && next.Undo() && State(next) == parked && Left(next) == (1, 0, 1, 0),
            "Failed booster discarded history or undo crossed the reserve transfer.");
        CheckBarrier(next);
        Tap(next, -1);
        Expect(next.TryReserve(out _) && next.Turns == 6 && Left(next) == (1, 0, 0, 0),
            "Second reserve transfer must cost one use.");
        Tap(next, -1, -2);
        Expect(!next.TryReserve(out _) && next.Undo() && !next.CanUndo && !next.Undo() && next.Turns == 7,
            "Undo ignored stock or a rejected transfer erased return history.");
        Expect(Left(new Puzzle(level, stock)) == (0, 0, 0, 0) && Left(p) == (0, 0, 0, 0),
            "Switching back restored uses or a board detached from the shared stock.");
    }

    private static void CheckBarrier(Puzzle p)
    {
        string before = State(p);
        var left = Left(p);
        Expect(p.UndoLeft > 0 && !p.CanUndo && !p.Undo() && State(p) == before && Left(p) == left,
            "A booster was reversible or a blocked undo changed state.");
        var choices = p.Available();
        if (choices.Length == 0 || p.UndoLeft < 2) return;
        var copy = p.Clone();
        Tap(copy, choices[0]);
        Expect(copy.Undo() && State(copy) == before && !copy.CanUndo && !copy.Undo() &&
            copy.UndoLeft == left.undo - 1 && Left(p) == left,
            "Undo must stop at the last booster after reversing a regular move.");
    }

    private static void CheckReserve()
    {
        var p = Board(5, "PBOGY", "PBOGY", "PBOGY");
        Tap(p, 0, 1, 2, 3, 4);
        string full = State(p);
        Expect(p.Status == GameStatus.Lost && !p.TryShuffle(new Random(2)) && State(p) == full,
            "A shuffle cannot clear an already full tray.");
        Expect(p.TryReserve(out int[] all) && all.SequenceEqual(new[] { 0, 1, 2, 3, 4 }) &&
            p.Tray == "" && p.Reserve == "PBOGY" && p.ReserveCount == 5 && p.Status == GameStatus.Playing,
            "Reserve should rescue a full tray, preserving berth order.");
        CheckBarrier(p);

        string before = State(p);
        Expect(p.TryReturn(1, out var blue) && blue.Index == -2 && blue.Color == 'B' &&
            p.Reserve == "P.OGY" && p.Tray == "B", "Returning a car compacted the lower deck.");
        CheckUndo(p, before);
        string gap = State(p);
        Expect(!p.TryReturn(1, out _) && State(p) == gap, "An empty slot could be tapped twice.");
        Tap(p, -5, 5, 7);
        Expect(p.Reserve == "P.OG." && p.Tray == "BYPO", "Unexpected second transfer setup.");
        Expect(p.TryReserve(out int[] slots) && slots.SequenceEqual(new[] { 1, 4 }) &&
            p.Tray == "BY" && p.Reserve == "PPOGO" && p.ReserveCount == 5,
            "The last two cars should enter the two holes in order.");
        CheckBarrier(p);
        string packed = State(p);
        int uses = p.ReserveLeft;
        Expect(!p.TryReserve(out _) && State(p) == packed && p.ReserveLeft == uses,
            "A full reserve overwrote a parked car or spent a use.");
        Tap(p, 6, 8, 9);
        full = State(p);
        Expect(p.Status == GameStatus.Lost && !p.TryReturn(0, out _) && !p.TryReserve(out _) && State(p) == full,
            "Both rows full must reject reserve transfers.");
    }

    private static void CheckReserveEndgame()
    {
        var p = Board(3, "RRR");
        Tap(p, 0);
        Expect(p.TryReserve(out _), "Could not set aside a red car.");
        Tap(p, 1, 2);
        string before = State(p);
        Expect(p.Remaining == 0 && p.Status == GameStatus.Playing && p.Reserve == "R.." && p.Tray == "RR",
            "An empty map prematurely ended play.");
        var route = Solver.Solve(p);
        Expect(route.Moves?.SequenceEqual(new[] { -1 }) == true && State(p) == before,
            "The final hint must point at the occupied reserve slot.");
        RuleTests.Replay(p, route.Moves);
        Expect(p.TryReturn(0, out var move) && move.Matched && move.Slot == 2 &&
            p.Status == GameStatus.Won && p.ReserveCount == 0, "Return must match before the full-tray check.");
        CheckUndo(p, before);
        string won = State(p);
        Expect(!p.TryMagnet(out _) && !p.TryReserve(out _) && !p.TryShuffle(new Random(3)) &&
            !p.TryReturn(0, out _) && State(p) == won, "Ended game accepted a booster.");

        Expect(p.Undo() && p.TryReserve(out _) && p.Reserve == "RRR" && p.Tray == "" &&
            p.Status == GameStatus.Playing, "Reserve cars must not match automatically.");
        Expect(Solver.Solve(p, 0).Exhausted, "Reserve search ignored its budget.");
        RuleTests.Replay(p, Solver.Solve(p).Moves);
        Tap(p, -2);
        Expect(p.TryMagnet(out var sources) && sources.OrderBy(i => i).SequenceEqual(new[] { -3, -1 }) &&
            p.Status == GameStatus.Won, "Magnet missed cars held only in the reserve.");
        CheckBarrier(p);
    }

    private static void CheckMagnet()
    {
        // The last tap was red, but the last occupied berth is blue. Both
        // other blues sit behind a solid row of cars. Neither can drive out.
        foreach (int capacity in new[] { 3, 4 })
        {
            var p = Board(capacity, "RBR", "GYG", "BBY", "RYG");
            Tap(p, 0, 1, 2);
            Expect(p.Tray == "RRB" && !p.CanMove(6) && !p.CanMove(7) &&
                (p.Status == GameStatus.Lost) == (capacity == 3), "Wrong magnet setup.");
            Expect(p.TryMagnet(out int[] sources) && sources.OrderBy(i => i).SequenceEqual(new[] { 6, 7 }) &&
                p[6] == '.' && p[7] == '.' && p.Tray == "RR" && p.Remaining == 7 &&
                p.Status == GameStatus.Playing, "Magnet must complete the last color atomically despite berth limits.");
            CheckBarrier(p);
            Expect(p.TryMagnet(out sources) && sources.SequenceEqual(new[] { 9 }) && p.Tray == "",
                "Magnet should take only one car for an existing pair.");
            CheckBarrier(p);
        }

        var mixed = Board(3, "RRR");
        Tap(mixed, 0);
        Expect(mixed.TryReserve(out _), "Mixed-source magnet setup.");
        Tap(mixed, 1);
        Expect(mixed.TryMagnet(out var both) && both.SequenceEqual(new[] { 2, -1 }) && mixed.Status == GameStatus.Won,
            "Use a car from reserve when the map is short.");
        CheckBarrier(mixed);
        var many = Board(4, "RRRRRR");
        Tap(many, 0);
        Expect(many.TryReserve(out _), "Map-first magnet setup.");
        Tap(many, 1);
        Expect(many.TryMagnet(out var pair) && pair.Distinct().Count() == 2 && pair.All(i => i >= 0) &&
            many.Reserve == "R..." && many.Remaining == 2, "Magnet took surplus cars or consumed reserve first.");
    }

    private static void CheckShuffle()
    {
        var closed = Board(4, "#R##", "####", "RBBB", "R###");
        string before = State(closed);
        var left = Left(closed);
        Expect(!closed.TryShuffle(new Random(4)) && State(closed) == before && Left(closed) == left,
            "A sealed room cannot be solved by shuffling colors.");
        var stuck = Board(3, "RRR", "BYB", "YBY");
        Expect(Solver.Solve(stuck).Moves == null, "Expected an unsolvable opening.");
        ShuffleAndReplay(stuck, 5);
    }

    private static void ShuffleAndReplay(Puzzle p, int seed)
    {
        string oldLayout = Layout(p), tray = p.Tray, reserve = p.Reserve;
        var occupancy = p.Cars;
        Expect(p.TryShuffle(new Random(seed)), $"No valid shuffle for seed {seed}.");
        string shuffled = Layout(p);
        Expect(p.Cars == occupancy && p.Tray == tray && p.Reserve == reserve && oldLayout != shuffled &&
            oldLayout.OrderBy(c => c).SequenceEqual(shuffled.OrderBy(c => c)) &&
            oldLayout.Select((c, i) => c != '#' || shuffled[i] == '#').All(x => x),
            "Shuffle must only permute the colors of the cars left in the yard.");
        CheckBarrier(p);
        string after = State(p);
        var left = Left(p);
        RuleTests.Replay(p, Solver.Solve(p).Moves);
        Expect(State(p) == after && Left(p) == left, "Shuffled solution changed the caller or stock.");
    }

    public static void CheckCampaign(IReadOnlyDictionary<int, LevelData> levels, int budget, BoosterStock stock)
    {
        // This seed used to redeal the original layout six times. The only other
        // permutation of the last two cars is legal and completes both pairs.
        var lastTwo = new Puzzle(levels[1]);
        Tap(lastTwo, 6, 8, 12, 11, 13, 16, 18);
        Expect(lastTwo.Tray == "BBYY" && lastTwo.Remaining == 2 && lastTwo[10] == 'B' && lastTwo[14] == 'Y',
            "Expected the final blue and yellow on the first board.");
        ShuffleAndReplay(lastTwo, 109);

        var initial = stock.Copy();
        // Exercise all three booster boundaries on every map even if the
        // campaign config starts the player with none of a particular kind.
        var fixture = new BoosterStock { undo = 5, shuffle = 5, reserve = 5, magnet = 5 };
        for (int id = 1; id <= 5; id++)
        {
            var level = levels[id];
            var actual = new Puzzle(level, stock);
            var route = Solver.Solve(actual, budget).Moves;
            RuleTests.Replay(actual, route);
            Expect(Left(actual) == (initial.undo, initial.shuffle, initial.reserve, initial.magnet),
                $"Solver or replay changed shared stock on level {id}.");

            var p = new Puzzle(level, fixture);
            Expect(p.Reserve == new string('.', level.trayCapacity), $"Wrong reserve size on level {id}.");
            Tap(p, route[0]);
            Expect(p.TryReserve(out _), "Could not reserve the first car.");
            CheckBarrier(p);
            Tap(p, route[1]);
            RuleTests.Replay(p, Solver.Solve(p, budget).Moves);
            ShuffleAndReplay(p, 2026 + id);
            Expect(p.TryMagnet(out _), "Magnet failed with both decks occupied.");
            CheckBarrier(p);
            int left = 5 - id;
            Expect(p.Turns == 5 && Left(p) == (5, left, left, left), $"Shared stock diverged on level {id}.");
        }
        Console.WriteLine("PASS  Campaign 01–05, shared stock, mixed decks, solvable shuffles and undo boundaries");
    }
}
