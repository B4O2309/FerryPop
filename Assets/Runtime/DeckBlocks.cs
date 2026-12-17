using System.Collections.Generic;
using UnityEngine;

namespace FerryPop
{
    // Both the editor and player derive the artwork from the same occupied cells.
    public static class DeckBlocks
    {
        // At the first uncovered cell, take the largest rectangle still available.
        // Stop each candidate at the first gap so inside corners and holes stay open.
        public static List<RectInt> Group(string[] rows)
        {
            var result = new List<RectInt>();
            int height = rows.Length, width = rows[0].Length;
            var covered = new bool[height, width];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (covered[y,x] || rows[y][x] != '#') continue;
                var best = new RectInt(x, y, 1, 1);
                int span = width - x;
                for (int row = y; row < height; row++)
                {
                    int w = 0;
                    while (w < span && rows[row][x+w] == '#' && !covered[row,x+w]) w++;
                    if (w == 0) break;
                    span = w;
                    int h = row - y + 1;
                    // Split very long walls before they distort a stud or star.
                    // A one-cell-high vent can span the full width of the board.
                    if (h > (w == 1 ? 3 : 2 * w)) break;
                    int fit = h == 1 ? w : Mathf.Min(w, 2 * h);
                    if (fit * h > best.width * best.height) best = new RectInt(x, y, fit, h);
                }
                foreach (Vector2Int p in best.allPositionsWithin) covered[p.y,p.x] = true;
                result.Add(best);
            }
            return result;
        }

        enum Module { Pod, Fender, Engine, Vent, Tower }
        static readonly Texture2D[] Art = new Texture2D[5];
        static readonly Rect[] Frames = {
            new Rect(.178f, .232f, .637f, .531f),
            new Rect(.131f, .065f, .718f, .874f),
            new Rect(.032f, .076f, .933f, .825f),
            new Rect(.032f, .226f, .936f, .528f),
            new Rect(.105f, .006f, .782f, .988f)
        };

        static Module Select(RectInt r)
        {
            if (r.width == 1 && r.height > 1) return Module.Fender;
            if (r.height > r.width) return Module.Tower;
            if (r.height > 1) return Module.Engine;
            return r.width >= 3 ? Module.Vent : Module.Pod;
        }

        public static Texture2D Texture(RectInt rect)
        {
            Module key = Select(rect);
            int i = (int)key;
            if (!Art[i]) Art[i] = Resources.Load<Texture2D>("Art/Harbor/" + key);
            return Art[i];
        }

        public static Rect UV(RectInt rect) => Frames[(int)Select(rect)];
    }
}
