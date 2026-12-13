using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SecondLife.Levels.Match3
{
    public enum SpecialType { None, LineRow, LineColumn }

    /// <summary>One tile on the board. Id is stable for the tile's lifetime so the view can track it.</summary>
    public class Tile
    {
        public int Id;
        public TileType Type;
        public SpecialType Special;
    }

    // ---- What happened during a move, in order, so the view can animate it --------------------------

    public abstract class BoardStep { }

    /// <summary>Tiles removed from the board (matched or hit by a line-clear), and tiles turned into specials.</summary>
    public class ClearStep : BoardStep
    {
        public readonly List<(Tile tile, Vector2Int pos)> Cleared = new List<(Tile, Vector2Int)>();
        public readonly List<(Tile tile, Vector2Int pos)> Upgraded = new List<(Tile, Vector2Int)>();
        public readonly List<(Vector2Int pos, SpecialType special)> Activated = new List<(Vector2Int, SpecialType)>();
    }

    /// <summary>Tiles falling into gaps, plus new tiles entering from above the top row.</summary>
    public class FallStep : BoardStep
    {
        public readonly List<(Tile tile, Vector2Int from, Vector2Int to)> Moves = new List<(Tile, Vector2Int, Vector2Int)>();
        /// <summary>spawnOrder 0 = first new tile in that column (enters just above the board).</summary>
        public readonly List<(Tile tile, Vector2Int to, int spawnOrder)> Spawns = new List<(Tile, Vector2Int, int)>();
    }

    /// <summary>No moves were left, so tiles were rearranged.</summary>
    public class ShuffleStep : BoardStep
    {
        public readonly List<(Tile tile, Vector2Int pos)> Placements = new List<(Tile, Vector2Int)>();
    }

    public class SwapResult
    {
        public bool Valid;
        public readonly List<BoardStep> Steps = new List<BoardStep>();
    }

    /// <summary>
    /// Match-3 rules, independent of Unity UI.
    /// Coordinates: x = column (0 = left), y = row (0 = bottom).
    /// - A swap is only allowed if it makes a line of 3+, or if one of the two tiles is a line-clear special.
    /// - A straight line of 4+ turns one of its tiles into a line-clear special (horizontal match → clears a row,
    ///   vertical match → clears a column). A special fires when it is matched, swapped, or hit by another special.
    /// - Blocked cells never hold tiles; falling tiles skip over them.
    /// </summary>
    public class Match3Board
    {
        public int Width { get; }
        public int Height { get; }

        private readonly Tile[,] grid;
        private readonly bool[,] blocked;
        private readonly TileType[] palette;
        private readonly System.Random rng;
        private int nextId = 1;

        public Match3Board(int width, int height, IEnumerable<Vector2Int> blockedCells, IEnumerable<TileType> types, int seed)
        {
            Width = width;
            Height = height;
            grid = new Tile[width, height];
            blocked = new bool[width, height];
            foreach (Vector2Int c in blockedCells ?? Enumerable.Empty<Vector2Int>())
                if (c.x >= 0 && c.y >= 0 && c.x < width && c.y < height) blocked[c.x, c.y] = true;

            palette = (types ?? Enumerable.Empty<TileType>()).Distinct().ToArray();
            if (palette.Length < 3)
            {
                Debug.LogWarning("[Match3Board] Fewer than 3 tile types; using all types.");
                palette = (TileType[])System.Enum.GetValues(typeof(TileType));
            }
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
        }

        // ------------------------------------------------------------------ queries

        public bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;
        public bool IsBlocked(Vector2Int p) => !InBounds(p) || blocked[p.x, p.y];
        public Tile Get(Vector2Int p) => InBounds(p) ? grid[p.x, p.y] : null;
        private void Set(Vector2Int p, Tile t) => grid[p.x, p.y] = t;

        public IEnumerable<(Tile tile, Vector2Int pos)> AllTiles()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (grid[x, y] != null) yield return (grid[x, y], new Vector2Int(x, y));
        }

        public static bool AreAdjacent(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        // ------------------------------------------------------------------ setup

        /// <summary>Fills every open cell with no ready-made matches and at least one possible move.</summary>
        public void FillInitial()
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        grid[x, y] = null;
                        if (blocked[x, y]) continue;
                        var options = palette.Where(t => !WouldMatch(x, y, t)).ToList();
                        TileType type = options.Count > 0 ? options[rng.Next(options.Count)] : RandomType();
                        grid[x, y] = NewTile(type);
                    }
                if (FindRuns().Count == 0 && FindValidMoves().Count > 0) return;
            }
            Debug.LogWarning("[Match3Board] Could not build a board with a valid move; check the blocked cells.");
        }

        private bool WouldMatch(int x, int y, TileType t)
        {
            bool left = x >= 2 && Same(x - 1, y, t) && Same(x - 2, y, t);
            bool down = y >= 2 && Same(x, y - 1, t) && Same(x, y - 2, t);
            return left || down;
        }

        private bool Same(int x, int y, TileType t) => grid[x, y] != null && grid[x, y].Type == t;

        private Tile NewTile(TileType type) => new Tile { Id = nextId++, Type = type };
        private TileType RandomType() => palette[rng.Next(palette.Length)];

        // ------------------------------------------------------------------ moves

        /// <summary>Every swap that would be accepted right now.</summary>
        public List<(Vector2Int a, Vector2Int b)> FindValidMoves()
        {
            var moves = new List<(Vector2Int, Vector2Int)>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var a = new Vector2Int(x, y);
                    foreach (var b in new[] { new Vector2Int(x + 1, y), new Vector2Int(x, y + 1) })
                        if (IsSwapValid(a, b)) moves.Add((a, b));
                }
            return moves;
        }

        public bool IsSwapValid(Vector2Int a, Vector2Int b)
        {
            Tile ta = Get(a), tb = Get(b);
            if (ta == null || tb == null || !AreAdjacent(a, b)) return false;
            if (ta.Special != SpecialType.None || tb.Special != SpecialType.None) return true;
            if (ta.Type == tb.Type) return false;
            Swap(a, b);
            bool valid = HasMatchAt(a) || HasMatchAt(b);
            Swap(a, b);
            return valid;
        }

        private bool HasMatchAt(Vector2Int p)
        {
            Tile t = Get(p);
            if (t == null) return false;
            int h = 1 + Count(p, Vector2Int.left, t.Type) + Count(p, Vector2Int.right, t.Type);
            int v = 1 + Count(p, Vector2Int.down, t.Type) + Count(p, Vector2Int.up, t.Type);
            return h >= 3 || v >= 3;
        }

        private int Count(Vector2Int p, Vector2Int dir, TileType type)
        {
            int n = 0;
            for (Vector2Int q = p + dir; Get(q) != null && Get(q).Type == type; q += dir) n++;
            return n;
        }

        private void Swap(Vector2Int a, Vector2Int b)
        {
            Tile t = Get(a);
            Set(a, Get(b));
            Set(b, t);
        }

        /// <summary>
        /// Tries to swap two neighbouring tiles. If the swap is not allowed nothing changes and Valid is false.
        /// Otherwise the board resolves fully (clears, falls, refills, cascades, reshuffle if stuck).
        /// </summary>
        public SwapResult TrySwap(Vector2Int a, Vector2Int b)
        {
            var result = new SwapResult();
            if (!IsSwapValid(a, b)) return result;

            result.Valid = true;
            Swap(a, b);

            var forced = new List<Vector2Int>();
            if (Get(a).Special != SpecialType.None) forced.Add(a);
            if (Get(b).Special != SpecialType.None) forced.Add(b);

            Resolve(result.Steps, new[] { a, b }, forced);
            return result;
        }

        // ------------------------------------------------------------------ resolution

        private class Run
        {
            public readonly List<Vector2Int> Cells = new List<Vector2Int>();
            public bool Horizontal;
        }

        private List<Run> FindRuns()
        {
            var runs = new List<Run>();
            // Horizontal
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width;)
                {
                    int len = RunLength(new Vector2Int(x, y), Vector2Int.right);
                    if (len >= 3) runs.Add(MakeRun(new Vector2Int(x, y), Vector2Int.right, len, true));
                    x += Mathf.Max(1, len);
                }
            // Vertical
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height;)
                {
                    int len = RunLength(new Vector2Int(x, y), Vector2Int.up);
                    if (len >= 3) runs.Add(MakeRun(new Vector2Int(x, y), Vector2Int.up, len, false));
                    y += Mathf.Max(1, len);
                }
            return runs;
        }

        private int RunLength(Vector2Int start, Vector2Int dir)
        {
            Tile t = Get(start);
            return t == null ? 0 : 1 + Count(start, dir, t.Type);
        }

        private static Run MakeRun(Vector2Int start, Vector2Int dir, int len, bool horizontal)
        {
            var run = new Run { Horizontal = horizontal };
            for (int i = 0; i < len; i++) run.Cells.Add(start + dir * i);
            return run;
        }

        private void Resolve(List<BoardStep> steps, IList<Vector2Int> preferred, List<Vector2Int> forced)
        {
            List<Run> runs = FindRuns();
            for (int cascade = 0; cascade < 100 && (runs.Count > 0 || forced.Count > 0); cascade++)
            {
                var step = new ClearStep();
                var clear = new HashSet<Vector2Int>();
                foreach (Run r in runs) clear.UnionWith(r.Cells);
                clear.UnionWith(forced);

                // Lines of 4+ leave a line-clear special behind (on the swapped tile if it was part of the line).
                var created = new Dictionary<Vector2Int, SpecialType>();
                foreach (Run r in runs.Where(r => r.Cells.Count >= 4))
                {
                    Vector2Int middle = r.Cells[r.Cells.Count / 2];
                    var candidates = preferred.Where(r.Cells.Contains)
                        .Concat(r.Cells.OrderBy(c => (c - middle).sqrMagnitude));
                    foreach (Vector2Int c in candidates)
                    {
                        if (created.ContainsKey(c) || Get(c).Special != SpecialType.None) continue;
                        created[c] = r.Horizontal ? SpecialType.LineRow : SpecialType.LineColumn;
                        break;
                    }
                }
                foreach (Vector2Int c in created.Keys) clear.Remove(c);

                // Fire specials caught in the clear (chains through other specials).
                var queue = new Queue<Vector2Int>(clear.Where(p => Get(p) != null && Get(p).Special != SpecialType.None));
                var fired = new HashSet<Vector2Int>();
                while (queue.Count > 0)
                {
                    Vector2Int p = queue.Dequeue();
                    if (!fired.Add(p)) continue;
                    SpecialType sp = Get(p).Special;
                    step.Activated.Add((p, sp));
                    foreach (Vector2Int c in LineCells(p, sp))
                    {
                        if (Get(c) == null || created.ContainsKey(c) || !clear.Add(c)) continue;
                        if (Get(c).Special != SpecialType.None) queue.Enqueue(c);
                    }
                }

                foreach (Vector2Int p in clear)
                {
                    if (Get(p) == null) continue;
                    step.Cleared.Add((Get(p), p));
                    Set(p, null);
                }
                foreach (var kv in created)
                {
                    Get(kv.Key).Special = kv.Value;
                    step.Upgraded.Add((Get(kv.Key), kv.Key));
                }

                steps.Add(step);
                steps.Add(ApplyGravity());

                preferred = new Vector2Int[0];
                forced.Clear();
                runs = FindRuns();
            }

            if (FindValidMoves().Count == 0) steps.Add(Shuffle());
        }

        private IEnumerable<Vector2Int> LineCells(Vector2Int p, SpecialType sp)
        {
            if (sp == SpecialType.LineRow)
                for (int x = 0; x < Width; x++) yield return new Vector2Int(x, p.y);
            else if (sp == SpecialType.LineColumn)
                for (int y = 0; y < Height; y++) yield return new Vector2Int(p.x, y);
        }

        /// <summary>Tiles drop into the lowest open cells of their column (skipping blocked cells); new tiles fill the top.</summary>
        private FallStep ApplyGravity()
        {
            var step = new FallStep();
            for (int x = 0; x < Width; x++)
            {
                var slots = new List<int>();
                var tiles = new List<(Tile tile, int y)>();
                for (int y = 0; y < Height; y++)
                {
                    if (blocked[x, y]) continue;
                    slots.Add(y);
                    if (grid[x, y] != null) tiles.Add((grid[x, y], y));
                    grid[x, y] = null;
                }

                for (int i = 0; i < tiles.Count; i++)
                {
                    int to = slots[i];
                    grid[x, to] = tiles[i].tile;
                    if (to != tiles[i].y)
                        step.Moves.Add((tiles[i].tile, new Vector2Int(x, tiles[i].y), new Vector2Int(x, to)));
                }

                for (int i = tiles.Count, order = 0; i < slots.Count; i++, order++)
                {
                    Tile t = NewTile(RandomType());
                    grid[x, slots[i]] = t;
                    step.Spawns.Add((t, new Vector2Int(x, slots[i]), order));
                }
            }
            return step;
        }

        /// <summary>Rearranges the tiles until there is no ready-made match and at least one move.</summary>
        private ShuffleStep Shuffle()
        {
            var cells = AllTiles().Select(t => t.pos).ToList();
            var tiles = AllTiles().Select(t => t.tile).ToList();

            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int i = tiles.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
                }
                for (int i = 0; i < cells.Count; i++) Set(cells[i], tiles[i]);

                if (FindRuns().Count == 0 && FindValidMoves().Count > 0) break;
                if (attempt == 199)
                {
                    // A skewed tile mix may have no playable permutation. Rebuild the
                    // colours while keeping the tile identities used by the view.
                    FillInitial();
                    for (int i = 0; i < cells.Count; i++)
                    {
                        tiles[i].Type = Get(cells[i]).Type;
                        Set(cells[i], tiles[i]);
                    }
                }
            }

            var step = new ShuffleStep();
            step.Placements.AddRange(AllTiles());
            return step;
        }
    }
}
