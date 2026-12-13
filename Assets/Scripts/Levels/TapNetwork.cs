using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class TapNetwork : RepairPuzzle
    {
        // Each row contains pairs of terminal positions, row-major from the upper left.
        private static readonly int[][] Terminals = {
            new[] { 9, 14, 13, 6, 7, 0 },
            new[] { 6, 3, 2, 12, 13, 16, 15, 24 },
            new[] { 4, 2, 7, 10, 11, 18, 17, 21, 22, 14 },
            new[] { 25, 35, 34, 18, 19, 16, 15, 11, 5, 12 },
        };
        private static readonly int[] Widths = { 4, 5, 5, 6 };
        private readonly int width;
        private readonly int[] ends;
        private readonly List<int>[] routes;
        private int active = -1;
        private static readonly Paint[] Colors = { Paint.Blue, Paint.Lavender, Paint.Mint, Paint.Honey, Paint.Teal };
        private static readonly string[] Names = { "A", "B", "C", "D", "E" };

        public override string Title => "Connect the taps";
        public override string Guide => "Drag between matching valves. Cover every tile without crossing pipes. Drag back along a pipe to shorten it.";

        public TapNetwork(int level)
        {
            width = Widths[level];
            ends = Terminals[level];
            routes = Enumerable.Range(0, ends.Length / 2).Select(i => new List<int>()).ToArray();
            Feedback();
        }

        private bool Joined(int pair)
        {
            var route = routes[pair];
            if (route.Count < 2) return false;
            int end = route[route.Count - 1];
            return end == ends[2 * pair] || end == ends[2 * pair + 1];
        }
        private void Feedback()
        {
            int connected = Enumerable.Range(0, routes.Length).Count(Joined);
            int used = routes.Sum(p => p.Count);
            Won = connected == routes.Length && used == width * width;
            if (connected == routes.Length && !Won) { Status = $"All pairs joined. Reroute to cover {width * width - used} empty tiles."; return; }
            Status = active >= 0 ? $"Laying pipe {Names[active]}     {connected} / {routes.Length} pairs" :
                $"{connected} / {routes.Length} pairs     {used} / {width * width} cells piped";
        }
        public bool CanTraceTo(int cell)
        {
            if (active < 0 || cell < 0 || cell >= width * width) return false;
            int head = routes[active][routes[active].Count - 1];
            int end = Array.IndexOf(ends, cell);
            return Math.Abs(head % width - cell % width) + Math.Abs(head / width - cell / width) == 1 &&
                (end < 0 || end / 2 == active);
        }
        public void TraceTo(int cell)
        {
            if (active < 0 || cell < 0 || cell >= width * width) return;
            var route = routes[active];
            int head = route[route.Count - 1];
            int stride;
            if (head / width == cell / width) stride = Math.Sign(cell - head);
            else if (head % width == cell % width) stride = width * Math.Sign(cell - head);
            else return;
            while (head != cell && active >= 0)
            {
                int next = head + stride;
                if (!CanTraceTo(next)) break;
                Press(next);
                if (route[route.Count - 1] != next) break;
                head = next;
            }
        }

        public override void Press(int cell)
        {
            int terminal = Array.IndexOf(ends, cell);
            int pair = terminal >= 0 ? terminal / 2 : -1;
            if (active >= 0)
            {
                List<int> path = routes[active];
                int head = path[path.Count - 1];
                if (head == cell) return;
                int distance = Math.Abs(head % width - cell % width) + Math.Abs(head / width - cell / width);
                if (distance == 1 && (pair < 0 || pair == active))
                {
                    int back = path.IndexOf(cell);
                    if (back >= 0) path.RemoveRange(back + 1, path.Count - back - 1);
                    else if (routes.Any(p => p.Contains(cell))) { Status = "Another pipe occupies that cell."; return; }
                    else { path.Add(cell); if (pair == active) active = -1; }
                    Feedback();
                    return;
                }
            }
            if (pair >= 0)
            {
                active = pair;
                routes[pair].Clear();
                routes[pair].Add(cell);
            }
            else
            {
                int owner = Array.FindIndex(routes, path => path.Contains(cell));
                if (owner < 0) { Status = "Move one cell at a time from the pipe tip."; return; }
                active = owner;
                int keep = routes[owner].IndexOf(cell) + 1;
                routes[owner].RemoveRange(keep, routes[owner].Count - keep);
            }
            Feedback();
        }

        public override void Draw(PuzzleCanvas c)
        {
            int step = 414 / width;
            float X(int cell) => (cell % width - (width - 1) / 2f) * step;
            float Y(int cell) => ((width - 1) / 2f - cell / width) * step;

            c.Box(-1, 0, 0, width * step + 14, width * step + 14, "", Paint.Teal);
            for (int i = 0; i < width * width; i++)
            {
                int owner = Array.FindIndex(routes, path => path.Contains(i));
                c.Box(i, X(i), Y(i), step - 2, step - 2, "", owner >= 0 ? Colors[owner] : Paint.Paper);
                if (owner < 0) c.Box(-1, X(i), Y(i), 4, 4, "", Paint.Blue);
            }
            for (int p = 0; p < routes.Length; p++)
            {
                var path = routes[p];
                for (int i = 1; i < path.Count; i++)
                    c.Line(X(path[i-1]), Y(path[i-1]), X(path[i]), Y(path[i]), step * .25f, Paint.Paper);
                for (int j = 0; j < 2; j++)
                {
                    int end = ends[2 * p + j];
                    c.Box(-1, X(end), Y(end), step * .78f, step * .28f, "", Paint.Dark);
                    c.Box(end, X(end), Y(end), step * .56f, step * .57f, Names[p], Colors[p]);
                }
            }
        }
    }
}

