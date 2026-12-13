using System;
using System.Collections.Generic;
using UnityEngine;

namespace SecondLife.Levels.Match3
{
    /// <summary>The repair materials that appear as tiles. Add new types at the END (assets store the number).</summary>
    public enum TileType
    {
        Nail = 0,
        Bolt = 1,
        WoodPlank = 2,
        FabricPatch = 3,
        PaintCan = 4,
        GlassShard = 5,
    }

    /// <summary>"Clear <count> tiles of <type>".</summary>
    [Serializable]
    public class CollectionGoal
    {
        public TileType type = TileType.Nail;
        [Min(1)] public int count = 10;
    }

    /// <summary>
    /// One match-3 level. One asset per repairable object lives in Assets/Data/Levels/ and is linked from the
    /// room's RoomData (object → Level Data). Everything about the level is tweakable here, nothing is in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Second Life/Match-3 Level", fileName = "Match3Level")]
    public class Match3LevelData : ScriptableObject
    {
        [Tooltip("The mini-game played when repairing this object.")]
        public RepairGame game;

        [Header("Board")]
        [Range(4, 10)] public int columns = 7;
        [Range(4, 10)] public int rows = 8;
        [Tooltip("Cells that never hold tiles. (0,0) = bottom-left, x = column, y = row.")]
        public List<Vector2Int> blockedCells = new List<Vector2Int>();
        [Tooltip("Tile types that can appear (at least 3). Goals should use types from this list.")]
        public List<TileType> tileTypes = new List<TileType>
        {
            TileType.Nail, TileType.Bolt, TileType.WoodPlank, TileType.FabricPatch, TileType.PaintCan, TileType.GlassShard,
        };

        [Header("Rules")]
        [Tooltip("1-2 goals. All must reach 0 to win.")]
        public List<CollectionGoal> goals = new List<CollectionGoal> { new CollectionGoal() };
        [Min(1)] public int moveLimit = 12;
        [Tooltip("0 = different board every time; any other number = the same starting board every time.")]
        public int randomSeed = 0;

        [Header("Look")]
        [Tooltip("Full-screen backdrop for this level (e.g. a blurred illustration of the room).")]
        public Sprite LevelBackground;
        [Tooltip("Show the broken object as a prop next to the board.")]
        public bool showObjectProp = true;
    }
}
