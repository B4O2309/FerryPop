using System;

namespace FerryPop
{
    // Insets change the physical size of the deck. The optional cell mask
    // changes its topology without moving or renumbering any cars.
    [Serializable]
    public sealed class MapBorder
    {
        public const int MaxPercent = 50;
        public int thickness, left, right, top, bottom;
        public string[] mask = Array.Empty<string>();

        public bool Active => thickness != 0 || left != 0 || right != 0 || top != 0 || bottom != 0 ||
            (mask != null && Array.Exists(mask, row => row != null && row.IndexOf('X') >= 0));

        // Drawing the editor must be safe even while repairing a bad JSON file.
        public bool Contains(int x, int y) =>
            mask != null && y >= 0 && y < mask.Length && mask[y] != null &&
            x >= 0 && x < mask[y].Length && mask[y][x] == 'X';

        public MapBorder Copy()
        {
            var copy = (MapBorder)MemberwiseClone();
            copy.mask = mask == null ? Array.Empty<string>() : (string[])mask.Clone();
            return copy;
        }

        public void Validate(string[] rows)
        {
            void Percent(int n, string label)
            {
                if (n < 0 || n > MaxPercent)
                    throw new ArgumentException($"{label} phải từ 0 đến {MaxPercent}% một ô.");
            }
            Percent(thickness, "Độ dày viền");
            Percent(left, "Viền trái");
            Percent(right, "Viền phải");
            Percent(top, "Viền trên");
            Percent(bottom, "Viền dưới");
            if (mask == null || mask.Length == 0) return;

            int width = rows != null && rows.Length > 0 ? rows[0]?.Length ?? 0 : 0;
            if (width < 1 || width > LevelData.MaxSide || mask.Length != rows.Length ||
                mask.Length > LevelData.MaxSide)
                throw new ArgumentException("Kích thước viền phải khớp với lưới.");
            bool open = false;
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y]?.Length != width || mask[y]?.Length != width)
                    throw new ArgumentException($"Viền hàng {y + 1} phải có {width} ô.");
                for (int x = 0; x < width; x++)
                {
                    char c = mask[y][x];
                    if (c == '.')
                    {
                        if (y == 0) open = true;
                        continue;
                    }
                    if (c != 'X')
                        throw new ArgumentException($"Viền chỉ nhận X hoặc . ở hàng {y + 1}, cột {x + 1}.");
                    if (rows[y][x] != '.')
                        throw new ArgumentException($"Viền đè lên xe hoặc vật cản ở hàng {y + 1}, cột {x + 1}.");
                }
            }
            if (!open) throw new ArgumentException("Hãy chừa ít nhất một lối lên phà ở hàng đầu.");
            if (!IsAttached(width, rows.Length))
                throw new ArgumentException("Viền phải nối ngang hoặc dọc với mép lưới. Dùng vật cản cho đảo rời.");
        }

        // Flood only X cells, starting from every edge. A corner touch alone
        // cannot join an interior tile to the rim.
        public bool IsAttached(int width, int height)
        {
            if (width < 1 || width > LevelData.MaxSide || height < 1 || height > LevelData.MaxSide)
                return false;
            var queue = new int[width * height];
            ulong seen = 0;
            int tail = 0, count = 0;
            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || !Contains(x, y)) return;
                int index = y * width + x;
                ulong bit = 1UL << index;
                if ((seen & bit) != 0) return;
                seen |= bit;
                queue[tail++] = index;
            }
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!Contains(x, y)) continue;
                    count++;
                    if (x == 0 || y == 0 || x == width - 1 || y == height - 1) Visit(x, y);
                }
            for (int head = 0; head < tail; head++)
            {
                int x = queue[head] % width, y = queue[head] / width;
                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }
            return tail == count;
        }
    }
}
