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
            Expect(cells.All(row => row == "#.###.#"), "level five exits");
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

        [MenuItem("Ferry Pop/Tests/Level Editor")]
        public static void Run()
        {
            CheckObstacleStamps();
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
                LevelFiles.Write(file, check, saved);
                Reject(() => LevelFiles.Write(file, sample, saved), "stale overwrite");
                Expect(LevelFiles.Parse(File.ReadAllText(file)).title == check.title, "preserve newer edit");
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
                    Expect(preview.Turns == i, "scrub to step " + i);
                    if (i == result.Route.Length) Expect(preview.Status == GameStatus.Won, "win");
                }
                Expect(result.Peak == 0 || peak == result.Peak, "preview peak " + level.id);
                Debug.Log($"[Level Editor] {level.id} • {result.Route.Length} moves • min peak {result.Peak}");
            }
            Debug.Log("[Level Editor] PASS validation, file protection, UTF-8 round trip, solver and preview.");
        }
    }
}
