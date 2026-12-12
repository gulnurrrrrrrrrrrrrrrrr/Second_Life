using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecondLife.Managers
{
    /// <summary>Names of the fixed scenes. Room scene names live in each RoomData asset.</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Corridor = "Corridor";
        /// <summary>The shared match-3 level scene. Every object uses it, driven by its own Match3LevelData.</summary>
        public const string DefaultLevel = "Level_Match3";
    }

    /// <summary>Single place that changes scenes, so pausing/time scale is always reset.</summary>
    public static class SceneLoader
    {
        public static bool CanLoad(string sceneName) =>
            !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);

        public static void Load(string sceneName)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in File > Build Profiles > Scene List.");
                return;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
