using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondLife.Levels
{
    internal sealed class KitchenTiles : RepairPuzzle
    {
        // Each letter describes one physical piece in a valid tiling.
        private static readonly string[][] Trays = {
            new[] { "AABB", "ACCB", "DDCE", "DDEE" },
            new[] { "AAABB", "ACDBB", "CCDEE", "CCDDE" },
            new[] { "AAABB", "AAACB", "DDCCB", "EDFFF", "EEFGG" },
            new[] { "AAAABB", "AACCBB", "DDCEEF", "DGCHEF", "GGHHFF" }
        };
        private static readonly string[] Titles = { "Tile the hob surround", "Fit the fridge shelf", "Lay the sink splashback", "Inlay the tabletop" };
        private readonly string[] tray;
        private readonly List<(int x, int y)>[] shapes;
        private readonly int[] owners;
        private readonly int[] slots;
        private readonly int level;
        private int selected = -1;
        private int Width => tray[0].Length;
        private static readonly Paint[] Colors = { Paint.Blue, Paint.Honey, Paint.Lavender, Paint.Mint, Paint.Peach, Paint.Teal, Paint.Lilac, Paint.Oat };
        public override string Title => Titles[level];
        public override string Guide => "Drag the tiles into the tray. Fill every square. You can move a fitted piece again.";
        private int Step => Math.Min(78, Math.Min(408 / tray.Length, 465 / Width));
        private float Left => -215 - (Width - 1) * Step / 2f;
        private float Top => (tray.Length - 1) * Step / 2f;
        private bool dragging;
        private int gripX, gripY;
        private float pointerX, pointerY;
        private float sealTime;
        public bool Sealed => sealTime >= 1.1f;
        public KitchenTiles(int level)
        {
            this.level = level;
            tray = Trays[level];
            string plan = string.Concat(tray);
            owners = Enumerable.Repeat(-1, plan.Length).ToArray();
            shapes = new List<(int, int)>[plan.Max() - 'A' + 1];
            for (int i = 0; i < shapes.Length; i++)
            {
                char key = (char)('A' + i);
                int first = plan.IndexOf(key);
                shapes[i] = new List<(int, int)>();
                for (int j = first; j < plan.Length; j++)
                    if (plan[j] == key) shapes[i].Add((j % Width - first % Width, j / Width - first / Width));
            }
            slots = Enumerable.Range(0, shapes.Length).OrderBy(i => (5 * i + 3) % 11).ToArray();
            Feedback();
        }

        private void Feedback()
        {
            int left = shapes.Length - owners.Where(id => id >= 0).Distinct().Count();
            Status = selected < 0 ? $"{left} pieces to fit" : $"Place piece {(char)('A' + selected)} by its dotted square.";
        }

        private bool Fits(int x, int y)
        {
            foreach (var (dx, dy) in shapes[selected])
            {
                int col = x + dx, row = y + dy;
                if (col < 0 || col >= Width || row < 0 || row >= tray.Length) return false;
                int owner = owners[row * Width + col];
                if (owner >= 0 && owner != selected) return false;
            }
            return true;
        }

        private void Place(int x, int y)
        {
            for (int i = 0; i < owners.Length; i++) if (owners[i] == selected) owners[i] = -1;
            foreach (var (dx, dy) in shapes[selected]) owners[(y + dy) * Width + x + dx] = selected;
            selected = -1;
            Won = owners.All(owner => owner >= 0);
            Feedback();
            if (Won) Status = "Every tile fits. Sealing the glaze...";
        }

        public override void Press(int id)
        {
            if (id >= 100 && id < 100 + shapes.Length) selected = id - 100;
            else if (id >= 0 && id < owners.Length)
            {
                if (selected >= 0 && Fits(id % Width, id / Width)) { Place(id % Width, id / Width); return; }
                if (owners[id] >= 0) selected = owners[id];
                else { Status = "Try another spot or choose a different tile."; return; }
            }
            Feedback();
        }

        private (float x, float y) RackOrigin(int piece)
        {
            int slot = Array.IndexOf(slots, piece);
            var shape = shapes[piece];
            float midX = (shape.Min(p => p.x) + shape.Max(p => p.x)) / 2f;
            return (143 + slot % 2 * 174 - midX * 24, 154 - slot / 2 * 102 + shape.Max(p => p.y) * 12);
        }

        public bool Grab(int id, float x, float y)
        {
            if (Won) return false;
            int piece = id >= 100 ? id - 100 : id >= 0 && id < owners.Length ? owners[id] : -1;
            if (piece < 0 || piece >= shapes.Length) return false;
            selected = piece;
            if (id >= 100)
            {
                var origin = RackOrigin(piece);
                (gripX, gripY) = shapes[piece].OrderBy(p => Math.Pow(origin.x + p.x * 24 - x, 2) + Math.Pow(origin.y - p.y * 24 - y, 2)).First();
            }
            else
            {
                int first = Array.IndexOf(owners, piece);
                gripX = id % Width - first % Width;
                gripY = id / Width - first / Width;
            }
            dragging = true;
            Hover(x, y);
            return true;
        }

        private int Col => (int)Math.Floor((pointerX - Left) / Step + .5) - gripX;
        private int Row => (int)Math.Floor((Top - pointerY) / Step + .5) - gripY;
        public void Hover(float x, float y) { pointerX = x; pointerY = y; }
        public void Drop(bool allow)
        {
            if (!dragging) return;
            dragging = false;
            if (allow && Fits(Col, Row)) Place(Col, Row);
            else { selected = -1; Feedback(); }
        }

        public override bool Tick(float dt)
        {
            if (!Won || Sealed) return false;
            sealTime += dt;
            return true;
        }

        public override void Draw(PuzzleCanvas c)
        {
            c.Box(-1, -215, 0, Width * Step + 16, tray.Length * Step + 16, "", Paint.Oat);
            for (int i = 0; i < owners.Length; i++)
            {
                int col = i % Width, row = i / Width, owner = owners[i];
                float x = Left + col * Step, y = Top - row * Step;
                bool filled = owner >= 0 && !(dragging && owner == selected);
                c.Box(i, x, y, Step - 2, Step - 2, "", filled ? Colors[owner] : Paint.Paper);
                if (filled)
                {
                    bool glazed = Won && sealTime >= (col + row) * .075f;
                    c.Box(-1, x, y, Step * (glazed ? .47f : .22f), Step * (glazed ? .47f : .22f), "", glazed ? Paint.Honey : Colors[owner]);
                }
            }
            for (int s = 0; s < slots.Length; s++)
            {
                int p = slots[s], action = 100 + p;
                bool placed = owners.Contains(p);
                c.Box(placed ? -1 : action, 143 + s % 2 * 174, 154 - s / 2 * 102, 158, 96, placed ? "Fitted" : "", p == selected ? Paint.Honey : Paint.Paper);
                if (placed) continue;
                var origin = RackOrigin(p);
                foreach (var (dx, dy) in shapes[p])
                    c.Box(action, origin.x + dx * 24, origin.y - dy * 24, 24, 24, "", Colors[p]);
                c.Box(-1, origin.x, origin.y, 7, 7, "", Paint.Dark);
            }
            if (!dragging) return;
            bool fits = Fits(Col, Row);
            float ax = fits ? Left + Col * Step : pointerX - gripX * Step;
            float ay = fits ? Top - Row * Step : pointerY + gripY * Step;
            foreach (var (dx, dy) in shapes[selected])
            {
                float x = ax + dx * Step, y = ay - dy * Step;
                // Clip the floating tile to the work mat.
                if (Math.Abs(x) + Step / 2f > 510 || Math.Abs(y) + Step / 2f > 234) continue;
                c.Box(-1, x, y, Step - 4, Step - 4, "", fits ? Paint.Mint : Colors[selected]);
            }
        }
    }
}
