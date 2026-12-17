using System;
using System.Linq;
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
        Expect(p.TryMove(index, out Move move), $"Rejected legal move at {index}.");
        return move;
    }

    public static void Run()
    {
        CheckBoardValidation();
        CheckRoads();
        CheckGrouping();
        CheckLastSlot();
        CheckSearch();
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

    public static void Replay(Puzzle start, int[] route, int peak = Puzzle.Capacity - 1)
    {
        var p = start.Clone();
        Expect(route != null && route.Length == p.Remaining, "Solution length must equal remaining cars.");
        foreach (int index in route)
        {
            var move = Tap(p, index);
            int[] path = move.Path;
            Expect(path[0] == index && path[^1] < p.Width, "Route must reach a top exit.");
            for (int i = 1; i < path.Length; i++)
            {
                int a = path[i - 1], b = path[i];
                int distance = Math.Abs(a % p.Width - b % p.Width) + Math.Abs(a / p.Width - b / p.Width);
                Expect(distance == 1 && p[b] == '.', "Path crosses a blocked cell or skips a turn.");
            }
            Expect(p.Tray.Length <= peak, "Route exceeds peak limit.");
        }
        Expect(p.Status == GameStatus.Won && p.Remaining == 0 && p.Tray == "", "Route did not finish.");
    }
}
