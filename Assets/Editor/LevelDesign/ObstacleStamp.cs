using System;

namespace FerryPop.Editor
{
    internal enum StampShape { Cell, Bar, Rectangle, L, U }

    // Editor-only footprints. The runtime and solver still see ordinary '#' cells.
    internal readonly struct ObstacleStamp
    {
        internal static readonly ObstacleStamp Single = new ObstacleStamp(StampShape.Cell);
        internal readonly StampShape Shape;
        internal readonly int Span, Depth, Turns;
        internal int Width => Turns % 2 == 0 ? Span : Depth;
        internal int Height => Turns % 2 == 0 ? Depth : Span;
        internal int MinSpan => Shape == StampShape.U ? 3 : 2;

        internal ObstacleStamp(StampShape shape, int span = 3, int depth = 2, int turns = 0)
        {
            Shape = shape;
            Turns = turns & 3;
            Span = shape == StampShape.Cell ? 1 :
                Math.Max(shape == StampShape.U ? 3 : 2, Math.Min(LevelData.MaxSide, span));
            Depth = shape == StampShape.Cell || shape == StampShape.Bar ? 1 :
                Math.Max(2, Math.Min(LevelData.MaxSide, depth));
        }

        internal bool Fits(string[] rows, int x, int y, MapBorder border = null)
        {
            if (x < 0 || y < 0 || x > rows[0].Length - Width || y > rows.Length - Height) return false;
            if (border?.mask == null || border.mask.Length == 0) return true;
            for (int dy = 0; dy < Height; dy++)
            for (int dx = 0; dx < Width; dx++)
                if (Covers(dx, dy) && border.Contains(x + dx, y + dy)) return false;
            return true;
        }

        // The mouse anchors the upper left of the rotated bounding box, even for
        // the open side of an L or U. Invert the turns to test the original shape.
        internal bool Covers(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return false;
            switch (Turns)
            {
                case 1: (x, y) = (y, Depth - 1 - x); break;
                case 2: (x, y) = (Span - 1 - x, Depth - 1 - y); break;
                case 3: (x, y) = (Span - 1 - y, x); break;
            }
            return Shape != StampShape.L && Shape != StampShape.U ||
                x == 0 || y == Depth - 1 || Shape == StampShape.U && x == Span - 1;
        }

        // Return the same array for a no-op. A fresh array lets the caller
        // take exactly one undo snapshot before committing a whole stroke.
        internal string[] Paint(string[] rows, int x, int y, char tile = '#', MapBorder border = null)
        {
            if (!Fits(rows, x, y, border)) return rows;
            string[] result = rows;
            for (int dy = 0; dy < Height; dy++)
            {
                string row = rows[y + dy];
                char[] replacement = null;
                for (int dx = 0; dx < Width; dx++)
                {
                    if (!Covers(dx, dy) || row[x + dx] == tile) continue;
                    replacement ??= row.ToCharArray();
                    replacement[x + dx] = tile;
                }
                if (replacement == null) continue;
                if (result == rows) result = (string[])rows.Clone();
                result[y + dy] = new string(replacement);
            }
            return result;
        }
    }
}
