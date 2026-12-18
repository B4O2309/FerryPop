using System;
using System.Linq;
using System.Text.Json;
using FerryPop;

internal static class RuleTests
{
    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static Puzzle Board(params string[] rows) =>
        new Puzzle(new LevelData { id = 1, title = "Test", rows = rows });

    private static Move Tap(Puzzle p, int index)
    {
        var before = (p.Cars, p.Tray, p.Reserve, p.Turns, p.Remaining, p.Status);
        Expect(p.TryPlan(index, out Move plan), $"No preview for legal move at {index}.");
        Expect(before == (p.Cars, p.Tray, p.Reserve, p.Turns, p.Remaining, p.Status), "Preview changed puzzle state.");
        Expect(p.TryMove(index, out Move move), $"Rejected legal move at {index}.");
        Expect(plan.Index == move.Index && plan.Color == move.Color && plan.Slot == move.Slot &&
            plan.Matched == move.Matched && plan.Path.SequenceEqual(move.Path), "Preview and committed move differ.");
        return move;
    }

    public static void Run()
    {
        CheckBoardValidation();
        CheckBorderValidation();
        CheckBorderRoutes();
        CheckCapacity();
        CheckRoads();
        CheckRoutePreview();
        CheckBlockers();
        CheckGrouping();
        CheckLastSlot();
        CheckSearch();
        BoosterTests.Run();
        ProgressTests.Run();
    }

    private static void CheckBoardValidation()
    {
        void Reject(params string[] rows)
        {
            try { Board(rows); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException($"Invalid board accepted: {string.Join("/", rows)}");
        }
        Reject();
        Reject("RRR", "..");
        Reject("RRR.....");
        Reject("...");
        Reject("RRX");
        Reject("RR");
    }

    private static void CheckCapacity()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var level = JsonSerializer.Deserialize<LevelData>(
            @"{""id"":1,""title"":""Legacy"",""rows"":[""BBYYGGR"",""BGYRR##""]}", options);
        Expect(new Puzzle(level).Capacity == 7, "Legacy JSON must default to seven berths.");
        foreach (int invalid in new[] { -1, 0, 1, 2, 8 })
        {
            level.trayCapacity = invalid;
            try { level.Validate(); }
            catch (ArgumentException) { continue; }
            throw new InvalidOperationException($"Invalid capacity accepted: {invalid}");
        }

        // Each prefix of BBYYGGR has a blue pair. With one berth left, the next
        // top-row car loses, while the blue directly below can clear the pair.
        for (int capacity = 3; capacity <= 7; capacity++)
        {
            level.trayCapacity = capacity;
            var p = new Puzzle(level);
            for (int i = 0; i < capacity - 1; i++) Tap(p, i);
            var copy = p.Clone();
            Expect(p.Capacity == capacity && copy.Capacity == capacity, "Puzzle lost its berth count.");
            Tap(copy, capacity - 1);
            Expect(copy.Status == GameStatus.Lost && copy.Tray.Length == capacity, "Full tray must lose.");
            Expect(copy.Undo() && copy.Tray == p.Tray && copy.Status == GameStatus.Playing, "Undo full tray.");
            Expect(Tap(copy, 7).Matched && copy.Status == GameStatus.Playing && copy.Tray.Length == capacity - 3,
                "Last-slot triple must clear before loss.");
            Expect(copy.Undo() && copy.Tray == p.Tray && copy.CanMove(7), "Undo last-slot triple.");
            var hint = Solver.Solve(p);
            Expect(p.Turns == capacity - 1 && p.Tray.Length == capacity - 1, "Hint changed live tray.");
            Replay(p, hint.Moves);
        }

        // This board needs three waiting cars plus a berth for the next one.
        level.rows = new[] { "RRR", "BYB", "YBY" };
        level.trayCapacity = 3;
        var small = new Puzzle(level);
        level.trayCapacity = 4;
        var tooSmall = Solver.Solve(small, peakLimit: 6);
        Expect(tooSmall.Moves == null && !tooSmall.Exhausted, "A loose peak limit must not expand a tray.");
        var larger = new Puzzle(level);
        Replay(larger, Solver.Solve(larger).Moves);
    }

    private static void CheckBorderValidation()
    {
        var level = new LevelData { id = 1, title = "Rim", rows = new[] { "...", "..#", "RRR" } };
        void Reject(MapBorder bad)
        {
            level.border = bad;
            try { level.Validate(); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException("Invalid map border accepted.");
        }
        level.border = null;
        Expect(!new Puzzle(level).Border.Active, "Null border must use the legacy layout.");
        level.border = new MapBorder { mask = null };
        Expect(!new Puzzle(level).Border.Active, "Null mask must be empty.");
        level.border = new MapBorder { thickness = 50, left = 50, right = 50, top = 50, bottom = 50 };
        var inset = new Puzzle(level);
        Expect(inset.Border.Active && inset.Available().SequenceEqual(Board(level.rows).Available()),
            "Physical insets alone changed legal moves.");
        Reject(new MapBorder { thickness = 51 });
        Reject(new MapBorder { left = -1 });
        Reject(new MapBorder { right = int.MaxValue });
        Reject(new MapBorder { top = int.MinValue });
        Reject(new MapBorder { bottom = 51 });

        var malformed = new MapBorder { mask = new[] { null, "X", ".." } };
        Expect(!malformed.Contains(0, 0) && !malformed.Contains(1, 1) && !malformed.Contains(-1, 1) &&
            !malformed.Contains(0, -1) && !malformed.Contains(0, 3), "Invalid mask access in editor.");
        Reject(malformed);
        Reject(new MapBorder { mask = new[] { "..." } });
        Reject(new MapBorder { mask = new[] { "...", "..", "..." } });
        Reject(new MapBorder { mask = new[] { "X?X", "...", "..." } });
        Reject(new MapBorder { mask = new[] { "XXX", "...", "..." } }); // sealed top
        Reject(new MapBorder { mask = new[] { "...", "..X", "..." } }); // obstacle
        Reject(new MapBorder { mask = new[] { "...", "...", "..X" } }); // car
        Reject(new MapBorder { mask = new[] { "X..", ".X.", "..." } }); // diagonal island
        level.border = new MapBorder { mask = new[] { "X..", "XX.", "..." } };
        level.Validate();
        Expect(level.border.Active, "A shaped border must work even at zero inset.");
    }

    private static void CheckBorderRoutes()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var level = JsonSerializer.Deserialize<LevelData>(
            @"{""id"":1,""title"":""Channel"",""rows"":[""..."",""RRR"",""...""],
               ""border"":{""left"":14,""mask"":[""X.X"",""..."",""...""]}}", options);
        var p = new Puzzle(level);
        Expect(p.IsBorder(0) && p.IsBorder(2) && !p.IsBorder(1) && !p.IsBorder(-1) && !p.IsBorder(64) &&
            p[0] == '.' && p.Remaining == 3, "The rim changed the source indices or occupied a tile.");
        Expect(p.Available().SequenceEqual(new[] { 4 }) && !p.TryPlan(0, out _) &&
            !p.TryMove(3, out _) && p.Blockers(3).SequenceEqual(new[] { 4 }),
            "The side cars must exit through the centre car.");
        level.border.mask[0] = "...";
        level.border.left = 0;
        var copy = p.Clone();
        var settings = copy.Border;
        settings.mask[0] = "...";
        Expect(copy.IsBorder(0) && copy.Border.Contains(2, 0) && p.Border.left == 14,
            "A draft or returned setting mutated a board snapshot.");
        Tap(copy, 4);
        Expect(Tap(copy, 3).Path.SequenceEqual(new[] { 3, 4, 1 }), "A turn cut through the perimeter.");
        Expect(copy.Undo() && copy.Undo() && copy.IsBorder(0) && !copy.CanMove(3) && p.Turns == 0,
            "Undo or clone changed the border.");
        Replay(p, Solver.Solve(p).Moves);

        level.rows = new[] { "...", "...", "RRR" };
        level.border.mask = new[] { "...", "XXX", "..." };
        var closed = new Puzzle(level);
        var result = Solver.Solve(closed);
        Expect(closed.Status == GameStatus.Lost && closed.Blockers(6).Length == 0 &&
            result.Moves == null && !result.Exhausted, "Solver crossed a solid boundary.");
        level.border.mask[1] = "X.X";
        var reopened = new Puzzle(level);
        Replay(reopened, Solver.Solve(reopened).Moves);
    }

    private static void CheckRoads()
    {
        var p = Board("R#.", "B#B", "RB.", "##R");
        Expect(p.Available().SequenceEqual(new[] { 0, 5 }), "Paths must start at the top and stop at cars.");
        Expect(!p.TryMove(7, out _) && !p.TryMove(-1, out _) && !p.TryMove(64, out _), "Illegal tap accepted.");
        Expect(p.Turns == 0 && !p.Undo() && p.Remaining == 6, "Illegal tap changed history.");
        Tap(p, 5);
        Expect(Tap(p, 7).Path.SequenceEqual(new[] { 7, 8, 5, 2 }), "Expected a turn through a vacant lane.");
        Expect(!Board("#..", "R#R", "R##").CanMove(3), "Row wrap or diagonal escape.");
    }

    private static void CheckRoutePreview()
    {
        // Two open lanes on a legacy board without a border mask.
        var p = Board("#Y###P#", "#B###G#", "PGRYOBY", "YROOYRR", "RGRBGPO", "RBOBYRP", "GPPORBG");
        foreach (int i in new[] { 1, 5, 8, 12, 15, 22, 29 }) Tap(p, i);
        int[] before = p.Available();
        foreach (int i in new[] { -1, 0, 5, 18, 49 })
            Expect(!p.TryPlan(i, out Move invalid) && invalid == null, "Invalid car has a route.");
        Expect(p.TryPlan(19, out Move blue) && blue.Path.SequenceEqual(new[] { 19, 12, 5 }) &&
            blue.Color == 'B' && blue.Slot == 3 && !blue.Matched, "Blue must enter beside the first blue.");
        Expect(p.Blockers(18).SequenceEqual(new[] { 19 }), "Blue blocks the right turn from orange.");
        Expect(p.Turns == 7 && p.Tray == "YPBR" && before.SequenceEqual(p.Available()), "Preview opened a lane.");
        Tap(p, 19);
        Expect(p.Blockers(18).Length == 0, "An open route should have no blockers.");
        Expect(p.Available().Except(before).SequenceEqual(new[] { 18, 20, 26 }), "Expected three new entrances.");
        Expect(p.TryPlan(18, out Move orange) && orange.Path.SequenceEqual(new[] { 18, 19, 12, 5 }) &&
            orange.Color == 'O' && orange.Slot == 5 && !orange.Matched, "Orange must turn into the right lane.");
        Tap(p, 18);
        Expect(p.Undo() && p.Undo() && !p.TryPlan(18, out _) && before.SequenceEqual(p.Available()),
            "Undo must close the branch and invalidate the preview.");
    }

    private static void CheckBlockers()
    {
        var lane = Board("R", "R", "R");
        Expect(lane.Blockers(2).SequenceEqual(new[] { 0, 1 }), "Clear cars from the exit first.");
        var detour = Board("R#.", "R#.", "R.B", "#BB");
        Expect(detour.Blockers(6).SequenceEqual(new[] { 8 }), "Prefer a longer path with fewer blockers.");
        foreach (int i in new[] { -1, 0, 1, 2, 12 })
            Expect(detour.Blockers(i).Length == 0, "No blockers for open, empty or invalid cells.");
        Expect(Board("R#B", ".#.", "R..", "RBB").Blockers(6).SequenceEqual(new[] { 0 }),
            "Break blocker ties by distance.");
        Expect(Board("###", "RRR").Blockers(4).Length == 0, "Cannot route through crates.");
        Expect(detour.Turns == 0 && !detour.Undo() && detour.Remaining == 6, "Blockers changed game state.");
    }

    private static void CheckGrouping()
    {
        var p = Board("RBR", "BRB");
        Tap(p, 0);
        Tap(p, 1);
        var second = Tap(p, 2);
        Expect(!second.Matched && second.Slot == 1 && p.Tray == "RRB", "Colors must stay together.");
        var third = Tap(p, 4);
        Expect(third.Matched && third.Slot == 2 && p.Tray == "B", "Wrong insertion or triple.");
        Tap(p, 3);
        Tap(p, 5);
        Expect(p.Status == GameStatus.Won && p.Tray == "" && p.Available().Length == 0, "Win condition.");
        Expect(p.Undo() && p.Status == GameStatus.Playing && p.Tray == "BB", "Undo after a win.");
    }

    private static void CheckLastSlot()
    {
        var p = Board("BBYYGGR", "BGYRR##");
        for (int i = 0; i < 6; i++) Tap(p, i);
        var branch = p.Clone();

        Tap(p, 6);
        Expect(p.Status == GameStatus.Lost && p.Tray == "BBYYGGR", "Seventh non-match must lose.");
        Expect(!p.TryMove(7, out _) && p.Available().Length == 0, "No moves after loss.");
        Expect(p.Undo() && p.Tray == "BBYYGG" && p[6] == 'R' && p.CanMove(7), "Undo after a loss.");

        var move = Tap(branch, 7);
        Expect(move.Matched && branch.Status == GameStatus.Playing && branch.Tray == "YYGG",
            "Matching on the seventh tap must clear before loss.");
        Expect(branch.Undo() && branch.Undo() && p.Turns == 6 && p.Tray == "BBYYGG", "Clone shares history.");
    }

    private static void CheckSearch()
    {
        var blocked = Board("###", "RRR");
        var impossible = Solver.Solve(blocked);
        Expect(blocked.Status == GameStatus.Lost && impossible.Moves == null && !impossible.Exhausted,
            "Unreachable cars must be distinguished from search timeout.");
        var p = Board("RRR", "BYB", "YBY");
        var timeout = Solver.Solve(p, 1);
        Expect(timeout.Exhausted && timeout.Moves == null && timeout.Visited == 1, "Budget not respected.");
        Expect(Solver.Solve(p, peakLimit: 2).Moves == null, "Peak restriction ignored.");
        Tap(p, 1);
        var route = Solver.Solve(p);
        Expect(p.Tray == "R" && p.Turns == 1 && p[1] == '.', "Solver changed caller state.");
        Replay(p, route.Moves);
    }

    public static void Replay(Puzzle start, int[] route, int peak = LevelData.MaxCapacity - 1)
    {
        var p = start.Clone();
        Expect(route != null && route.Length == p.Remaining + p.ReserveCount,
            "Solution length must equal the cars on the map and in reserve.");
        foreach (int index in route)
        {
            string reserve = p.Reserve;
            var move = Tap(p, index);
            Expect(move.Slot >= 0 && move.Slot < p.Capacity, "Move selected an unavailable berth.");
            Expect(p.Tray.Length < p.Capacity && p.Tray.Length <= peak, "Route exceeds peak limit.");
            int[] path = move.Path;
            if (index < 0)
            {
                int slot = -index - 1;
                Expect(move.Index == index && reserve[slot] == move.Color && p.Reserve[slot] == '.' && path.Length == 0,
                    "Solver used the wrong reserve slot or tried to drive it through the yard.");
                continue;
            }
            Expect(path[0] == index && path[^1] < p.Width, "Route must reach a top exit.");
            for (int i = 1; i < path.Length; i++)
            {
                int a = path[i - 1], b = path[i];
                int distance = Math.Abs(a % p.Width - b % p.Width) + Math.Abs(a / p.Width - b / p.Width);
                Expect(distance == 1 && p[b] == '.' && !p.IsBorder(b),
                    "Path crosses a blocked cell or skips a turn.");
            }
        }
        Expect(p.Status == GameStatus.Won && p.Remaining == 0 && p.ReserveCount == 0 && p.Tray == "",
            "Route did not finish.");
    }
}
