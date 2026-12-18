using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace FerryPop.Editor
{
    internal static class LevelFiles
    {
        internal const string Folder = "Assets/Resources/Levels";
        internal const string StockPath = "Assets/Resources/BoosterStock.json";
        internal static readonly string[] ColorNames = { "Đỏ", "Lam", "Vàng", "Lục", "Tím", "Cam" };

        internal static string[] Paths() => !Directory.Exists(Folder) ? Array.Empty<string>() :
            Directory.GetFiles(Folder, "*.json", SearchOption.AllDirectories)
                .Select(s => s.Replace('\\', '/')).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray();

        internal static string Target(LevelData data, string source) =>
            string.IsNullOrEmpty(source) ? $"{Folder}/{data.id:D2}.json" : source;

        internal static int NextId()
        {
            var ids = new HashSet<int>();
            foreach (string path in Paths())
            {
                try { ids.Add(Parse(File.ReadAllText(path)).id); }
                catch (ArgumentException) { /* The level picker still shows invalid files for diagnosis. */ }
            }
            int id = 1;
            while (ids.Contains(id) || File.Exists($"{Folder}/{id:D2}.json")) ++id;
            return id;
        }

        internal static LevelData Parse(string json)
        {
            var level = Catalog.FromJson(json);
            EnsureGrid(level);
            level.border ??= new MapBorder();
            return level;
        }

        // Broken colors or counts are editable. Ragged rows cannot be painted safely.
        private static void EnsureGrid(LevelData level)
        {
            var rows = level.rows;
            if (rows == null || rows.Length < 1 || rows.Length > LevelData.MaxSide ||
                string.IsNullOrEmpty(rows[0]) || rows[0].Length > LevelData.MaxSide ||
                rows.Any(r => r == null || r.Length != rows[0].Length))
                throw new ArgumentException("Cần lưới chữ nhật gồm 1–7 hàng và 1–7 cột.");
        }

        internal static void Resize(LevelData level, int width, int height)
        {
            if (width < 1 || height < 1 || width > LevelData.MaxSide || height > LevelData.MaxSide)
                throw new ArgumentOutOfRangeException(nameof(width));
            var rows = new string[height];
            for (int y = 0; y < height; y++)
            {
                string row = y < level.rows.Length ? level.rows[y] : "";
                rows[y] = row.PadRight(width, '.').Substring(0, width);
            }
            BorderBrush.Resize(level.border, width, height);
            level.rows = rows;
        }

        internal static int[] Counts(LevelData level)
        {
            var totals = new int[LevelData.Colors.Length];
            foreach (string row in level.rows)
                foreach (char tile in row)
                {
                    int i = LevelData.Colors.IndexOf(tile);
                    if (i >= 0) totals[i]++;
                }
            return totals;
        }

        internal static string CheckShapeAndColors(LevelData level)
        {
            try { EnsureGrid(level); }
            catch (ArgumentException e) { return e.Message; }
            if (level.id < 1) return "ID phải là số nguyên dương.";
            if (string.IsNullOrWhiteSpace(level.title)) return "Hãy đặt tên cho bến.";
            if (level.trayCapacity < LevelData.MinCapacity || level.trayCapacity > LevelData.MaxCapacity)
                return $"Phà có {level.trayCapacity} chỗ. Hãy chọn từ {LevelData.MinCapacity} đến {LevelData.MaxCapacity} chỗ.";
            try { level.border?.Validate(level.rows); }
            catch (ArgumentException e) { return e.Message; }
            for (int y = 0; y < level.rows.Length; y++)
                for (int x = 0; x < level.rows[y].Length; x++)
                {
                    char tile = level.rows[y][x];
                    if (tile != '#' && tile != '.' && !LevelData.Colors.Contains(tile.ToString()))
                        return $"Ký hiệu '{tile}' không hợp lệ ở hàng {y+1}, cột {x+1}.";
                }
            var counts = Counts(level);
            if (counts.Sum() == 0) return "Chưa có xe. Tô ít nhất một bộ ba cùng màu.";
            var wrong = new List<string>();
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] % 3 != 0) wrong.Add(ColorNames[i] + " " + counts[i]);
            if (wrong.Count != 0)
                return "Cần bội số của 3 cho từng màu. " + string.Join(", ", wrong) + ".";
            // Keep the core rule set authoritative when runtime validation evolves.
            try { level.Validate(); }
            catch (ArgumentException e) { return e.Message; }
            return null;
        }

        internal static void CheckIds(int id, string source, IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                if (path.Equals(source, StringComparison.OrdinalIgnoreCase)) continue;
                LevelData other;
                try { other = Parse(File.ReadAllText(path)); }
                catch (ArgumentException e) { throw new InvalidDataException($"{Path.GetFileName(path)} • {e.Message}"); }
                if (other.id == id)
                    throw new InvalidDataException($"ID {id} đang dùng trong {Path.GetFileName(path)}.");
            }
        }

        internal static string Write(string path, LevelData level, string original)
        {
            level.firstClearRewards?.Validate();
            return WriteJson(path, JsonUtility.ToJson(level, true) + "\n", original);
        }

        internal static string WriteStock(string path, BoosterStock stock, string original)
        {
            stock.Validate();
            return WriteJson(path, JsonUtility.ToJson(stock, true) + "\n", original);
        }

        private static string WriteJson(string path, string json, string original)
        {
            // Re-read the file at the last possible moment. A stale editor must not
            // replace an external designer's work or use a filename already taken.
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp~";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (original == null)
                {
                    if (File.Exists(path)) throw new IOException("Tệp đã tồn tại. Hãy chọn một ID khác.");
                    File.Move(temp, path);
                }
                else
                {
                    // A file watcher can briefly lock a newly created JSON on Windows.
                    // Check for external edits before every atomic replacement attempt.
                    for (int retry = 0; ; retry++)
                    {
                        if (!File.Exists(path) || File.ReadAllText(path) != original)
                            throw new IOException("Tệp đã đổi trên đĩa. Hãy tải lại trước khi lưu.");
                        try
                        {
                            File.Replace(temp, path, null);
                            break;
                        }
                        catch (IOException) when (retry < 3 && File.Exists(temp))
                        {
                            System.Threading.Thread.Sleep(30 << retry);
                        }
                    }
                }
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            return json;
        }
    }

    internal sealed class LevelAnalysis
    {
        internal enum Outcome { Solved, Unsolvable, Unknown }
        internal Outcome Status;
        internal int[] Route;
        internal int Peak;
        // Peak counts waiting cars after a match. One more berth is needed for the arriving car.
        internal int? MinimumCapacity => Peak > 0 ? Peak + 1 : (int?)null;
        internal int Visited;

        // First find a legal win. A time-out while minimizing the peak must not
        // disqualify a proven solution or call its peak the theoretical minimum.
        internal static LevelAnalysis Analyze(LevelData level, int budget = 300000)
        {
            var game = new Puzzle(level);
            var first = Solver.Solve(game, budget);
            var analysis = new LevelAnalysis { Visited = first.Visited, Route = first.Moves };
            if (first.Moves == null)
            {
                analysis.Status = first.Exhausted ? Outcome.Unknown : Outcome.Unsolvable;
                return analysis;
            }
            analysis.Status = Outcome.Solved;
            for (int limit = LevelData.MinCapacity - 1; limit < game.Capacity - 1; limit++)
            {
                var result = Solver.Solve(game, budget, limit);
                analysis.Visited += result.Visited;
                if (result.Exhausted) return analysis;
                if (result.Moves == null) continue;
                analysis.Peak = limit;
                analysis.Route = result.Moves;
                return analysis;
            }
            analysis.Peak = game.Capacity - 1;
            return analysis;
        }

        internal Puzzle AtStep(LevelData level, int completed)
        {
            var game = new Puzzle(level);
            for (int i = 0; i < completed; i++)
                if (!game.TryMove(Route[i], out _)) throw new InvalidDataException("Đường giải không còn hợp lệ.");
            return game;
        }
    }
}
