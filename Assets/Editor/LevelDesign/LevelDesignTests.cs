using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public static class LevelDesignTests
    {
        private static void Expect(bool passes, string message)
        {
            if (!passes) throw new InvalidDataException("Level Editor test failed / " + message);
        }

        private static void Reject(Action action, string name)
        {
            try { action(); }
            catch (ArgumentException) { return; }
            catch (IOException) { return; }
            catch (InvalidDataException) { return; }
            throw new InvalidDataException("Expected rejection / " + name);
        }

        private static LevelData Board(params string[] rows) =>
            new LevelData { id = 6, title = "Cảng Trăng", tip = "Tìm lối giữa.", rows = rows };

        private static void CheckCoverage(string[] rows)
        {
            var seen = new bool[rows.Length, rows[0].Length];
            foreach (RectInt rect in DeckBlocks.Group(rows))
            {
                Expect(rect.width >= 1 && rect.height >= 1, "empty obstacle group");
                foreach (Vector2Int cell in rect.allPositionsWithin)
                {
                    Expect(!seen[cell.y, cell.x] && rows[cell.y][cell.x] == '#',
                        "groups must not overlap, cover a car or fill an opening");
                    seen[cell.y, cell.x] = true;
                }
            }
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    Expect(seen[y, x] == (rows[y][x] == '#'), "missing obstacle cell");
        }

        private static void CheckObstacleStamps()
        {
            string[] blank = { ".......", "......." };
            var side = new ObstacleStamp(StampShape.Bar, 2, turns: 1);
            var island = new ObstacleStamp(StampShape.Rectangle, 3, 2);
            var cells = side.Paint(blank, 0, 0);
            cells = side.Paint(cells, 6, 0);
            cells = island.Paint(cells, 2, 0);
            Expect(blank.All(row => row == "......."), "painting retains the original undo snapshot");
            Expect(cells.All(row => row == "#.###.#"), "dual exits around a central island");
            Expect(island.Paint(cells, 2, 0) == cells, "repeat stroke creates no history");
            Expect(island.Paint(cells, 5, 0) == cells && island.Paint(cells, -1, 0) == cells &&
                island.Paint(cells, 1, 1) == cells, "out-of-bounds stamp must not clip");
            var groups = DeckBlocks.Group(cells);
            Expect(groups.Count == 3 && groups.Any(rect => rect == new RectInt(2, 0, 3, 2)),
                "one engine cover and two bumpers");
            CheckCoverage(cells);
            CheckCoverage(new[] { "#######", "#######", "#...#.#", "#...#.#", "#######", "#.....#", "#.....#" });
            for (int w=1; w<=LevelData.MaxSide; w++)
            for (int h=1; h<=LevelData.MaxSide; h++)
                CheckCoverage(Enumerable.Repeat(new string('#',w),h).ToArray());
            var hole = ObstacleStamp.Single.Paint(cells, 3, 0, '.');
            Expect(hole[0] == "#.#.#.#" && hole[1] == cells[1], "erase one tile out of the island");
            CheckCoverage(hole);

            string[] sample = { ".R.", ".B.", "...", "..." };
            var u = new ObstacleStamp(StampShape.U, 3, 3);
            var open = u.Paint(sample, 0, 0);
            Expect(open.SequenceEqual(new[] { "#R#", "#B#", "###", "..." }), "preserve cars inside U");
            var bend = new ObstacleStamp(StampShape.L, 4, 2, 1);
            Expect(bend.Paint(sample, 1, 0).SequenceEqual(new[] { ".##", ".#.", ".#.", ".#." }),
                "rotate a non-square L clockwise");
            for (int rotation = 0; rotation < 4; rotation++)
            {
                var stamp = new ObstacleStamp(StampShape.U, 4, 3, rotation);
                var rows = stamp.Paint(new[] { "....", "....", "....", "...." }, 0, 0);
                Expect(rows.Sum(line => line.Count(c => c == '#')) == 8, "rotated U area");
                CheckCoverage(rows);
            }
            var clipped = new ObstacleStamp(StampShape.U, 1, 99);
            Expect(clipped.Width == 3 && clipped.Height == LevelData.MaxSide, "clamp stamp size");
            var level = Board(cells[0], cells[1], "RRR....");
            var check = LevelFiles.Parse(JsonUtility.ToJson(level));
            Expect(check.rows.SequenceEqual(level.rows) &&
                LevelAnalysis.Analyze(check).Status == LevelAnalysis.Outcome.Solved, "stamp round trip and play");
            Debug.Log("[Level Editor] PASS obstacle stamps, rotation, grouping, boundaries and JSON.");
        }

        private static void CheckCapacity()
        {
            const string legacy = "{\"id\":1,\"title\":\"Bến cũ\",\"rows\":[\"RRR\"]}";
            var old = LevelFiles.Parse(legacy);
            Expect(old.trayCapacity == LevelData.MaxCapacity && new Puzzle(old).Capacity == old.trayCapacity,
                "missing capacity uses the original ferry");
            foreach (int n in new[] { 0, LevelData.MinCapacity - 1, LevelData.MaxCapacity + 1 })
            {
                var bad = LevelFiles.Parse(legacy.Replace("{", "{\"trayCapacity\":" + n + ","));
                Expect(bad.trayCapacity == n && LevelFiles.CheckShapeAndColors(bad) != null,
                    "invalid capacity must remain visible for correction");
                Reject(bad.Validate, "invalid capacity " + n);
            }
            old.trayCapacity = LevelData.MinCapacity;
            var small = LevelAnalysis.Analyze(old);
            Expect(small.MinimumCapacity == 3 && small.AtStep(old, 3).Status == GameStatus.Won,
                "last berth clears a triple");

            // One column fixes the order. RBRB leaves four waiting, then R needs a fifth berth.
            var line = Board("R", "B", "R", "B", "R", "B");
            for (int n = LevelData.MinCapacity; n <= LevelData.MaxCapacity; n++)
            {
                line.trayCapacity = n;
                var restored = LevelFiles.Parse(JsonUtility.ToJson(line));
                Expect(restored.trayCapacity == n, "history and duplicate snapshot " + n);
                var check = LevelAnalysis.Analyze(restored);
                if (n < 5)
                {
                    Expect(check.Status == LevelAnalysis.Outcome.Unsolvable && check.MinimumCapacity == null,
                        "reject a full ferry with no triple");
                    continue;
                }
                Expect(check.MinimumCapacity == 5 && check.AtStep(restored, 4).Tray.Length == 4 &&
                    check.AtStep(restored, 5).Tray.Length == 2 && check.AtStep(restored, 6).Status == GameStatus.Won,
                    "minimum capacity and scrubbed replay " + n);
            }
            Debug.Log("[Level Editor] PASS legacy, invalid and per-level capacities, minimum and replay.");
        }

        private static void CheckBoosters()
        {
            const string legacy = "{\"id\":1,\"title\":\"Bến cũ\",\"rows\":[\"RRR\"]}";
            LevelData Parse(string limits) => LevelFiles.Parse(legacy.Replace("{", "{\"boosters\":" + limits + ","));
            bool Defaults(BoosterLimits b) => b.undo == 3 && b.shuffle == 1 && b.reserve == 2 && b.magnet == 1;

            var level = LevelFiles.Parse(legacy);
            Expect(Defaults(level.boosters) && Defaults(Parse("null").boosters), "legacy and null allowances");
            level.boosters = null;
            Expect(Defaults(level.GetBoosterLimits()), "runtime fallback for missing limits");
            level = Parse("{\"undo\":0,\"magnet\":99}");
            Expect(level.boosters.undo == 0 && level.boosters.magnet == BoosterLimits.MaxUses &&
                level.boosters.shuffle == 1 && level.boosters.reserve == 2, "partial settings retain explicit zeros");
            var spent = level.GetBoosterLimits();
            spent.magnet--;
            Expect(level.GetBoosterLimits().magnet == 99, "a playthrough cannot spend the next attempt's uses");

            foreach (string key in new[] { "undo", "shuffle", "reserve", "magnet" })
                foreach (int n in new[] { -1, BoosterLimits.MaxUses + 1 })
                {
                    var bad = Parse("{\"" + key + "\":" + n + "}");
                    Expect(LevelFiles.CheckShapeAndColors(bad) != null, "editor rejects invalid " + key);
                    Reject(bad.Validate, "invalid " + key + " " + n);
                }

            level.boosters = new BoosterLimits { undo = 0, shuffle = 0, reserve = 0, magnet = 0 };
            LevelFiles.Resize(level, 4, 2);
            var duplicate = LevelFiles.Parse(JsonUtility.ToJson(level));
            Expect(duplicate.boosters.undo == 0 && duplicate.boosters.shuffle == 0 &&
                duplicate.boosters.reserve == 0 && duplicate.boosters.magnet == 0 &&
                LevelAnalysis.Analyze(duplicate).Status == LevelAnalysis.Outcome.Solved,
                "resizing, undo snapshots, duplication and solver allow all boosters off");
            Debug.Log("[Level Editor] PASS booster defaults, limits, independent attempts and disabled boosters.");
        }

        private static void CheckBorder()
        {
            var old = LevelFiles.Parse("{\"id\":1,\"title\":\"Bến cũ\",\"rows\":[\"RRR\"]}");
            Expect(!old.border.Active, "legacy board has no additional rim");
            var level = Board(".....", ".#...", "RRR..", ".....");
            level.border = new MapBorder { thickness = 10, left = 25, right = 5, top = 18, bottom = 30 };
            var grid = LevelEditorWindow.FitGrid(new Rect(0, 0, 500, 400), 5, 4, level.border,
                out var outer, out float cell);
            Expect(Mathf.Abs((grid.x-outer.x)/cell - .35f) < .001f &&
                Mathf.Abs((outer.xMax-grid.xMax)/cell - .15f) < .001f &&
                Mathf.Abs((grid.y-outer.y)/cell - .28f) < .001f &&
                Mathf.Abs((outer.yMax-grid.yMax)/cell - .4f) < .001f, "live editor rim insets");
            string Paint(int x, int y, bool erase = false)
            {
                level.border = BorderBrush.Paint(level.border, level.rows, x, y, erase, out string issue);
                return issue;
            }

            var initial = level.border;
            Expect(Paint(0, 2) != null && Paint(1, 1) != null && Paint(2, 1) != null &&
                initial == level.border, "rim may not overwrite cars, obstacles, or start inside");
            Expect(Paint(4, 1) == null && Paint(3, 1) == null && !initial.Contains(4, 1),
                "grow the perimeter without mutating the previous snapshot");
            Expect(Paint(4, 1, true) != null && level.border.Contains(4, 1), "refuse detached islands");
            var bar = new ObstacleStamp(StampShape.Bar, 2);
            Expect(bar.Paint(level.rows, 2, 1, '#', level.border) == level.rows &&
                ObstacleStamp.Single.Paint(level.rows, 4, 1, 'B', level.border) == level.rows,
                "no partial stamp or vehicle on the border");
            Expect(Paint(3, 1, true) == null && Paint(4, 1, true) == null, "peel back the contour");
            for (int x = 0; x < 4; x++) Expect(Paint(x, 0) == null, "narrow the top exit");
            Expect(Paint(4, 0) != null && !level.border.Contains(4, 0), "keep at least one exit");

            var copy = LevelFiles.Parse(JsonUtility.ToJson(level));
            Expect(copy.border.mask.SequenceEqual(level.border.mask) && copy.border.left == 25 &&
                copy.border.thickness == 10 && copy.border.top == 18, "border JSON round trip");
            var solution = LevelAnalysis.Analyze(copy);
            Expect(solution.Route?.Length == 3, "solver through a single door");
            for (int i = 0; i < 3; i++)
            {
                var step = solution.AtStep(copy, i);
                Expect(step.TryPlan(solution.Route[i], out var move) &&
                    move.Path.Last() == 4 && !move.Path.Any(step.IsBorder), "replay follows the open door");
            }
            copy.border.mask = new[] { "..." };
            Expect(LevelFiles.CheckShapeAndColors(copy) != null &&
                BorderBrush.Paint(copy.border, copy.rows, 0, 0, false, out _) == copy.border,
                "malformed imported rim remains safe to preview and reset");
            var grow = Board("....", "....", "RRR.", "....");
            grow.border.mask = new[] { "....", "..XX", "....", ".X.." };
            LevelFiles.Resize(grow, 5, 5);
            Expect(grow.border.mask[1] == "..XXX" && grow.border.mask[4] == ".X..." &&
                LevelFiles.CheckShapeAndColors(grow) == null, "keep right and bottom edges attached");
            LevelFiles.Resize(grow, 3, 3);
            Expect(grow.border.mask.SequenceEqual(new[] { "...", "..X", "..." }) &&
                LevelFiles.CheckShapeAndColors(grow) == null, "crop mask with the board");
            Debug.Log("[Level Editor] PASS border brush, insets, resize, conflicts, JSON and constrained replay.");
        }

        [MenuItem("Ferry Pop/Tests/Level Editor")]
        public static void Run()
        {
            CheckObstacleStamps();
            CheckCapacity();
            CheckBoosters();
            CheckBorder();
            var sample = Board("BB#YR", "G...B", "YRGYG", "##R##");
            LevelFiles.CheckIds(sample.id, "", Array.Empty<string>());
            Expect(LevelFiles.CheckShapeAndColors(sample) == null, "valid sample");
            Expect(LevelFiles.CheckShapeAndColors(Board("RRG")) != null, "count by color");
            Expect(LevelFiles.CheckShapeAndColors(Board("RR?")) != null, "tile symbol");
            Expect(LevelFiles.CheckShapeAndColors(Board("...")) != null, "empty");
            Expect(LevelFiles.CheckShapeAndColors(Board("RRR", "..")) != null, "rectangular");
            Expect(LevelFiles.CheckShapeAndColors(Board("RRR.....")) != null, "maximum side");
            var invalid = Board("RRR");
            invalid.id = 0;
            Expect(LevelFiles.CheckShapeAndColors(invalid) != null, "positive id");
            invalid.id = 1;
            invalid.title = " ";
            Expect(LevelFiles.CheckShapeAndColors(invalid) != null, "title");
            var edit = Board("R#.", "BR.");
            LevelFiles.Resize(edit, 4, 3);
            Expect(edit.rows.SequenceEqual(new[] { "R#..", "BR..", "...." }), "grow");
            LevelFiles.Resize(edit, 2, 1);
            Expect(edit.rows.Single() == "R#", "shrink");
            Reject(() => LevelFiles.Resize(edit, 0, 5), "invalid resize");
            var blocked = LevelAnalysis.Analyze(Board("###", "RRR"));
            Expect(blocked.Status == LevelAnalysis.Outcome.Unsolvable, "blocked");
            var limited = LevelAnalysis.Analyze(sample, 1);
            Expect(limited.Status == LevelAnalysis.Outcome.Unknown, "budget");

            // Exercise real writes outside Assets. Keep the campaign and its GUIDs intact.
            string folder = Path.Combine("Temp", "FerryPopTests");
            string file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string saved = LevelFiles.Write(file, sample, null);
                var check = LevelFiles.Parse(File.ReadAllText(file));
                Expect(check.title == sample.title && check.rows.SequenceEqual(sample.rows), "UTF-8 round trip");
                var solution = LevelAnalysis.Analyze(check);
                Expect(solution.Route?.Length == 12 && solution.AtStep(check, 12).Status == GameStatus.Won,
                    "new level replay");
                Reject(() => LevelFiles.CheckIds(6, "", new[] { file }), "duplicate id");
                LevelFiles.CheckIds(6, file, new[] { file });
                Reject(() => LevelFiles.Write(file, check, null), "target already exists");
                check.title = "Bến thử";
                check.trayCapacity = 5;
                check.border.thickness = 12;
                check.boosters = new BoosterLimits { undo = 0, shuffle = 4, reserve = 6, magnet = 99 };
                LevelFiles.Write(file, check, saved);
                Reject(() => LevelFiles.Write(file, sample, saved), "stale overwrite");
                var edited = LevelFiles.Parse(File.ReadAllText(file));
                Expect(edited.title == check.title && edited.trayCapacity == check.trayCapacity &&
                    edited.border.thickness == 12, "preserve newer title, capacity and rim");
                var playTest = Catalog.FromJson(JsonUtility.ToJson(edited));
                Expect(playTest.boosters.undo == 0 && playTest.boosters.shuffle == 4 &&
                    playTest.boosters.reserve == 6 && playTest.boosters.magnet == 99,
                    "save, reload and playtest with independent limits");
            }
            finally
            {
                if (File.Exists(file)) File.Delete(file);
            }

            foreach (LevelData level in Catalog.Load())
            {
                CheckCoverage(level.rows);
                var result = LevelAnalysis.Analyze(level);
                Expect(result.Route != null, "campaign solution " + level.id);
                int peak = 0;
                for (int i = 0; i <= result.Route.Length; i++)
                {
                    var preview = result.AtStep(level, i);
                    peak = Math.Max(peak, preview.Tray.Length);
                    Expect(preview.Capacity == level.trayCapacity && preview.Tray.Length < preview.Capacity,
                        "campaign capacity at step " + i);
                    Expect(preview.Turns == i, "scrub to step " + i);
                    if (i == result.Route.Length) Expect(preview.Status == GameStatus.Won, "win");
                }
                Expect(result.Peak == 0 || peak == result.Peak, "preview peak " + level.id);
                Debug.Log($"[Level Editor] {level.id} • {result.Route.Length} moves • " +
                    $"minimum capacity {result.MinimumCapacity} • configured {level.trayCapacity}");
            }
            Debug.Log("[Level Editor] PASS validation, file protection, UTF-8 round trip, solver and preview.");
        }
    }
}
