using System;
using System.IO;
using SecondLife.Rooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecondLife.Managers
{
    /// <summary>
    /// Persistent singleton that owns the player's progress and saves it to
    /// Application.persistentDataPath/save.json.
    ///
    /// Unlock rule: inside a room, object 0 is always unlocked and object N unlocks once
    /// object N-1 is completed. Rooms never lock each other.
    /// </summary>
    public class ProgressManager : MonoBehaviour
    {
        public static ProgressManager Instance { get; private set; }

        [Tooltip("Every room in the game. Object counts come from these assets.")]
        [SerializeField] private RoomData[] rooms = Array.Empty<RoomData>();

        [Tooltip("File name inside Application.persistentDataPath.")]
        [SerializeField] private string saveFileName = "save.json";

        private SaveData data = new SaveData();

        /// <summary>Raised after any level is completed or progress is reset.</summary>
        public event Action ProgressChanged;

        public string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);
        public bool HasSaveFile => File.Exists(SavePath);

        public bool HouseRestored =>
            GetRoomProgress(RoomId.LivingRoom).IsComplete && GetRoomProgress(RoomId.Kitchen).IsComplete &&
            GetRoomProgress(RoomId.Bathroom).IsComplete && GetRoomProgress(RoomId.Bedroom).IsComplete;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);

            Load();
            AdService.Start();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }


        private void OnDestroy()
        {
            if (Instance != this) return;
            AdService.Stop();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        // ------------------------------------------------------------------ queries

        /// <summary>The RoomData asset for a room, or null if it isn't registered on this manager.</summary>
        public RoomData GetRoomData(RoomId room)
        {
            foreach (RoomData r in rooms)
                if (r != null && r.roomId == room) return r;
            return null;
        }

        /// <summary>Number of object-levels in a room.</summary>
        public int GetObjectCount(RoomId room)
        {
            RoomData r = GetRoomData(room);
            return r != null ? r.objects.Count : 0;
        }

        public bool IsCompleted(RoomId room, int index)
        {
            int count = GetObjectCount(room);
            if (index < 0 || index >= count) return false;
            return data.GetOrCreateRoom(room, count).completed[index];
        }

        public bool IsUnlocked(RoomId room, int index)
        {
            if (index < 0 || index >= GetObjectCount(room)) return false;
            return index == 0 || IsCompleted(room, index - 1);
        }

        public RoomProgress GetRoomProgress(RoomId room)
        {
            int count = GetObjectCount(room);
            if (count == 0) return new RoomProgress(0, 0);

            int done = 0;
            foreach (bool c in data.GetOrCreateRoom(room, count).completed)
                if (c) done++;
            return new RoomProgress(done, count);
        }

        /// <summary>Scene the Play button should open: the last Corridor/Room scene, else the Corridor.</summary>
        public string GetContinueScene()
        {
            return SceneLoader.CanLoad(data.lastScene) ? data.lastScene : SceneNames.Corridor;
        }

        // ------------------------------------------------------------------ changes

        /// <summary>Marks a level as done and saves immediately.</summary>
        public void CompleteLevel(RoomId room, int index)
        {
            int count = GetObjectCount(room);
            if (index < 0 || index >= count)
            {
                Debug.LogWarning($"[ProgressManager] CompleteLevel({room}, {index}) is out of range (room has {count} objects).");
                return;
            }

            data.GetOrCreateRoom(room, count).completed[index] = true;
            Save();
            ProgressChanged?.Invoke();
        }

        /// <summary>Wipes all progress (also available from the component's ⋮ menu in the Inspector).</summary>
        [ContextMenu("Reset Progress")]
        public void ResetProgress()
        {
            data = new SaveData();
            Save();
            ProgressChanged?.Invoke();
            Debug.Log("[ProgressManager] Progress reset.");
        }

        // ------------------------------------------------------------------ save / load

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, json);   // write to a temp file first so a crash can't corrupt the save
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ProgressManager] Could not save to {SavePath}: {e.Message}");
            }
        }

        private void Load()
        {
            data = new SaveData();
            if (!HasSaveFile) return;

            try
            {
                SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (loaded != null)
                {
                    loaded.rooms ??= new System.Collections.Generic.List<RoomSaveData>();
                    data = loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ProgressManager] Save file is unreadable, starting fresh: {e.Message}");
            }
        }

        /// <summary>Remembers the last Corridor/Room scene so Play can resume there.</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            bool isHubOrRoom = scene.name == SceneNames.Corridor;
            foreach (RoomData r in rooms)
                if (r != null && r.sceneName == scene.name) isHubOrRoom = true;

            if (isHubOrRoom && data.lastScene != scene.name)
            {
                data.lastScene = scene.name;
                Save();
            }
        }
    }
}
