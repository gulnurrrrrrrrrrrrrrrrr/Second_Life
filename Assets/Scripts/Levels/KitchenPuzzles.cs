using System;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class HeatDial : RepairPuzzle
    {
        private int burner;
        private float time;
        private int position;
        private readonly int[] targets = { 3, 7, 5 };
        public override string Title => "Calibrate the hob";
        public override string Guide => "Stop the moving needle inside the mint band. Calibrate three burners as the needle speeds up.";
        public HeatDial() { Status = "Burner 1 of 3"; }
        public override bool Tick(float dt)
        {
            time += dt * (5 + burner * 2);
            int phase = (int)time % 20;
            int next = phase <= 10 ? phase : 20 - phase;
            if (next == position) return false;
            position = next;
            return true;
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 11; i++)
                c.Box(-1, (i - 5) * 68, 42, 61, 92, i == position ? "|" : "", Math.Abs(i - targets[burner]) <= 1 ? Paint.Mint : Paint.Paper);
            c.Box(0, 0, -103, 290, 82, "Set needle", Paint.Lavender);
        }
        public override void Press(int i)
        {
            if (Math.Abs(position - targets[burner]) > 1) { Status = "Outside the band. Try the next pass."; return; }
            if (burner == 2) { Won = true; return; }
            burner++;
            time = position = 0;
            Status = $"Burner {burner + 1} of 3";
        }
    }

    internal sealed class ShelfSlide : RepairPuzzle
    {
        private readonly int[] bins = { 1, 2, 3, 4, 5, 6, 7, 8, 0 };
        private int gap = 8;
        public override string Title => "Slide the fridge drawers";
        public override string Guide => "Slide a drawer into the adjacent empty space. Arrange 1 to 8 across the rows, with the gap at bottom right.";
        public ShelfSlide(Random rng)
        {
            int previous = -1;
            for (int step = 0; step < 18; step++)
            {
                var moves = Enumerable.Range(0, 9).Where(i => Adjacent(i) && i != previous).ToArray();
                previous = gap;
                Slide(moves[rng.Next(moves.Length)]);
            }
            if (Solved()) Slide(7);
            Status = "Choose a drawer beside the gap.";
        }
        private bool Adjacent(int i) => Math.Abs(i / 3 - gap / 3) + Math.Abs(i % 3 - gap % 3) == 1;
        private bool Solved() => Enumerable.Range(0, 8).All(i => bins[i] == i + 1);
        private void Slide(int i) { bins[gap] = bins[i]; bins[i] = 0; gap = i; }
        public override void Press(int i) { if (Adjacent(i)) { Slide(i); Won = Solved(); } }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 9; i++) c.Grid(i, i, 3, 3, 104, i == gap ? "" : bins[i].ToString(), i == gap ? Paint.Dark : bins[i] == i + 1 ? Paint.Mint : Paint.Blue);
        }
    }

    internal sealed class PipeRoute : RepairPuzzle
    {
        // N, E, S, W are bits 0 through 3. Every fitting has exactly two ends.
        private readonly int[] pipes = { 5, 5, 9, 9, 5, 3, 12, 5, 5 };
        private readonly bool[] wet = new bool[9];
        public override string Title => "Under the sink";
        public override string Guide => "Turn each fitting a quarter turn. Carry water from IN through all nine fittings to OUT.";
        public PipeRoute() { CheckFlow(); }
        public override void Press(int i) { pipes[i] = ((pipes[i] << 1) & 15) | (pipes[i] >> 3); CheckFlow(); }
        private void CheckFlow()
        {
            Array.Clear(wet, 0, wet.Length);
            int cell = 0, entry = 3;
            while (!wet[cell] && (pipes[cell] & (1 << entry)) != 0)
            {
                wet[cell] = true;
                int exit = 0;
                while (exit == entry || (pipes[cell] & (1 << exit)) == 0) exit++;
                if (cell == 8 && exit == 1) { Won = wet.All(v => v); break; }
                int x = cell % 3 + (exit == 1 ? 1 : exit == 3 ? -1 : 0);
                int y = cell / 3 + (exit == 2 ? 1 : exit == 0 ? -1 : 0);
                if (x < 0 || x > 2 || y < 0 || y > 2) break;
                cell = y * 3 + x;
                entry = (exit + 2) % 4;
            }
            Status = $"Water reaches {wet.Count(v => v)} of 9 fittings";
        }
        public override void Draw(PuzzleCanvas c)
        {
            c.Box(-1, -236, 100, 124, 59, "IN", Paint.Blue);
            c.Box(-1, 236, -100, 124, 59, "OUT", Paint.Mint);
            for (int i = 0; i < 9; i++)
            {
                int x = (i % 3 - 1) * 100, y = (1 - i / 3) * 100;
                c.Grid(i, i, 3, 3, 100, "", wet[i] ? Paint.Blue : Paint.Paper);
                for (int d = 0; d < 4; d++)
                {
                    if ((pipes[i] & (1 << d)) == 0) continue;
                    c.Line(x, y, x + (d == 1 ? 47 : d == 3 ? -47 : 0), y + (d == 0 ? 47 : d == 2 ? -47 : 0), 13, Paint.Dark);
                }
            }
        }
    }

    internal sealed class TableBalance : RepairPuzzle
    {
        private readonly int[] blocks = { 1, 2, 3, 4, 5, 6 };
        private readonly int[] supports = Enumerable.Repeat(-1, 6).ToArray();
        private int selected = -1;
        public override string Title => "Level the tabletop";
        public override string Guide => "Choose a spacer, then a support. Use all six spacers to raise each support to exactly 7. You can move placed spacers.";
        public TableBalance() { Status = "Three supports, one level surface."; }
        private int Height(int support) => Enumerable.Range(0, 6).Where(i => supports[i] == support).Sum(i => blocks[i]);
        public override void Press(int id)
        {
            if (id < 6) { selected = id; Status = $"Place spacer {blocks[id]} on a support."; return; }
            if (selected < 0) return;
            supports[selected] = id - 6;
            selected = -1;
            Won = Enumerable.Range(0, 3).All(i => Height(i) == 7);
            Status = "Select a spacer to adjust its support.";
        }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 3; i++)
                c.Box(6 + i, (i - 1) * 255, -90, 228, 95, $"{(char)('A' + i)}   {Height(i)} / 7", Height(i) == 7 ? Paint.Mint : Paint.Blue);
            for (int i = 0; i < 6; i++)
            {
                string where = supports[i] < 0 ? "" : "\n" + (char)('A' + supports[i]);
                c.Box(i, (i - 2.5f) * 120, 90, 103, 98, blocks[i] + where, selected == i ? Paint.Lavender : Paint.Honey);
            }
        }
    }
}
