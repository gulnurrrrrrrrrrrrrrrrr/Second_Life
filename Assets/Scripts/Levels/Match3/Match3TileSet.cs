using UnityEngine;

namespace SecondLife.Levels.Match3
{
    /// <summary>
    /// All match-3 art in one asset (Assets/Data/Match3/Match3TileSet.asset).
    /// Swap tile icons here, or overwrite the PNGs in Assets/Sprites/Match3/ with the same file names.
    /// </summary>
    [CreateAssetMenu(menuName = "Second Life/Match-3 Tile Set", fileName = "Match3TileSet")]
    public class Match3TileSet : ScriptableObject
    {
        [Header("Tile icons")]
        public Sprite Tile_Nail;
        public Sprite Tile_Bolt;
        public Sprite Tile_WoodPlank;
        public Sprite Tile_FabricPatch;
        public Sprite Tile_PaintCan;
        public Sprite Tile_GlassShard;

        [Header("Line-clear special (drawn on top of the tile icon)")]
        public Sprite LineClear_Row;
        public Sprite LineClear_Column;

        [Header("Board")]
        public Sprite Cell_Light;
        public Sprite Cell_Dark;
        public Sprite Tile_Selected;

        public Sprite GetTileSprite(TileType type)
        {
            switch (type)
            {
                case TileType.Nail: return Tile_Nail;
                case TileType.Bolt: return Tile_Bolt;
                case TileType.WoodPlank: return Tile_WoodPlank;
                case TileType.FabricPatch: return Tile_FabricPatch;
                case TileType.PaintCan: return Tile_PaintCan;
                case TileType.GlassShard: return Tile_GlassShard;
                default: return null;
            }
        }

        public Sprite GetSpecialSprite(SpecialType special) =>
            special == SpecialType.LineRow ? LineClear_Row :
            special == SpecialType.LineColumn ? LineClear_Column : null;
    }
}
