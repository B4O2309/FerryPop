using System;
using System.Linq;

namespace FerryPop.Editor
{
    // The contour is a separate layer. A stroke must never erase a vehicle
    // or convert a fixed obstacle to part of the perimeter.
    internal static class BorderBrush
    {
        internal static MapBorder Paint(MapBorder border, string[] rows, int x, int y,
            bool erase, out string problem)
        {
            problem = null;
            int width = rows[0].Length, height = rows.Length;
            if (x < 0 || x >= width || y < 0 || y >= height) return border;
            if (border.Contains(x, y) != erase) return border;
            if (!erase && rows[y][x] != '.')
            {
                problem = "Chỉ tô viền lên ô trống. Hãy dời xe hoặc vật cản.";
                return border;
            }
            if (!erase && x > 0 && y > 0 && x < width-1 && y < height-1 &&
                !border.Contains(x-1, y) && !border.Contains(x+1, y) &&
                !border.Contains(x, y-1) && !border.Contains(x, y+1))
            {
                problem = "Bắt đầu từ mép hoặc tô sát một ô viền.";
                return border;
            }
            var next = border.Copy();
            if (next.mask.Length == 0)
                next.mask = Enumerable.Repeat(new string('.', width), height).ToArray();
            if (next.mask.Length != height || next.mask.Any(row => row?.Length != width))
            {
                problem = "Lưới viền sai kích thước. Bấm Xóa nét để vẽ lại.";
                return border;
            }
            next.mask = ObstacleStamp.Single.Paint(next.mask, x, y, erase ? '.' : 'X');
            if (!next.mask[0].Contains("."))
            {
                problem = "Chừa ít nhất một cửa ở hàng đầu.";
                return border;
            }
            if (erase && !next.IsAttached(width, height))
            {
                problem = "Nét sẽ tách khỏi mép. Hãy tẩy từ trong ra.";
                return border;
            }
            if (!next.mask.Any(row => row.Contains("X"))) next.mask = Array.Empty<string>();
            return next;
        }

        // The row editor grows to the right and down. Extend any contour
        // touching these edges across the new cells so it stays attached.
        internal static void Resize(MapBorder border, int width, int height)
        {
            if (border?.mask == null || border.mask.Length == 0) return;
            var old = border.mask;
            var result = new string[height];
            for (int y = 0; y < height; y++)
            {
                string row = old[Math.Min(y, old.Length - 1)] ?? "";
                char edge = row.EndsWith("X", StringComparison.Ordinal) ? 'X' : '.';
                result[y] = row.PadRight(width, edge).Substring(0, width);
            }
            border.mask = result;
        }
    }
}
