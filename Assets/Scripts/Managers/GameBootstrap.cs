using UnityEngine;

namespace SecondLife.Managers
{
    /// <summary>
    /// Spawns the persistent "Managers" prefab (ProgressManager + AudioManager) before the first
    /// scene loads, no matter which scene you press Play in. The prefab lives at
    /// Assets/Resources/Managers.prefab - edit it there to change manager settings.
    /// </summary>
    public static class GameBootstrap
    {
        private const string ManagersPrefabResourcePath = "Managers";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateManagers()
        {
            if (ProgressManager.Instance != null)
                return;

            GameObject prefab = Resources.Load<GameObject>(ManagersPrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError("[GameBootstrap] Missing Assets/Resources/Managers.prefab. Run 'Second Life > Rebuild Project'.");
                return;
            }

            GameObject managers = Object.Instantiate(prefab);
            managers.name = "[Managers]";
            Object.DontDestroyOnLoad(managers);
        }
    }
}
