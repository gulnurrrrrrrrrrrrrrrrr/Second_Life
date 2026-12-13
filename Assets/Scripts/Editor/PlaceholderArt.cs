using System.IO;
using UnityEngine;
using static SecondLife.EditorTools.PixelArt;

namespace SecondLife.EditorTools
{
    /// <summary>
    /// Draws the placeholder PNGs. Every method only writes a file if it does NOT exist yet,
    /// so once you drop real art over a placeholder (same file name) the builder never touches it.
    /// </summary>
    internal static class PlaceholderArt
    {
        public enum WallStyle { Stripes, Bricks }
        public enum FloorStyle { Wood, Grey, Tiles, Parquet }

        // Room backgrounds are 320x180 pixels, shown 6x on the 1920x1080 canvas.
        public const int BgW = 320, BgH = 180, FloorTop = 98;

        private static readonly Color32 FrameOuter = C(88, 62, 50);
        private static readonly Color32 FrameInner = C(140, 100, 80);

        public static bool Exists(string path) => File.Exists(path);

        // ------------------------------------------------------------------ backgrounds

        public static void RoomBackground(string path, WallStyle wall, FloorStyle floor, Color32 wallA, Color32 wallB, Color32 woodTint, bool frame = true)
        {
            if (Exists(path)) return;
            var a = new PixelArt(BgW, BgH);
            var rng = new System.Random(Hash(path));

            // Floor
            for (int y = 0; y < FloorTop; y++)
                for (int x = 0; x < BgW; x++)
                    a.Set(x, y, FloorPixel(floor, x, y, woodTint, rng));

            // Soft shadow where floor meets wall
            for (int y = FloorTop - 6; y < FloorTop; y++)
                for (int x = 0; x < BgW; x++)
                    a.Set(x, y, Scale(a.Get(x, y), 0.86f + 0.02f * (FloorTop - y)));

            // Wall
            for (int y = FloorTop + 3; y < BgH; y++)
                for (int x = 0; x < BgW; x++)
                    a.Set(x, y, WallPixel(wall, x, y - (FloorTop + 3), wallA, wallB));

            // Baseboard
            a.Rect(0, FloorTop, BgW, 1, C(150, 80, 75));
            a.Rect(0, FloorTop + 1, BgW, 2, C(200, 112, 100));
            // Cornice
            a.Rect(0, BgH - 8, BgW, 2, Scale(wallB, 0.8f));
            a.Rect(0, BgH - 6, BgW, 6, Scale(wallA, 0.72f));

            if (frame)
            {
                for (int i = 0; i < 4; i++) a.Outline(i, i, BgW - 2 * i, BgH - 2 * i, FrameOuter);
                a.Outline(4, 4, BgW - 8, BgH - 8, FrameInner);
            }
            a.Save(path);
        }

        /// <summary>Darker full-wood background for the level/workbench screen.</summary>
        public static void WorkbenchBackground(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(BgW, BgH);
            var rng = new System.Random(7);
            for (int y = 0; y < BgH; y++)
                for (int x = 0; x < BgW; x++)
                {
                    Color32 c = FloorPixel(FloorStyle.Wood, x, y, C(165, 118, 84), rng);
                    float dx = (x - BgW / 2f) / (BgW / 2f), dy = (y - BgH / 2f) / (BgH / 2f);
                    a.Set(x, y, Scale(c, 1f - 0.35f * Mathf.Clamp01(dx * dx + dy * dy - 0.2f)));
                }
            a.Save(path);
        }

        private static Color32 WallPixel(WallStyle style, int x, int y, Color32 a, Color32 b)
        {
            if (style == WallStyle.Stripes)
                return (x % 10) < 4 ? b : a;

            // Bricks: 12x6 with offset rows and 1px mortar
            int row = y / 6;
            bool mortar = y % 6 == 0 || (x + (row % 2) * 6) % 12 == 0;
            return mortar ? b : a;
        }

        private static Color32 FloorPixel(FloorStyle style, int x, int y, Color32 wood, System.Random rng)
        {
            switch (style)
            {
                case FloorStyle.Grey:
                {
                    Color32 c = (x % 20 == 0 || y % 20 == 0) ? C(190, 192, 199) : C(208, 210, 215);
                    return rng.NextDouble() < 0.02 ? Scale(c, 0.96f) : c;
                }
                case FloorStyle.Tiles:
                {
                    const int s = 14;
                    if (x % s == 0 || y % s == 0) return C(188, 208, 222);
                    return ((x / s) + (y / s)) % 2 == 0 ? C(150, 200, 228) : C(236, 242, 246);
                }
                case FloorStyle.Parquet:
                {
                    int col = x / 8;
                    int seg = (y + col * 11) / 24;
                    if (x % 8 == 0 || (y + col * 11) % 24 == 0) return Scale(wood, 0.8f);
                    float k = ((col + seg) % 3) switch { 0 => 1f, 1 => 0.94f, _ => 0.97f };
                    return Scale(wood, k);
                }
                default: // Wood planks
                {
                    int row = y / 6;
                    int seg = (x + row * 17) / 40;
                    if (y % 6 == 0 || (x + row * 17) % 40 == 0) return Scale(wood, 0.82f);
                    float k = ((row * 7 + seg * 3) % 3) switch { 0 => 1f, 1 => 0.95f, _ => 0.975f };
                    Color32 c = Scale(wood, k);
                    return rng.NextDouble() < 0.015 ? Scale(c, 0.9f) : c;
                }
            }
        }

        // ------------------------------------------------------------------ doors

        public static void Door(string path, Color32 doorColor)
        {
            if (Exists(path)) return;
            var a = new PixelArt(32, 48);
            Color32 frame = C(110, 72, 55), frameLight = C(150, 104, 80), dark = C(60, 40, 32);

            a.Rect(0, 0, 32, 48, frame);
            a.Rect(1, 46, 30, 1, frameLight);
            a.Rect(3, 0, 26, 45, doorColor);
            a.Rect(27, 0, 2, 45, Scale(doorColor, 0.82f));            // right-side shading
            a.Rect(3, 44, 26, 1, Scale(doorColor, 1.12f));            // top highlight
            foreach (int py in new[] { 5, 25 })                       // two recessed panels
            {
                a.Rect(7, py, 18, 15, Scale(doorColor, 0.86f));
                a.Rect(7, py + 14, 18, 1, Scale(doorColor, 0.7f));
                a.Rect(7, py, 1, 15, Scale(doorColor, 0.7f));
                a.Rect(8, py, 17, 1, Scale(doorColor, 1.1f));
            }
            a.Rect(23, 22, 3, 3, C(240, 200, 90));                    // knob
            a.Set(25, 22, C(180, 140, 60));
            a.Rect(0, 0, 1, 48, dark); a.Rect(31, 0, 1, 48, dark); a.Rect(0, 47, 32, 1, dark);
            a.Save(path);
        }

        // ------------------------------------------------------------------ small UI pieces

        public static void Panel(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(16, 16);
            Color32 border = C(78, 52, 42);
            a.Rect(0, 0, 16, 16, border);
            a.Rect(2, 2, 12, 12, C(242, 228, 210));
            a.Rect(2, 13, 12, 1, C(255, 246, 232));
            a.Rect(2, 2, 12, 1, C(222, 200, 180));
            a.Rect(1, 1, 14, 1, C(120, 84, 66));
            ClearCorners(a);
            a.Save(path);
        }

        public static void Bar(string path, Color32 fill)
        {
            if (Exists(path)) return;
            var a = new PixelArt(12, 6);
            a.Rect(0, 0, 12, 6, C(62, 42, 36));
            a.Rect(1, 1, 10, 4, fill);
            a.Rect(1, 4, 10, 1, Scale(fill, 1.15f));
            ClearCorners(a);
            a.Save(path);
        }

        public static void SliderHandle(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(10, 12);
            a.Rect(0, 0, 10, 12, C(62, 42, 36));
            a.Rect(1, 2, 8, 9, C(240, 226, 206));
            a.Rect(1, 1, 8, 1, C(190, 160, 140));
            a.Rect(2, 9, 6, 1, C(255, 248, 238));
            ClearCorners(a);
            a.Save(path);
        }

        public static void Padlock(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(12, 15);
            Color32 outline = C(60, 40, 25), steel = C(178, 178, 190), gold = C(232, 186, 72), goldDark = C(186, 138, 48);
            // Shackle
            a.Rect(2, 7, 8, 8, outline);
            a.Rect(3, 8, 6, 6, steel);
            a.Rect(5, 7, 2, 6, C(0, 0, 0, 0));
            a.Rect(4, 7, 1, 6, outline); a.Rect(7, 7, 1, 6, outline);
            a.Set(2, 14, C(0, 0, 0, 0)); a.Set(9, 14, C(0, 0, 0, 0));
            // Body
            a.Rect(0, 0, 12, 8, outline);
            a.Rect(1, 1, 10, 6, gold);
            a.Rect(1, 1, 10, 1, goldDark);
            a.Rect(1, 6, 10, 1, C(250, 214, 120));
            a.Rect(5, 2, 2, 3, outline);
            a.Save(path);
        }

        // ------------------------------------------------------------------ match-3

        public enum Glyph { Nail, Bolt, Plank, Fabric, PaintCan, Glass }

        /// <summary>32x32 flat-coloured rounded tile with a simple light symbol, one colour per material.</summary>
        public static void Tile(string path, Color32 color, Glyph glyph)
        {
            if (Exists(path)) return;
            var a = new PixelArt(32, 32);
            Color32 border = Scale(color, 0.55f), light = Lerp(color, C(255, 255, 255), 0.72f), dark = Scale(color, 0.45f);

            a.Rect(1, 1, 30, 30, border);
            a.Rect(3, 3, 26, 26, color);
            a.Rect(3, 27, 26, 1, Scale(color, 1.15f));
            a.Rect(3, 3, 26, 1, Scale(color, 0.85f));
            foreach (var (x, y) in new[] { (1, 1), (30, 1), (1, 30), (30, 30), (2, 1), (1, 2), (29, 1), (30, 2), (1, 29), (2, 30), (30, 29), (29, 30) })
                a.Set(x, y, new Color32(0, 0, 0, 0));

            switch (glyph)
            {
                case Glyph.Nail:
                    a.Rect(10, 23, 12, 3, light); a.Rect(10, 22, 12, 1, dark);
                    a.Rect(15, 9, 3, 13, light); a.Rect(18, 9, 1, 13, dark);
                    a.Rect(16, 7, 1, 2, light);
                    break;
                case Glyph.Bolt:
                    FillPoly(a, light, (16, 25), (24, 20.5f), (24, 11.5f), (16, 7), (8, 11.5f), (8, 20.5f));
                    for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                        if ((x - 16) * (x - 16) + (y - 16) * (y - 16) <= 12) a.Set(x, y, dark);
                    break;
                case Glyph.Plank:
                    a.Rect(5, 11, 22, 10, light);
                    a.Rect(5, 11, 22, 1, dark); a.Rect(5, 20, 22, 1, dark);
                    a.Rect(8, 15, 8, 1, Scale(light, 0.8f)); a.Rect(14, 17, 9, 1, Scale(light, 0.8f));
                    a.Rect(7, 13, 2, 2, dark); a.Rect(23, 17, 2, 2, dark);
                    break;
                case Glyph.Fabric:
                    a.Rect(7, 7, 18, 18, light);
                    for (int i = 8; i < 24; i += 3)
                    {
                        a.Rect(i, 9, 2, 1, dark); a.Rect(i, 22, 2, 1, dark);
                        a.Rect(9, i, 1, 2, dark); a.Rect(22, i, 1, 2, dark);
                    }
                    break;
                case Glyph.PaintCan:
                    a.Rect(9, 6, 14, 15, light);
                    a.Rect(8, 20, 16, 3, Scale(light, 0.85f));
                    a.Rect(9, 12, 14, 4, dark);
                    for (int x = 11; x <= 21; x++) a.Set(x, 26 - Mathf.Abs(x - 16) / 2, dark);
                    a.Rect(12, 21, 3, 3, Scale(color, 1.2f)); a.Rect(13, 17, 2, 4, Scale(color, 1.2f));
                    break;
                case Glyph.Glass:
                    FillPoly(a, light, (9, 6), (24, 10), (14, 26));
                    a.Rect(13, 12, 2, 6, C(255, 255, 255));
                    a.Rect(18, 10, 3, 1, Scale(light, 0.85f));
                    break;
            }
            a.Save(path);
        }

        private static void FillPoly(PixelArt a, Color32 c, params (float x, float y)[] pts)
        {
            for (int y = 0; y < a.H; y++)
                for (int x = 0; x < a.W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if ((pts[i].y > py) != (pts[j].y > py) &&
                            px < (pts[j].x - pts[i].x) * (py - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                            inside = !inside;
                    if (inside) a.Set(x, y, c);
                }
        }

        /// <summary>Double-headed arrow overlay marking a line-clear tile (horizontal = clears its row).</summary>
        public static void LineClear(string path, bool horizontal)
        {
            if (Exists(path)) return;
            var mask = new bool[32, 32];
            void M(int x, int y) { if (x >= 0 && y >= 0 && x < 32 && y < 32) mask[x, y] = true; }
            for (int x = 7; x <= 24; x++) { M(x, 15); M(x, 16); }
            for (int d = 0; d < 6; d++)
                for (int y = 15 - d; y <= 16 + d; y++) { M(2 + d, y); M(29 - d, y); }

            var a = new PixelArt(32, 32);
            Color32 white = C(255, 252, 240), outline = C(40, 28, 24);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    int sx = horizontal ? x : y, sy = horizontal ? y : x;
                    if (mask[sx, sy]) { a.Set(x, y, white); continue; }
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            int nx = sx + dx, ny = sy + dy;
                            near = nx >= 0 && ny >= 0 && nx < 32 && ny < 32 && mask[nx, ny];
                        }
                    if (near) a.Set(x, y, outline);
                }
            a.Save(path);
        }

        public static void Gear(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(16, 16);
            Color32 fill = C(250, 238, 222), outline = C(60, 40, 34);
            bool In(int x, int y)
            {
                float dx = x - 7.5f, dy = y - 7.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                bool tooth = Mathf.Cos(ang * 8f) > 0.2f;
                return (r < 5.2f || (r < 7.3f && tooth)) && r > 2.1f;
            }
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (In(x, y)) { a.Set(x, y, fill); continue; }
                    if (In(x + 1, y) || In(x - 1, y) || In(x, y + 1) || In(x, y - 1)) a.Set(x, y, outline);
                }
            a.Save(path);
        }

        public static void BackArrow(string path)
        {
            if (Exists(path)) return;
            var a = new PixelArt(16, 16);
            Color32 fill = C(250, 238, 222), outline = C(60, 40, 34);
            bool In(int x, int y) =>
                (x >= 6 && x <= 13 && y >= 6 && y <= 9) ||
                (x >= 2 && x <= 7 && Mathf.Abs(y - 7.5f) <= (x - 1.5f));
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (In(x, y)) { a.Set(x, y, fill); continue; }
                    if (In(x + 1, y) || In(x - 1, y) || In(x, y + 1) || In(x, y - 1)) a.Set(x, y, outline);
                }
            a.Save(path);
        }

        /// <summary>Soft, darker copy of a room background - a stand-in for a blurred room illustration.</summary>
        public static void Blurred(string srcPath, string path)
        {
            if (Exists(path) || !Exists(srcPath)) return;
            PixelArt src = Load(srcPath);
            Color32[] cur = (Color32[])src.P.Clone();
            for (int pass = 0; pass < 3; pass++)
                cur = BoxBlur(cur, src.W, src.H, 3);
            for (int i = 0; i < cur.Length; i++) cur[i] = Scale(cur[i], 0.72f);
            var a = new PixelArt(src.W, src.H);
            System.Array.Copy(cur, a.P, cur.Length);
            a.Save(path);
        }

        private static Color32[] BoxBlur(Color32[] p, int w, int h, int r)
        {
            var o = new Color32[p.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int rs = 0, gs = 0, bs = 0, n = 0;
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int xx = Mathf.Clamp(x + dx, 0, w - 1), yy = Mathf.Clamp(y + dy, 0, h - 1);
                            Color32 c = p[yy * w + xx];
                            rs += c.r; gs += c.g; bs += c.b; n++;
                        }
                    o[y * w + x] = new Color32((byte)(rs / n), (byte)(gs / n), (byte)(bs / n), 255);
                }
            return o;
        }

        private static void ClearCorners(PixelArt a)
        {
            var clear = new Color32(0, 0, 0, 0);
            a.Set(0, 0, clear); a.Set(a.W - 1, 0, clear); a.Set(0, a.H - 1, clear); a.Set(a.W - 1, a.H - 1, clear);
        }

        // ------------------------------------------------------------------ broken variants

        /// <summary>
        /// Makes "X_Broken.png" from "X_Restored.png": faded/dusty colours, cracks and chipped edges.
        /// Skipped if the broken file already exists (e.g. you supplied your own).
        /// </summary>
        public static void BrokenFromRestored(string restoredPath, string brokenPath)
        {
            if (Exists(brokenPath) || !Exists(restoredPath)) return;

            PixelArt a = Load(restoredPath);
            var rng = new System.Random(Hash(Path.GetFileName(restoredPath)));
            Color32 dust = C(118, 104, 94);
            Color32 crack = C(42, 30, 28);

            int opaque = 0;
            for (int i = 0; i < a.P.Length; i++)
            {
                Color32 c = a.P[i];
                if (c.a == 0) continue;
                opaque++;
                byte g = (byte)(0.3f * c.r + 0.59f * c.g + 0.11f * c.b);
                Color32 grey = new Color32(g, g, g, c.a);
                Color32 faded = Lerp(c, grey, 0.6f);
                faded = Lerp(Scale(faded, 0.78f), dust, 0.22f);
                if (rng.NextDouble() < 0.05) faded = Scale(faded, 0.85f); // grime specks
                faded.a = c.a;
                a.P[i] = faded;
            }

            // Cracks: short random walks across opaque pixels
            int cracks = 2 + opaque / 500;
            for (int n = 0; n < cracks; n++)
            {
                if (!RandomOpaque(a, rng, out int x, out int y)) break;
                int dx = rng.Next(0, 2) == 0 ? -1 : 1;
                int len = 5 + rng.Next(0, 9);
                for (int s = 0; s < len; s++)
                {
                    if (!a.In(x, y) || a.Get(x, y).a == 0) break;
                    a.Set(x, y, crack);
                    y -= 1;
                    if (rng.NextDouble() < 0.55) x += dx;
                    if (rng.NextDouble() < 0.15) dx = -dx;
                }
            }

            // Chipped edges: knock out a few pixels next to transparency
            int chips = 2 + opaque / 700;
            for (int n = 0, tries = 0; n < chips && tries < 2000; tries++)
            {
                int x = rng.Next(1, a.W - 1), y = rng.Next(1, a.H - 1);
                if (a.Get(x, y).a == 0) continue;
                bool edge = a.Get(x + 1, y).a == 0 || a.Get(x - 1, y).a == 0 || a.Get(x, y + 1).a == 0;
                if (!edge) continue;
                a.Set(x, y, new Color32(0, 0, 0, 0));
                a.Set(x + (rng.Next(0, 2) == 0 ? -1 : 1), y, new Color32(0, 0, 0, 0));
                n++;
            }

            a.Save(brokenPath);
        }

        private static bool RandomOpaque(PixelArt a, System.Random rng, out int x, out int y)
        {
            for (int t = 0; t < 500; t++)
            {
                x = rng.Next(0, a.W);
                y = rng.Next(a.H / 3, a.H);
                if (a.Get(x, y).a > 0) return true;
            }
            x = y = 0;
            return false;
        }
    }
}
