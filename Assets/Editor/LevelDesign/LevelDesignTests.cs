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

        [MenuItem("Ferry Pop/Tests/Level Editor")]
        public static void Run()
        {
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
