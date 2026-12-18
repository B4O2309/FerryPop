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
        new Puzzle(new LevelData
        {
            id = 1, title = "Boosters", rows = rows, trayCapacity = capacity,
            boosters = new BoosterLimits { reserve = 3, magnet = 2 }
        });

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
        CheckLimits();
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

    private static void CheckLimits()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var level = JsonSerializer.Deserialize<LevelData>(
            @"{""id"":1,""title"":""Legacy"",""rows"":[""RRRBBB""],""trayCapacity"":3}", options);
        Expect(Left(new Puzzle(level)) == (3, 1, 2, 1), "Missing limits must retain the legacy defaults.");

        level.boosters = new BoosterLimits { undo = 0, shuffle = 1, reserve = 2, magnet = 99 };
        var saved = JsonSerializer.Serialize(level, options);
        var loaded = JsonSerializer.Deserialize<LevelData>(saved, options);
        Expect(Left(new Puzzle(loaded)) == (0, 1, 2, 99), "JSON changed the authored booster limits.");

        foreach (int invalid in new[] { -1, 100 })
        foreach (var limits in new[]
        {
            new BoosterLimits { undo = invalid }, new BoosterLimits { shuffle = invalid },
            new BoosterLimits { reserve = invalid }, new BoosterLimits { magnet = invalid }
        })
        {
            level.boosters = limits;
            try { level.Validate(); }
            catch (ArgumentException) { continue; }
            throw new InvalidOperationException($"Invalid booster limit accepted: {invalid}");
        }

        level.boosters = new BoosterLimits { undo = 0, shuffle = 0, reserve = 0, magnet = 0 };
        var off = new Puzzle(level);
        Tap(off, 0);
        string first = State(off);
        Expect(!off.CanUndo && !off.Undo() && !off.TryShuffle(new Random(5)) && !off.TryReserve(out _) &&
            !off.TryMagnet(out _) && State(off) == first && Left(off) == (0, 0, 0, 0),
            "Zero limits must block otherwise legal boosters.");
        RuleTests.Replay(off, Solver.Solve(off).Moves);

        level.boosters = new BoosterLimits { undo = 2, shuffle = 1, reserve = 2, magnet = 1 };
        CheckSpending(level);
        Console.WriteLine("PASS  Booster limits, free rejections and returns, undo, replay and restart");
    }

    private static void CheckSpending(LevelData level)
    {
        var p = new Puzzle(level);
        var initial = Left(p);
        Expect(initial == (2, 1, 2, 1) && p.TryShuffle(new Random(6)) && Left(p) == (2, 0, 2, 1),
            "A successful shuffle should cost one use.");
        string shuffled = State(p);
        RuleTests.Replay(p, Solver.Solve(p).Moves);
        Expect(!p.TryShuffle(new Random(7)) && State(p) == shuffled && Left(p) == (2, 0, 2, 1),
            "Rejected shuffle or replay changed the puzzle.");
        Expect(p.Undo() && Layout(p) == "RRRBBB" && Left(p) == (1, 1, 2, 1),
            "Undo should restore the shuffle but spend an undo.");

        Tap(p, 0, 1, 3);
        string full = State(p);
        var rescue = p.Clone();
        Expect(p.Status == GameStatus.Lost && !p.TryShuffle(new Random(8)) && Left(p) == (1, 1, 2, 1),
            "Failed shuffle spent a use.");
        Expect(p.TryMagnet(out var pair) && pair.Length == 2 && p.Tray == "RR" && Left(p) == (1, 1, 2, 0),
            "A full-tray rescue should charge once for two sources.");
        string rescued = State(p);
        Expect(!p.TryMagnet(out _) && State(p) == rescued && Left(p) == (1, 1, 2, 0),
            "Exhausted magnet cleared a second group.");
        Expect(p.Undo() && State(p) == full && !p.CanUndo && !p.Undo() && Left(p) == (0, 1, 2, 1),
            "Undo must restore the magnet but never refund an earlier undo.");
        Expect(p.TryMagnet(out _) && State(p) == rescued && Left(p) == (0, 1, 2, 0),
            "Replaying a reversed magnet cost the wrong number of uses.");
        RuleTests.Replay(p, Solver.Solve(p).Moves);

        Expect(rescue.TryReserve(out var all) && all.Length == 3 && Left(rescue) == (1, 1, 1, 1),
            "Reserve charged per car or changed the original puzzle.");
        Tap(rescue, -1);
        Expect(rescue.TryReserve(out _) && Left(rescue) == (1, 1, 0, 1), "Second transfer did not spend one use.");
        Tap(rescue, -1);
        string returned = State(rescue);
        Expect(!rescue.TryReserve(out _) && State(rescue) == returned && Left(rescue) == (1, 1, 0, 1),
            "Returning a car must be free and cannot refill reserve uses.");
        Expect(rescue.Undo() && Left(rescue) == (0, 1, 0, 1), "Undoing a return refunded a transfer.");
        Expect(Left(new Puzzle(level)) == initial, "Restart inherited spent booster uses.");
        level.boosters.magnet = 99;
        Expect(new Puzzle(level).MagnetLeft == 99 && p.MagnetLeft == 0, "Editing a limit mutated an active game.");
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
        CheckUndo(p, full);

        string before = State(p);
        Expect(p.TryReturn(1, out var blue) && blue.Index == -2 && blue.Color == 'B' &&
            p.Reserve == "P.OGY" && p.Tray == "B", "Returning a car compacted the lower deck.");
        CheckUndo(p, before);
        string gap = State(p);
        Expect(!p.TryReturn(1, out _) && State(p) == gap, "An empty slot could be tapped twice.");
        Tap(p, -5, 5, 7);
        Expect(p.Reserve == "P.OG." && p.Tray == "BYPO", "Unexpected second transfer setup.");
        before = State(p);
        Expect(p.TryReserve(out int[] slots) && slots.SequenceEqual(new[] { 1, 4 }) &&
            p.Tray == "BY" && p.Reserve == "PPOGO" && p.ReserveCount == 5,
            "The last two cars should enter the two holes in order.");
        CheckUndo(p, before);
        string packed = State(p);
        Expect(!p.TryReserve(out _) && State(p) == packed && p.ReserveLeft == 1,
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
        before = State(p);
        Expect(p.TryMagnet(out var sources) && sources.OrderBy(i => i).SequenceEqual(new[] { -3, -1 }) &&
            p.Status == GameStatus.Won, "Magnet missed cars held only in the reserve.");
        CheckUndo(p, before);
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
            string before = State(p);
            Expect(p.TryMagnet(out int[] sources) && sources.OrderBy(i => i).SequenceEqual(new[] { 6, 7 }) &&
                p[6] == '.' && p[7] == '.' && p.Tray == "RR" && p.Remaining == 7 &&
                p.Status == GameStatus.Playing, "Magnet must complete the last color atomically despite berth limits.");
            CheckUndo(p, before);
            before = State(p);
            Expect(p.TryMagnet(out sources) && sources.SequenceEqual(new[] { 9 }) && p.Tray == "",
                "Magnet should take only one car for an existing pair.");
            CheckUndo(p, before);
        }

        var mixed = Board(3, "RRR");
        Tap(mixed, 0);
        Expect(mixed.TryReserve(out _), "Mixed-source magnet setup.");
        Tap(mixed, 1);
        string start = State(mixed);
        Expect(mixed.TryMagnet(out var both) && both.SequenceEqual(new[] { 2, -1 }) && mixed.Status == GameStatus.Won,
            "Use a car from reserve when the map is short.");
        CheckUndo(mixed, start);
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
        Expect(!closed.TryShuffle(new Random(4)) && State(closed) == before && closed.ShuffleLeft == 1,
            "A sealed room cannot be solved by shuffling colors.");
        var stuck = Board(3, "RRR", "BYB", "YBY");
        Expect(Solver.Solve(stuck).Moves == null, "Expected an unsolvable opening.");
        ShuffleAndReplay(stuck, 5);
    }

    private static void ShuffleAndReplay(Puzzle p, int seed)
    {
        string before = State(p), oldLayout = Layout(p), tray = p.Tray, reserve = p.Reserve;
        var occupancy = p.Cars;
        Expect(p.TryShuffle(new Random(seed)), $"No valid shuffle for seed {seed}.");
        string shuffled = Layout(p);
        Expect(p.Cars == occupancy && p.Tray == tray && p.Reserve == reserve && oldLayout != shuffled &&
            oldLayout.OrderBy(c => c).SequenceEqual(shuffled.OrderBy(c => c)) &&
            oldLayout.Select((c, i) => c != '#' || shuffled[i] == '#').All(x => x),
            "Shuffle must only permute the colors of the cars left in the yard.");
        CheckUndo(p, before);
        string after = State(p);
        RuleTests.Replay(p, Solver.Solve(p).Moves);
        Expect(State(p) == after && p.Undo() && State(p) == before, "Shuffled solution changed the caller or history.");
    }

    public static void CheckCampaign(IReadOnlyDictionary<int, LevelData> levels, int budget)
    {
        // Exercise mixed histories even when a designer disables some or all
        // boosters. Never overwrite the settings used for the campaign solve.
        Puzzle Fixture(LevelData level) => new Puzzle(new LevelData
        {
            id = level.id, title = level.title, rows = level.rows, border = level.border,
            trayCapacity = level.trayCapacity, boosters = new BoosterLimits { undo = 5 }
        });

        // This seed used to redeal the original layout six times. The only other
        // permutation of the last two cars is legal and completes both pairs.
        var lastTwo = Fixture(levels[1]);
        Tap(lastTwo, 6, 8, 12, 11, 13, 16, 18);
        Expect(lastTwo.Tray == "BBYY" && lastTwo.Remaining == 2 && lastTwo[10] == 'B' && lastTwo[14] == 'Y',
            "Expected the final blue and yellow on the first board.");
        ShuffleAndReplay(lastTwo, 109);

        for (int id = 1; id <= 5; id++)
        {
            var level = levels[id];
            var p = Fixture(level);
            var limits = level.GetBoosterLimits();
            var actual = new Puzzle(level);
            var route = Solver.Solve(actual, budget).Moves;
            Expect(Left(actual) == (limits.undo, limits.shuffle, limits.reserve, limits.magnet),
                $"Solver changed authored booster counts on level {id}.");
            string initial = State(p);
            Expect(p.Reserve == new string('.', level.trayCapacity), $"Wrong reserve size on level {id}.");
            Tap(p, route[0]);
            string first = State(p);
            Expect(p.TryReserve(out _), "Could not reserve the first car.");
            Tap(p, route[1]);
            string mixed = State(p);
            RuleTests.Replay(p, Solver.Solve(p, budget).Moves);
            ShuffleAndReplay(p, 2026 + id);
            Expect(p.TryMagnet(out _), "Magnet failed with both decks occupied.");
            CheckUndo(p, mixed);
            Expect(p.Undo() && State(p) == mixed && p.Undo() && p.Undo() && State(p) == first &&
                p.Undo() && State(p) == initial && !p.CanUndo && Left(p) == (0, 1, 2, 1),
                $"Mixed history diverged on level {id}.");
            RuleTests.Replay(p, route);
        }
        Console.WriteLine("PASS  Campaign 01–05, mixed decks, solvable shuffles, magnet and complete undo");
    }
}
