using System;
using System.Collections.Generic;
using SecondLife.Levels.Match3;
using SecondLife.Managers;
using UnityEngine;

namespace SecondLife.Rooms
{
    /// <summary>
    /// All data for one room: its scene, background art and the list of repairable objects.
    /// One asset per room lives in Assets/Data/Rooms/. The same RoomController + Room prefab
    /// is used in every room scene; only this asset differs.
    ///
    /// Positions/sizes are in UI units of the 1920x1080 reference canvas, measured from the
    /// center of the screen (x right, y up).
    /// </summary>
    [CreateAssetMenu(menuName = "Second Life/Room Data", fileName = "RoomData")]
    public class RoomData : ScriptableObject
    {
        public RoomId roomId;
        [Tooltip("Name shown on the corridor door and the room title.")]
        public string displayName = "Room";
        [Tooltip("Scene that holds this room (must be in the Build Profiles scene list).")]
        public string sceneName = "";

        [Header("Art")]
        public Sprite background;

        [Header("Repairable objects - list order is the unlock order")]
        public List<RoomObjectData> objects = new List<RoomObjectData>();

        [Header("Static decoration (not clickable)")]
        public List<RoomDecorData> decor = new List<RoomDecorData>();
    }

    /// <summary>One broken object = one level.</summary>
    [Serializable]
    public class RoomObjectData
    {
        [Tooltip("Shown under the object and in the level title.")]
        public string objectName = "Object";
        [Tooltip("e.g. Couch_Broken")]
        public Sprite brokenSprite;
        [Tooltip("e.g. Couch_Restored")]
        public Sprite restoredSprite;
        [Tooltip("Center of the object on the 1920x1080 canvas (0,0 = screen center).")]
        public Vector2 position;
        [Tooltip("Box the sprite is fitted into (aspect ratio is kept).")]
        public Vector2 size = new Vector2(288, 288);
        [Tooltip("Match-3 level for this object: goals, moves, blocked cells, background (Assets/Data/Levels/).")]
        public Match3LevelData levelData;
        [Tooltip("Scene that plays this object's level. Leave as Level_Match3 unless you build a different kind of mini-game.")]
        public string levelSceneName = SceneNames.DefaultLevel;
    }

    /// <summary>Non-interactive furniture/props that just make the room look lived in.</summary>
    [Serializable]
    public class RoomDecorData
    {
        public string decorName = "Decor";
        public Sprite sprite;
        public Vector2 position;
        public Vector2 size = new Vector2(192, 192);
    }
}
