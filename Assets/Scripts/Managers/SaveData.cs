using System;
using System.Collections.Generic;

namespace SecondLife.Managers
{
    /// <summary>
    /// Everything that gets written to save.json.
    /// Serialized with Unity's JsonUtility, so only use fields JsonUtility supports
    /// (public fields of primitive types, strings, arrays, List&lt;T&gt; of [Serializable] classes).
    ///
    /// Example file:
    /// {
    ///   "version": 1,
    ///   "lastScene": "Kitchen",
    ///   "rooms": [
    ///     { "roomId": "LivingRoom", "completed": [true, true, false, false] },
    ///     { "roomId": "Kitchen",    "completed": [true, false, false, false] }
    ///   ]
    /// }
    ///
    /// To extend: add a new public field here (give it a default value so old saves still load),
    /// and bump CurrentVersion if you ever need to migrate old data.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        /// <summary>Format version of this file.</summary>
        public int version = CurrentVersion;

        /// <summary>Name of the last Corridor/Room scene the player was in ("" = none). Used by the Play button.</summary>
        public string lastScene = "";

        /// <summary>One entry per room the player has progress in.</summary>
        public List<RoomSaveData> rooms = new List<RoomSaveData>();

        /// <summary>
        /// Returns the entry for a room, creating it if needed and making sure its
        /// completed[] array has exactly <paramref name="objectCount"/> slots
        /// (existing values are kept if the count changed, e.g. you added an object to a room).
        /// </summary>
        public RoomSaveData GetOrCreateRoom(RoomId room, int objectCount)
        {
            string key = room.ToString();
            RoomSaveData entry = rooms.Find(r => r.roomId == key);
            if (entry == null)
            {
                entry = new RoomSaveData { roomId = key, completed = new bool[objectCount] };
                rooms.Add(entry);
            }
            else if (entry.completed == null || entry.completed.Length != objectCount)
            {
                bool[] resized = new bool[objectCount];
                if (entry.completed != null)
                    Array.Copy(entry.completed, resized, Math.Min(entry.completed.Length, objectCount));
                entry.completed = resized;
            }
            return entry;
        }
    }

    /// <summary>Progress for one room: completed[i] is true when object-level i has been restored.</summary>
    [Serializable]
    public class RoomSaveData
    {
        /// <summary>RoomId enum name, e.g. "LivingRoom".</summary>
        public string roomId;

        /// <summary>One flag per object in the room, in the same order as RoomData.objects.</summary>
        public bool[] completed;
    }

    /// <summary>Completed / total level count for a room (used by the corridor door labels).</summary>
    public readonly struct RoomProgress
    {
        public readonly int Completed;
        public readonly int Total;

        public RoomProgress(int completed, int total)
        {
            Completed = completed;
            Total = total;
        }

        public bool IsComplete => Total > 0 && Completed >= Total;

        public override string ToString() => $"{Completed}/{Total}";
    }
}
