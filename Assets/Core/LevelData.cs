using System;

namespace FerryPop
{
    [Serializable]
    public sealed class BoosterLimits
    {
        public const int MaxUses = 99;
        public int undo = 3;
        public int shuffle = 1;
        public int reserve = 2;
        public int magnet = 1;

        public BoosterLimits Copy() => (BoosterLimits)MemberwiseClone();

        public void Validate()
        {
            void Check(int uses, string name)
            {
                if (uses < 0 || uses > MaxUses)
                    throw new ArgumentException($"Số lượt {name} phải từ 0 đến {MaxUses}.");
            }
            Check(undo, "Hoàn tác");
            Check(shuffle, "Tráo xe");
            Check(reserve, "Dự bị");
            Check(magnet, "Nam châm");
        }
    }

    // Public fields allow Unity JsonUtility and the standalone checker to read the same file.
    [Serializable]
    public sealed class LevelData
    {
        public const string Colors = "RBYGPO";
        public const int MaxSide = 7;
        public const int MinCapacity = 3;
        public const int MaxCapacity = 7;

        public int id;
        public string title;
        public string tip;
        public int trayCapacity = MaxCapacity;
        public BoosterLimits boosters = new BoosterLimits();
        public MapBorder border = new MapBorder();
        public string[] rows;

        // Each attempt spends its own allowance, leaving the authored level intact.
        public BoosterLimits GetBoosterLimits() => boosters?.Copy() ?? new BoosterLimits();

        public void Validate()
        {
            if (id < 1) throw new ArgumentException("Level id must be positive.");
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException($"Level {id}: missing title.");
            if (trayCapacity < MinCapacity || trayCapacity > MaxCapacity)
                throw new ArgumentException($"Level {id}: trayCapacity must be {MinCapacity}–{MaxCapacity}.");
            boosters?.Validate();
            if (rows == null || rows.Length < 1 || rows.Length > MaxSide)
                throw new ArgumentException($"Level {id}: expected 1–{MaxSide} rows.");

            int width = rows[0]?.Length ?? 0;
            if (width < 1 || width > MaxSide)
                throw new ArgumentException($"Level {id}: expected 1–{MaxSide} columns.");

            int[] counts = new int[Colors.Length];
            bool hasCars = false;
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y] == null || rows[y].Length != width)
                    throw new ArgumentException($"Level {id}: row {y + 1} must be {width} cells wide.");
                for (int x = 0; x < width; x++)
                {
                    char tile = rows[y][x];
                    if (tile == '.' || tile == '#') continue;
                    int color = Colors.IndexOf(tile);
                    if (color < 0)
                        throw new ArgumentException($"Level {id}: unknown tile '{tile}' at ({x + 1},{y + 1}).");
                    counts[color]++;
                    hasCars = true;
                }
            }

            border?.Validate(rows);
            if (!hasCars) throw new ArgumentException($"Level {id}: empty board.");
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] % 3 != 0)
                    throw new ArgumentException($"Level {id}: {counts[i]} cars of color {Colors[i]}, expected a multiple of 3.");
        }
    }
}
