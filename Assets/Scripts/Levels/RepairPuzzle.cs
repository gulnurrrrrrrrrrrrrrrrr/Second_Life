using System;

namespace SecondLife.Levels
{
    // Values are serialized in the level assets.
    public enum RepairGame { Match3, BookTowers, PlugPairs, LampCircuit, HeatDial, ShelfSlide, PipeRoute, TableBalance, WaterMeasure, MirrorPattern, DrainMaze, SpinSequence, QuiltPattern, WardrobeCode, DrawerPegs, DeskInlay, KitchenTiles, TapNetwork }

    internal enum Paint { Paper, Lavender, Blue, Mint, Honey, Dark, Peach, Teal, Lilac, Oat }

    internal abstract class PuzzleCanvas
    {
        // A negative action makes a decorative, non-interactive piece.
        public abstract void Box(int action, float x, float y, float width, float height, string text, Paint paint);
        public abstract void Line(float x1, float y1, float x2, float y2, float thickness, Paint paint);
        public void Grid(int action, int cell, int columns, int rows, int step, string text, Paint paint)
        {
            float x = (cell % columns - (columns - 1) / 2f) * step;
            float y = ((rows - 1) / 2f - cell / columns) * step;
            Box(action, x, y, step - 6, step - 6, text, paint);
        }
    }

    internal abstract class RepairPuzzle
    {
        public abstract string Title { get; }
        public abstract string Guide { get; }
        public string Status { get; protected set; }
        public bool Won { get; protected set; }
        public abstract void Draw(PuzzleCanvas canvas);
        public abstract void Press(int action);
        public virtual bool Tick(float seconds) => false;

        protected static void Shuffle<T>(Random random, T[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }

        public static RepairPuzzle Create(RepairGame kind, Random rng, int variant = 0) => kind switch
        {
            RepairGame.BookTowers => new BookTowers(),
            RepairGame.PlugPairs => new PlugPairs(rng),
            RepairGame.LampCircuit => new LampCircuit(),
            RepairGame.HeatDial => new HeatDial(),
            RepairGame.ShelfSlide => new ShelfSlide(rng),
            RepairGame.PipeRoute => new PipeRoute(),
            RepairGame.TableBalance => new TableBalance(),
            RepairGame.WaterMeasure => new WaterMeasure(),
            RepairGame.MirrorPattern => new MirrorPattern(),
            RepairGame.DrainMaze => new DrainMaze(),
            RepairGame.SpinSequence => new SpinSequence(rng),
            RepairGame.QuiltPattern => new QuiltPattern(variant),
            RepairGame.KitchenTiles => new KitchenTiles(variant),
            RepairGame.TapNetwork => new TapNetwork(variant),
            RepairGame.WardrobeCode => new WardrobeCode(rng),
            RepairGame.DrawerPegs => new DrawerPegs(),
            RepairGame.DeskInlay => new DeskInlay(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
