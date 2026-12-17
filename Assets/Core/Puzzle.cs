using System;
using System.Collections.Generic;

namespace FerryPop
{
    public enum GameStatus { Playing, Won, Lost }

    public sealed class Move
    {
        public int Index { get; }
        public int Slot { get; }
        public char Color { get; }
        public bool Matched { get; }
        public int[] Path { get; }

        internal Move(int index, int slot, char color, bool matched, int[] path)
        {
            Index = index;
            Slot = slot;
            Color = color;
            Matched = matched;
            Path = path;
        }
    }

    public sealed class Puzzle
    {
        public const int Capacity = 7;
        private const int Sea = -1, Unseen = -2;

        // At most 7x7 cells. A car keeps its original color until removed.
        private readonly string layout;
        private readonly int[] queue;
        private readonly int[] parent;
        private readonly List<(ulong cars, string tray)> history;
        private ulong reachable;

        public int Width { get; }
        public int Height => layout.Length / Width;
        public int Remaining { get; private set; }
        public int Turns => history.Count;
        public bool CanUndo => Turns > 0;
        public GameStatus Status { get; private set; }
        public string Tray { get; private set; } = "";
        internal ulong Cars { get; private set; }

        private static ulong Bit(int i) => 1UL << i;
        public char this[int i] => layout[i] == '#' ? '#' : (Cars & Bit(i)) == 0 ? '.' : layout[i];

        public Puzzle(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            level.Validate();
            layout = string.Concat(level.rows);
            Width = level.rows[0].Length;
            queue = new int[layout.Length];
            parent = new int[layout.Length];
            history = new List<(ulong, string)>(layout.Length);
            for (int i = 0; i < layout.Length; i++)
                if (layout[i] != '#' && layout[i] != '.')
                {
                    Cars |= Bit(i);
                    Remaining++;
                }
            Refresh();
        }

        private Puzzle(Puzzle source)
        {
            layout = source.layout;
            Width = source.Width;
            queue = new int[layout.Length];
            parent = new int[layout.Length];
            history = new List<(ulong, string)>(source.history);
            Cars = source.Cars;
            Tray = source.Tray;
            Remaining = source.Remaining;
            Refresh();
        }

        public Puzzle Clone() => new Puzzle(this);

        // Flood from all top exits at once. Cars are reachable endpoints, never roads.
        // Following parents from any such endpoint yields a shortest path to the sea.
        private void Refresh()
        {
            reachable = 0;
            if (Cars == 0 && Tray.Length == 0) { Status = GameStatus.Won; return; }
            if (Tray.Length >= Capacity) { Status = GameStatus.Lost; return; }

            int tail = 0;
            for (int i = 0; i < parent.Length; i++) parent[i] = Unseen;

            void Visit(int i, int from)
            {
                if (parent[i] != Unseen || layout[i] == '#') return;
                parent[i] = from;
                if ((Cars & Bit(i)) != 0) reachable |= Bit(i);
                else queue[tail++] = i;
            }

            for (int i = 0; i < Width; i++) Visit(i, Sea);
            for (int head = 0; head < tail; head++)
            {
                int i = queue[head];
                if (i + Width < layout.Length) Visit(i + Width, i);
                if (i % Width > 0) Visit(i - 1, i);
                if (i % Width + 1 < Width) Visit(i + 1, i);
                if (i >= Width) Visit(i - Width, i);
            }
            Status = reachable == 0 ? GameStatus.Lost : GameStatus.Playing;
        }

        public bool CanMove(int index) =>
            index >= 0 && index < layout.Length && (reachable & Bit(index)) != 0;

        public int[] Available()
        {
            var result = new List<int>();
            for (int i = 0; i < layout.Length; i++) if (CanMove(i)) result.Add(i);
            return result.ToArray();
        }

        public bool TryMove(int index, out Move move)
        {
            move = null;
            if (!CanMove(index)) return false;

            int count = 0;
            for (int i = index; i != Sea; i = parent[i]) count++;
            var path = new int[count];
            int next = index;
            for (int p = 0; p < count; p++)
            {
                path[p] = next;
                next = parent[next];
            }

            char color = layout[index];
            Apply(index, out int slot, out bool matched);
            move = new Move(index, slot, color, matched, path);
            return true;
        }

        // The solver uses the same transition without allocating an animation path.
        internal void Apply(int index, out int slot, out bool matched)
        {
            history.Add((Cars, Tray));
            Cars &= ~Bit(index);
            Remaining--;

            char color = layout[index];
            int last = Tray.LastIndexOf(color);
            slot = last < 0 ? Tray.Length : last + 1;
            matched = last >= 1 && Tray[last - 1] == color;
            // Matching on slot seven must free space before testing for a full tray.
            Tray = matched ? Tray.Remove(last - 1, 2) : Tray.Insert(slot, color.ToString());
            Refresh();
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            (Cars, Tray) = history[Turns - 1];
            history.RemoveAt(Turns - 1);
            Remaining++;
            Refresh();
            return true;
        }
    }
}
