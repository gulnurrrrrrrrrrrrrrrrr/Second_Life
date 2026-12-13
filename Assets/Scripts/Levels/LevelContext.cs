using SecondLife.Rooms;

namespace SecondLife.Levels
{
    /// <summary>
    /// Hands "which object is being repaired" from the room scene to the level scene.
    /// Set by RoomController right before loading a level; read by LevelBase.
    /// </summary>
    public static class LevelContext
    {
        public static bool HasLevel { get; private set; }
        public static RoomId Room { get; private set; }
        public static int Index { get; private set; }
        public static RoomObjectData ObjectData { get; private set; }
        /// <summary>Scene to go back to when the level ends.</summary>
        public static string ReturnScene { get; private set; }

        public static void Set(RoomId room, int index, RoomObjectData objectData, string returnScene)
        {
            HasLevel = true;
            Room = room;
            Index = index;
            ObjectData = objectData;
            ReturnScene = returnScene;
        }

        public static void Clear()
        {
            HasLevel = false;
            ObjectData = null;
            ReturnScene = null;
        }
    }
}
