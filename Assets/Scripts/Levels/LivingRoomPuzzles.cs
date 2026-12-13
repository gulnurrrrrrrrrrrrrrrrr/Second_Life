using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class BookTowers : RepairPuzzle
    {
        private readonly Stack<int>[] shelves = { new Stack<int>(new[] { 3, 2, 1 }), new Stack<int>(), new Stack<int>() };
        private int selected = -1;
        public override string Title => "The bookbinder's shelves";
        public override string Guide => "Move the stack to shelf C. Choose a source, then a destination. Only a smaller book fits on a larger one.";
        public BookTowers() { Status = "Move one top book at a time."; }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 3; i++)
            {
                int x = (i - 1) * 280;
                c.Box(i, x, -112, 244, 65, "Shelf " + (char)('A' + i), selected == i ? Paint.Lavender : Paint.Paper);
                int row = 0;
                foreach (int size in shelves[i].Reverse())
                    c.Box(i, x, -53 + 51 * row++, 54 + 56 * size, 48, size.ToString(), (Paint)size);
            }
        }
        public override void Press(int i)
        {
            if (selected < 0)
            {
                if (shelves[i].Count > 0) { selected = i; Status = "Choose the receiving shelf."; }
                return;
            }
            if (i != selected && (shelves[i].Count == 0 || shelves[i].Peek() > shelves[selected].Peek()))
            {
                shelves[i].Push(shelves[selected].Pop());
                Won = shelves[2].Count == 3;
                Status = "Choose a top book.";
            }
            else Status = i == selected ? "Selection cleared." : "That book is too large for this shelf.";
            selected = -1;
        }
    }

    internal sealed class PlugPairs : RepairPuzzle
    {
        private readonly string[] ports = { "AV", "RF", "FM", "IN", "AV", "RF", "FM", "IN" };
        private readonly bool[] paired = new bool[8];
        private int first = -1, second = -1;
        private float reveal;
        public override string Title => "Behind the television";
        public override string Guide => "Turn over two connector tags. Remember their positions and pair all four matching leads.";
        public PlugPairs(Random rng) { Shuffle(rng, ports); Status = "Find the first pair."; }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 8; i++)
            {
                bool open = paired[i] || first == i || second == i;
                c.Grid(i, i, 4, 2, 135, open ? ports[i] : "?", paired[i] ? Paint.Mint : open ? Paint.Honey : Paint.Blue);
            }
        }
        public override void Press(int i)
        {
            if (second >= 0 || paired[i] || first == i) return;
            if (first < 0) { first = i; return; }
            if (ports[first] == ports[i])
            {
                paired[first] = paired[i] = true;
                first = -1;
                Won = paired.All(p => p);
                Status = $"{paired.Count(p => p) / 2} of 4 leads connected";
            }
            else { second = i; reveal = 1.0f; Status = "Different tags. Remember them."; }
        }
        public override bool Tick(float seconds)
        {
            if (second < 0 || (reveal -= seconds) > 0) return false;
            first = second = -1;
            return true;
        }
    }

    internal sealed class LampCircuit : RepairPuzzle
    {
        private readonly bool[] lit = Enumerable.Repeat(true, 9).ToArray();
        public override string Title => "Nine little lights";
        public override string Guide => "Light every bulb. Each switch flips its own bulb and the bulbs directly above, below, left and right.";
        public LampCircuit() { foreach (int i in new[] { 0, 2, 4, 7 }) Flip(i); Status = "Bring power to all nine bulbs."; }
        private void Flip(int i)
        {
            for (int j = 0; j < 9; j++)
                if (Math.Abs(i % 3 - j % 3) + Math.Abs(i / 3 - j / 3) <= 1) lit[j] = !lit[j];
        }
        public override void Press(int i) { Flip(i); Won = lit.All(v => v); Status = $"{lit.Count(v => v)} of 9 bulbs lit"; }
        public override void Draw(PuzzleCanvas c)
        {
            for (int i = 0; i < 9; i++) c.Grid(i, i, 3, 3, 100, lit[i] ? "ON" : "off", lit[i] ? Paint.Honey : Paint.Dark);
        }
    }
}
