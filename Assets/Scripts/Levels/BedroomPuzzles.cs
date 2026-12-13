using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class QuiltPattern : RepairPuzzle
    {
        private static readonly string[][] Patterns = {
            new[] { ".#.#.", "#####", "#####", ".###.", "..#.." },
            new[] { "..#..", ".###.", "#####", ".###.", "..#.." },
            new[] { "..#..", ".###.", "#.#.#", "..#..", ".###." },
            new[] { "#.#.#", "#.#.#", "#####", ".###.", "#####" }
        };
        private static readonly string[] Titles = { "Heart quilt", "Diamond embroidery", "Little pine tapestry", "Crown sampler" };
        private readonly string[] pattern;
        private readonly int level;
        private readonly int[] patches = new int[25];
        private bool markEmpty;
        private int hint = -1;
        public override string Title => Titles[level];
        public override string Guide => "Stitch the numbered groups. For 1 1, stitch two single squares with a gap. Tap a stitch again to undo it.";
        public QuiltPattern(int level = 0) { this.level = level; pattern = Patterns[level]; Status = "Reconstruct the five-by-five motif."; }
        private static string Runs(IEnumerable<bool> cells)
        {
            var result = new List<int>();
            int run = 0;
            foreach (bool filled in cells.Append(false))
            {
                if (filled) run++;
                else if (run > 0) { result.Add(run); run = 0; }
            }
            return string.Join(" ", result);
        }
        private string Clue(int i, bool row) => Runs(Enumerable.Range(0, 5).Select(j => (row ? pattern[i][j] : pattern[j][i]) == '#'));
        private bool Matches(int i, bool row) => Clue(i, row) == Runs(Enumerable.Range(0, 5).Select(j => patches[row ? i * 5 + j : j * 5 + i] == 1));
        public override void Press(int id)
        {
            if (id == 25) { markEmpty = !markEmpty; return; }
            hint = -1;
            if (id == 26)
            {
                // First explain an extra stitch, then suggest a missing one.
                for (int i = 0; i < patches.Length; i++)
                {
                    bool needed = pattern[i / 5][i % 5] == '#';
                    if (patches[i] == 1 && !needed) { hint = i; break; }
                    if (hint < 0 && patches[i] != 1 && needed) hint = i;
                }
                if (hint < 0) return;
                bool remove = patches[hint] == 1;
                markEmpty = false;
                Status = remove ? "Tap the gold stitch to remove it." : "Tap the gold square to add a stitch.";
                return;
            }
            int tool = markEmpty ? 2 : 1;
            patches[id] = patches[id] == tool ? 0 : tool;
            int correct = Enumerable.Range(0, 5).Sum(i => (Matches(i, true) ? 1 : 0) + (Matches(i, false) ? 1 : 0));
            Status = $"{correct} of 10 clues satisfied";
            Won = correct == 10;
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 25; i++) c.Grid(i, i, 5, 5, 61, patches[i] == 1 ? "+" : patches[i] == 2 ? "x" : "", i == hint ? Paint.Honey : patches[i] == 1 ? Paint.Lilac : Paint.Paper);
            for (int i = 0; i < 5; i++)
            {
                c.Box(-1, -215, (2 - i) * 61, 98, 55, Clue(i, true), Matches(i, true) ? Paint.Mint : Paint.Blue);
                c.Box(-1, (i - 2) * 61, 191, 57, 72, Clue(i, false).Replace(" ", "\n"), Matches(i, false) ? Paint.Mint : Paint.Blue);
            }
            c.Box(25, 304, 47, 198, 66, markEmpty ? "Tool: cross" : "Tool: stitch", Paint.Lavender);

        }
    }

    internal sealed class WardrobeCode : RepairPuzzle
    {
        private readonly int[] secret, dials = { 0, 1, 2 };
        private readonly List<string> history = new List<string>();
        public override string Title => "The wardrobe lock";
        public override string Guide => "Find three different letters from A to E. Turn the dials and test. Exact = right slot. Near = right letter in a different slot.";
        public WardrobeCode(Random rng)
        {
            int[] letters = { 0, 1, 2, 3, 4 };
            Shuffle(rng, letters);
            secret = letters.Take(3).ToArray();
            Status = "Use the results of each test to narrow the code.";
        }
        public override void Press(int id)
        {
            if (id < 3) { dials[id] = (dials[id] + 1) % 5; return; }
            if (dials.Distinct().Count() != 3) { Status = "Use three different letters."; return; }
            int exact = Enumerable.Range(0, 3).Count(i => dials[i] == secret[i]);
            int near = dials.Count(d => secret.Contains(d)) - exact;
            string code = new string(dials.Select(i => (char)('A' + i)).ToArray());
            history.Add($"{code}      {exact}      {near}");
            Status = $"Test {history.Count}: {exact} exact, {near} near";
            Won = exact == 3;
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 3; i++) c.Box(i, -335 + i * 115, 40, 103, 104, ((char)('A' + dials[i])).ToString(), Paint.Lavender);
            c.Box(3, -220, -90, 255, 72, "Test lock", Paint.Honey);
            c.Box(-1, 225, 150, 374, 56, "Code    Exact   Near", Paint.Blue);
            for (int i = 0; i < Math.Min(5, history.Count); i++)
                c.Box(-1, 225, 90 - i * 53, 374, 48, history[history.Count - 1 - i], Paint.Paper);
        }
    }

    internal sealed class DrawerPegs : RepairPuzzle
    {
        private readonly bool[] pegs = Enumerable.Repeat(true, 10).ToArray();
        private int selected = -1;
        public override string Title => "Clear the drawer jig";
        public override string Guide => "Leave one peg. Choose a peg and jump over one neighbor into an empty hole on the same straight line. Restart if stuck.";
        public DrawerPegs() { pegs[1] = false; Status = "Nine pegs on the jig."; }
        private static int Row(int index) => (int)((Math.Sqrt(8 * index + 1) - 1) / 2);
        private static int Column(int i) { int r = Row(i); return i - r * (r + 1) / 2; }
        private static int Middle(int a, int b)
        {
            int dr = Row(b) - Row(a), dc = Column(b) - Column(a);
            if (!(dr == 0 && Math.Abs(dc) == 2 || Math.Abs(dr) == 2 && (dc == 0 || dc == dr))) return -1;
            int row = Row(a) + dr / 2;
            return row * (row + 1) / 2 + Column(a) + dc / 2;
        }
        private bool CanJump(int a, int b) { int mid = Middle(a, b); return pegs[a] && !pegs[b] && mid >= 0 && pegs[mid]; }
        public override void Press(int id)
        {
            if (pegs[id]) { selected = selected == id ? -1 : id; return; }
            if (selected < 0 || !CanJump(selected, id)) { Status = "Jump over one peg into a hole."; return; }
            pegs[Middle(selected, id)] = pegs[selected] = false;
            pegs[id] = true; selected = -1;
            int left = pegs.Count(p => p);
            Won = left == 1;
            bool movable = Enumerable.Range(0, 10).Any(a => Enumerable.Range(0, 10).Any(b => CanJump(a, b)));
            Status = movable || Won ? $"{left} pegs remaining" : "No jumps left. Restart the jig.";
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 10; i++)
            {
                int r = Row(i);
                c.Box(i, (Column(i) - r * .5f) * 108, 138 - r * 94, 88, 76, pegs[i] ? "O" : ".", i == selected ? Paint.Honey : pegs[i] ? Paint.Lavender : Paint.Dark);
            }
        }
    }

    internal sealed class DeskInlay : RepairPuzzle
    {
        private static readonly int[] X = { -175, 175, 175, -175, 0 }, Y = { -148, -148, 63, 63, 180 };
        private static readonly int[,] Edges = { {0,1}, {1,2}, {2,3}, {3,0}, {0,2}, {1,3}, {3,4}, {4,2} };
        private readonly bool[] used = new bool[8];
        private readonly List<int> path = new List<int>();
        public override string Title => "Inlay the desktop";
        public override string Guide => "Trace every groove in one continuous stroke. Choose a starting pin, then connected pins. Each groove may be used once.";
        public DeskInlay() { Status = "Choose the first pin."; }
        private static int Edge(int a, int b)
        {
            for (int i = 0; i < 8; i++)
                if (Edges[i, 0] == a && Edges[i, 1] == b || Edges[i, 0] == b && Edges[i, 1] == a) return i;
            return -1;
        }
        public override void Press(int id)
        {
            if (id == 5)
            {
                if (path.Count > 1) used[Edge(path[path.Count - 2], path.Last())] = false;
                if (path.Count > 0) path.RemoveAt(path.Count - 1);
            }
            else
            {
                if (path.Count > 0)
                {
                    int edge = Edge(path.Last(), id);
                    if (edge < 0 || used[edge]) { Status = "Choose an unused connected groove, or undo."; return; }
                    used[edge] = true;
                }
                path.Add(id);
            }
            Won = used.All(v => v);
            Status = $"{used.Count(v => v)} of 8 grooves inlaid";
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 8; i++)
            {
                int a = Edges[i, 0], b = Edges[i, 1];
                c.Line(X[a], Y[a], X[b], Y[b], used[i] ? 15 : 6, used[i] ? Paint.Mint : Paint.Dark);
            }
            for (int i = 0; i < 5; i++)
                c.Box(i, X[i], Y[i], 62, 62, ((char)('A' + i)).ToString(), path.Count > 0 && path.Last() == i ? Paint.Honey : Paint.Lavender);
            c.Box(5, 365, -115, 141, 65, "Undo", Paint.Paper);
        }
    }
}


