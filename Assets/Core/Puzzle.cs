using System;
using System.Collections.Generic;

namespace FerryPop
{
    public enum GameStatus { Playing, Won, Lost }

    public sealed class Move
    {
        // Board index, or -(slot + 1) for a return from the lower deck.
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
        private const int Sea = -1, Unseen = -2;

        // Only shuffle replaces the immutable color assignment. Holes and walls never move.
        private string layout;
        private readonly MapBorder border;
        private readonly ulong borderCells;
        private readonly int[] queue;
        private readonly int[] parent;
        private enum ActionKind { Move, Shuffle, Reserve, Magnet }
        // A tap and a whole booster activation each have exactly one undo boundary.
        private readonly List<(ulong cars, string layout, string tray, string reserve,
            int remaining, int reserveCount, ActionKind action)> history = new();
        private ulong reachable;

        public int Capacity { get; }
        public MapBorder Border => border.Copy();
        public int Width { get; }
        // Initial occupancy keeps the dock geometry stable as cars leave.
        public bool HasTopRowCars { get; }
        public int Height => layout.Length / Width;
        public int Remaining { get; private set; } // Cars still on the map.
        public int Turns => history.Count;
        public int UndoLeft { get; private set; }
        public int ShuffleLeft { get; private set; }
        public int ReserveLeft { get; private set; }
        public int MagnetLeft { get; private set; }
        public bool CanUndo => Turns > 0 && UndoLeft > 0;
        public GameStatus Status { get; private set; }
        public string Tray { get; private set; } = "";
        public string Reserve { get; private set; } // Fixed slots. A dot is an empty berth.
        public int ReserveCount { get; private set; }
        internal ulong Cars { get; private set; }

        private static ulong Bit(int i) => 1UL << i;
        public bool IsBorder(int index) =>
            index >= 0 && index < layout.Length && (borderCells & Bit(index)) != 0;
        private bool Solid(int index) => layout[index] == '#' || IsBorder(index);
        public char this[int i] => layout[i] == '#' ? '#' : (Cars & Bit(i)) == 0 ? '.' : layout[i];

        public Puzzle(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            level.Validate();
            var limits = level.GetBoosterLimits();
            UndoLeft = limits.undo;
            ShuffleLeft = limits.shuffle;
            ReserveLeft = limits.reserve;
            MagnetLeft = limits.magnet;
            layout = string.Concat(level.rows);
            Capacity = level.trayCapacity;
            Reserve = new string('.', Capacity);
            border = level.border?.Copy() ?? new MapBorder();
            Width = level.rows[0].Length;
            queue = new int[layout.Length];
            parent = new int[layout.Length];
            for (int i = 0; i < layout.Length; i++)
                if (border.Contains(i % Width, i / Width)) borderCells |= Bit(i);
                else if (layout[i] != '#' && layout[i] != '.')
                {
                    if (i < Width) HasTopRowCars = true;
                    Cars |= Bit(i);
                    Remaining++;
                }
            Refresh();
        }

        private Puzzle(Puzzle source)
        {
            layout = source.layout;
            // The snapshot is private and immutable for the lifetime of a board.
            border = source.border;
            borderCells = source.borderCells;
            Capacity = source.Capacity;
            Width = source.Width;
            HasTopRowCars = source.HasTopRowCars;
            queue = new int[layout.Length];
            parent = new int[layout.Length];
            UndoLeft = source.UndoLeft;
            ShuffleLeft = source.ShuffleLeft;
            ReserveLeft = source.ReserveLeft;
            MagnetLeft = source.MagnetLeft;
            history.AddRange(source.history);
            Cars = source.Cars;
            Tray = source.Tray;
            Reserve = source.Reserve;
            ReserveCount = source.ReserveCount;
            Remaining = source.Remaining;
            Refresh();
        }

        public Puzzle Clone() => new Puzzle(this);

        // Flood from all top exits at once. Cars are reachable endpoints, never roads.
        // Following parents from any such endpoint yields a shortest path to the sea.
        private void Refresh()
        {
            reachable = 0;
            if (Cars == 0 && Tray.Length == 0 && ReserveCount == 0) { Status = GameStatus.Won; return; }
            if (Tray.Length >= Capacity) { Status = GameStatus.Lost; return; }

            int tail = 0;
            for (int i = 0; i < parent.Length; i++) parent[i] = Unseen;

            void Visit(int i, int from)
            {
                if (parent[i] != Unseen || Solid(i)) return;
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
            Status = reachable == 0 && ReserveCount == 0 ? GameStatus.Lost : GameStatus.Playing;
        }

        public bool CanMove(int index) =>
            index >= 0 && index < layout.Length && (reachable & Bit(index)) != 0;

        public bool CanReturn(int slot) =>
            Status == GameStatus.Playing && slot >= 0 && slot < Capacity && Reserve[slot] != '.';

        // Display only. Find one route by clearing the fewest cars, then the fewest
        // grid steps. This does not consider tray capacity or promise a winning move.
        public int[] Blockers(int index)
        {
            int size = layout.Length;
            if (index < 0 || index >= size || (Cars & Bit(index)) == 0 || CanMove(index))
                return Array.Empty<int>();

            // Dijkstra from the selected car. One blocker costs more than any
            // simple path on the board. Walking back from the exit gives tap order.
            var cost = new int[size];
            var previous = new int[size];
            for (int i = 0; i < size; i++) cost[i] = int.MaxValue;
            cost[index] = 0;
            ulong visited = 0;

            void Relax(int from, int to)
            {
                if (Solid(to)) return;
                int candidate = cost[from] + 1 + ((Cars & Bit(to)) != 0 ? size : 0);
                if (candidate >= cost[to]) return;
                cost[to] = candidate;
                previous[to] = from;
            }

            while (true)
            {
                int next = -1;
                for (int i = 0; i < size; i++)
                    if ((visited & Bit(i)) == 0 && cost[i] < (next < 0 ? int.MaxValue : cost[next]))
                        next = i;
                if (next < 0) return Array.Empty<int>();
                if (next < Width)
                {
                    var result = new List<int>();
                    for (int i = next; i != index; i = previous[i])
                        if ((Cars & Bit(i)) != 0) result.Add(i);
                    return result.ToArray();
                }

                visited |= Bit(next);
                Relax(next, next - Width);
                if (next + Width < size) Relax(next, next + Width);
                if (next % Width > 0) Relax(next, next - 1);
                if (next % Width + 1 < Width) Relax(next, next + 1);
            }
        }

        public int[] Available() => Choices(false);

        internal int[] Choices(bool includeReserve)
        {
            var result = new List<int>();
            for (int i = 0; i < layout.Length; i++) if (CanMove(i)) result.Add(i);
            if (includeReserve && ReserveCount > 0)
            {
                // Equal colors are interchangeable for the solver, even in nonadjacent slots.
                for (int slot = 0; slot < Capacity; slot++)
                    if (CanReturn(slot) && Reserve.IndexOf(Reserve[slot]) == slot)
                        result.Add(-slot - 1);
            }
            return result.ToArray();
        }

        // Read the current route and insertion berth without reserving the car.
        // A plan is a snapshot. Another tap or undo can change both values.
        public bool TryPlan(int index, out Move move)
        {
            move = null;
            if (index < 0)
            {
                int berth = -(index + 1);
                if (!CanReturn(berth)) return false;
                char returned = Reserve[berth];
                PlanBerth(returned, out int target, out bool triple);
                move = new Move(index, target, returned, triple, Array.Empty<int>());
                return true;
            }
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
            PlanBerth(color, out int slot, out bool matched);
            move = new Move(index, slot, color, matched, path);
            return true;
        }

        public bool TryMove(int index, out Move move)
        {
            if (!TryPlan(index, out move)) return false;
            Commit(index, move.Slot, move.Matched);
            return true;
        }

        public bool TryReturn(int slot, out Move move)
        {
            move = null;
            return CanReturn(slot) && TryMove(-slot - 1, out move);
        }

        private void PlanBerth(char color, out int slot, out bool matched)
        {
            int last = Tray.LastIndexOf(color);
            slot = last < 0 ? Tray.Length : last + 1;
            matched = last >= 1 && Tray[last - 1] == color;
        }

        internal char SourceColor(int index) => index < 0 ? Reserve[-index - 1] : layout[index];

        // The solver uses the same transition without allocating an animation path.
        internal void Apply(int index, out int slot, out bool matched)
        {
            PlanBerth(SourceColor(index), out slot, out matched);
            Commit(index, slot, matched);
        }

        private void Save(ActionKind action = ActionKind.Move) =>
            history.Add((Cars, layout, Tray, Reserve, Remaining, ReserveCount, action));

        private void RemoveSource(int index)
        {
            if (index >= 0)
            {
                Cars &= ~Bit(index);
                Remaining--;
            }
            else
            {
                var lower = Reserve.ToCharArray();
                lower[-index - 1] = '.';
                Reserve = new string(lower);
                ReserveCount--;
            }
        }

        private void Commit(int index, int slot, bool matched)
        {
            Save();
            char color = SourceColor(index);
            RemoveSource(index);

            // A triple in the last free berth clears before the full-tray check.
            Tray = matched ? Tray.Remove(slot - 2, 2) : Tray.Insert(slot, color.ToString());
            Refresh();
        }

        // Fill holes from left to right without shifting any car already in reserve.
        // If only k spaces are free, take just the last k cars, in tray order.
        public bool TryReserve(out int[] slots)
        {
            int count = Math.Min(Tray.Length, Capacity - ReserveCount);
            slots = Array.Empty<int>();
            if (ReserveLeft == 0 || count == 0) return false;

            Save(ActionKind.Reserve);
            ReserveLeft--;
            slots = new int[count];
            int first = Tray.Length - count;
            var lower = Reserve.ToCharArray();
            int moved = 0;
            for (int i = 0; i < Capacity && moved < count; i++)
            {
                if (lower[i] != '.') continue;
                lower[i] = Tray[first + moved];
                slots[moved++] = i;
            }
            Reserve = new string(lower);
            ReserveCount += count;
            Tray = Tray.Remove(first);
            Refresh();
            return true;
        }

        // Always finish the trailing color group. Fly directly from the map, even
        // through a blockade. Use reserve only if the map has too few of this color.
        public bool TryMagnet(out int[] sources)
        {
            sources = Array.Empty<int>();
            if (MagnetLeft == 0 || Tray.Length == 0) return false;
            int last = Tray.Length - 1;
            char color = Tray[last];
            int waiting = last > 0 && Tray[last - 1] == color ? 2 : 1;
            var selected = new int[3 - waiting];
            int found = 0;
            for (int i = 0; i < layout.Length && found < selected.Length; i++)
                if (this[i] == color) selected[found++] = i;
            for (int i = 0; i < Capacity && found < selected.Length; i++)
                if (Reserve[i] == color) selected[found++] = -i - 1;
            if (found != selected.Length) return false;

            // Resolve atomically. There need not be two empty berths to collect two cars.
            Save(ActionKind.Magnet);
            MagnetLeft--;
            sources = selected;
            foreach (int index in sources) RemoveSource(index);
            Tray = Tray.Remove(Tray.Length - waiting);
            Refresh();
            return true;
        }

        // Colors move only between occupied map cells. Keep the live puzzle (and
        // its undo stack) untouched until a complete route has been demonstrated.
        public bool TryShuffle(Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (ShuffleLeft == 0 || Status != GameStatus.Playing || Remaining < 2) return false;

            var cells = new int[Remaining];
            int n = 0;
            bool distinct = false;
            for (int i = 0; i < layout.Length; i++)
            {
                if ((Cars & Bit(i)) == 0) continue;
                cells[n++] = i;
                if (layout[i] != layout[cells[0]]) distinct = true;
            }
            if (!distinct) return false;

            // Bound the synchronous work on WebGL. Try random deals first, then
            // favor completing existing pairs at the front of a legal exit order.
            const int randomDeals = 4, guidedDeals = 2, searchBudget = 256;
            var candidate = Clone();
            var draft = layout.ToCharArray();
            for (int deal = 0; deal < randomDeals + guidedDeals; deal++)
            {
                for (int i = cells.Length - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (cells[i], cells[j]) = (cells[j], cells[i]);
                }
                if (deal < randomDeals)
                {
                    int k = 0;
                    for (int i = 0; i < layout.Length; i++)
                        if ((Cars & Bit(i)) != 0) draft[i] = layout[cells[k++]];
                }
                else if (!DealAlongExits(cells, draft, random)) return false;

                candidate.layout = new string(draft);
                if (candidate.layout == layout)
                {
                    // The randomized cell order contains at least two colors.
                    // Force a visible exchange, then prove it like any other deal.
                    int first = cells[0];
                    foreach (int other in cells)
                    {
                        if (draft[first] == draft[other]) continue;
                        (draft[first], draft[other]) = (draft[other], draft[first]);
                        break;
                    }
                    candidate.layout = new string(draft);
                }
                if (Solver.Solve(candidate, searchBudget).Moves == null) continue;
                Save(ActionKind.Shuffle);
                ShuffleLeft--;
                layout = candidate.layout;
                return true;
            }
            return false;
        }

        private bool DealAlongExits(int[] shuffled, char[] draft, Random random)
        {
            // Reachability depends on occupancy alone. Peel the map without
            // boarding, and assign groups to this order. The solver also checks
            // reserve returns, so even a guided deal must pass it before use.
            var map = Clone();
            var dealt = new HashSet<char>();
            for (int priority = 2; priority >= 0; priority--)
            {
                foreach (int cell in shuffled)
                {
                    char color = layout[cell];
                    int waiting = 0;
                    foreach (char c in Tray) if (c == color) waiting++;
                    if (waiting != priority || !dealt.Add(color)) continue;
                    foreach (int source in shuffled)
                    {
                        if (layout[source] != color) continue;
                        int[] front = map.Available();
                        if (front.Length == 0) return false;
                        int target = front[random.Next(front.Length)];
                        draft[target] = color;
                        map.RemoveSource(target);
                        map.Refresh();
                    }
                }
            }
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            UndoLeft--;
            return Rollback();
        }

        // Solver backtracking is free. Player undo always spends one of its own
        // uses, even when it restores a different booster from the history.
        internal bool Rollback()
        {
            if (Turns == 0) return false;
            ActionKind action;
            (Cars, layout, Tray, Reserve, Remaining, ReserveCount, action) = history[Turns - 1];
            switch (action)
            {
                case ActionKind.Shuffle: ShuffleLeft++; break;
                case ActionKind.Reserve: ReserveLeft++; break;
                case ActionKind.Magnet: MagnetLeft++; break;
            }
            history.RemoveAt(Turns - 1);
            Refresh();
            return true;
        }
    }
}
