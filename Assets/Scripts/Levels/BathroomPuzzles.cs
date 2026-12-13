using System;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class WaterMeasure : RepairPuzzle
    {
        private readonly int[] water = { 0, 0 }, capacity = { 3, 5 };
        public override string Title => "Test the bath measure";
        public override string Guide => "Measure exactly 4 litres in the large jug. A pour stops when its source is empty or its destination is full.";
        public WaterMeasure() { Status = "Two jugs, one working tap."; }
        public override void Press(int id)
        {
            int src = id % 2, dst = 1 - src;
            if (id < 2) water[src] = capacity[src];
            else if (id < 4) water[src] = 0;
            else
            {
                int amount = Math.Min(water[src], capacity[dst] - water[dst]);
                water[src] -= amount; water[dst] += amount;
            }
            Won = water[1] == 4;
            Status = $"Small jug: {water[0]} L     Large jug: {water[1]} L";
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 2; i++)
            {
                int x = (2 * i - 1) * 210;
                c.Box(-1, x, 38, 150, 202, "", Paint.Paper);
                for (int j = 0; j < capacity[i]; j++)
                    c.Box(-1, x, -41 + 38 * j, 133, 33, j == 3 && i == 1 ? "4 L" : "", j < water[i] ? Paint.Blue : Paint.Paper);
                c.Box(i, x - 58, -118, 108, 64, "Fill", Paint.Blue);
                c.Box(i + 2, x + 58, -118, 108, 64, "Drain", Paint.Honey);
                c.Box(i + 4, x, -187, 224, 56, i == 0 ? "Pour to large" : "Pour to small", Paint.Lavender);
            }
        }
    }

    internal sealed class MirrorPattern : RepairPuzzle
    {
        private readonly int[] glass = { 3, 2, 1, 6, 5, 4, 9, 8, 7 };
        private static readonly int[] Target = { 3, 2, 1, 6, 5, 4, 9, 8, 7 };
        public override string Title => "The reflected mosaic";
        public override string Guide => "Make the right mosaic mirror the left. Row controls shift right; column controls shift down. Pieces wrap around.";
        public MirrorPattern() { foreach (int id in new[] { 0, 4, 2, 3 }) Shift(id); Status = "Match the reflection."; }
        private void Shift(int id)
        {
            int a = id < 3 ? id * 3 : id - 3, stride = id < 3 ? 1 : 3;
            int b = a + stride, c = b + stride;
            (glass[a], glass[b], glass[c]) = (glass[c], glass[a], glass[b]);
        }
        public override void Press(int id) { Shift(id); Won = glass.SequenceEqual(Target); Status = $"{Enumerable.Range(0, 9).Count(i => glass[i] == Target[i])} of 9 pieces aligned"; }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 9; i++)
            {
                int x = (i % 3 - 1) * 77, y = (1 - i / 3) * 77;
                c.Box(-1, x - 200, y, 72, 72, (i + 1).ToString(), (Paint)(1 + i % 4));
                c.Box(-1, x + 150, y, 72, 72, glass[i].ToString(), (Paint)(1 + (glass[i] - 1) % 4));
            }
            c.Line(-28, -135, -28, 135, 5, Paint.Dark);
            for (int i = 0; i < 3; i++)
            {
                c.Box(i, 325, (1 - i) * 77, 67, 65, ">", Paint.Lavender);
                c.Box(3 + i, 150 + (i - 1) * 77, -158, 68, 62, "v", Paint.Blue);
            }
        }
    }

    internal sealed class DrainMaze : RepairPuzzle
    {
        private static readonly string[] Map = { ".#..##", "....#.", "......", "...#..", "###..." };
        private int x, y;
        public override string Title => "Clear the cistern channel";
        public override string Guide => "Slide the cleaning brush to OUT. It travels until it hits a wall or the edge. Find a route with the four arrows.";
        public DrainMaze() { Status = "The brush starts at the upper left."; }
        public override void Press(int id)
        {
            int dx = id == 1 ? 1 : id == 3 ? -1 : 0;
            int dy = id == 2 ? 1 : id == 0 ? -1 : 0;
            while (x + dx >= 0 && x + dx < 6 && y + dy >= 0 && y + dy < 5 && Map[y + dy][x + dx] != '#')
            { x += dx; y += dy; }
            Won = x == 5 && y == 4;
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int j = 0; j < 5; j++)
                for (int i = 0; i < 6; i++)
                {
                    bool here = i == x && j == y, end = i == 5 && j == 4;
                    c.Box(-1, -354 + i * 67, 135 - j * 67, 64, 64, here ? "O" : end ? "OUT" : "",
                        here ? Paint.Honey : end ? Paint.Mint : Map[j][i] == '#' ? Paint.Dark : Paint.Blue);
                }
            c.Box(0, 225, 86, 90, 67, "Up", Paint.Lavender);
            c.Box(1, 325, 8, 96, 67, "Right", Paint.Lavender);
            c.Box(2, 225, -71, 96, 67, "Down", Paint.Lavender);
            c.Box(3, 125, 8, 96, 67, "Left", Paint.Lavender);
        }
    }

    internal sealed class SpinSequence : RepairPuzzle
    {
        private readonly int[] pattern;
        private int length = 3, entered, flash = -1;
        private float playback;
        private bool showing;
        public override string Title => "Program the wash cycle";
        public override string Guide => "Watch the four controls flash, then repeat the sequence. Each correct cycle adds one step.";
        public SpinSequence(Random rng) { pattern = Enumerable.Range(0, 5).Select(i => rng.Next(4)).ToArray(); Replay(); }
        private void Replay() { entered = 0; showing = true; playback = -0.35f; flash = -1; Status = $"Watch the {length}-step cycle."; }
        public override bool Tick(float dt)
        {
            if (!showing) return false;
            playback += dt;
            if (playback < 0) return false;
            int step = (int)(playback / 0.85f);
            if (step >= length) { showing = false; flash = -1; Status = "Your turn."; return true; }
            int next = playback - step * 0.85f < 0.57f ? pattern[step] : -1;
            if (next == flash) return false;
            flash = next;
            return true;
        }
        public override void Press(int id)
        {
            if (showing) return;
            if (id == 4 || id != pattern[entered]) { Replay(); return; }
            entered++;
            Status = $"{entered} of {length} steps entered";
            if (entered != length) return;
            if (length == 5) Won = true;
            else { length++; Replay(); }
        }
        public override void Draw(PuzzleCanvas c)
        {
            string[] names = { "Soak", "Wash", "Rinse", "Spin" };
            for (int i = 0; i < 4; i++)
                c.Box(i, (i - 1.5f) * 180, 32, 163, 118, flash == i ? "* " + names[i] : names[i], flash == i ? Paint.Honey : Paint.Blue);
            c.Box(4, 0, -118, 240, 62, "Watch again", Paint.Paper);
        }
    }
}
