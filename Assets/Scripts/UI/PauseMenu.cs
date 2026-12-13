using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    /// <summary>
    /// Esc pause menu used in the Corridor and every room (Assets/Prefabs/UI/PauseMenu.prefab).
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsPanel settingsPanel;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            RestorationStyle.Dialog(resumeButton.transform.parent);
            RestorationStyle.Button(resumeButton, true);
            RestorationStyle.Button(settingsButton);
            RestorationStyle.Button(mainMenuButton);
            resumeButton.onClick.AddListener(Resume);
            settingsButton.onClick.AddListener(OpenSettings);
            mainMenuButton.onClick.AddListener(() => SceneLoader.Load(SceneNames.MainMenu));
            settingsPanel.Closed += () => { if (IsPaused) pausePanel.SetActive(true); };

            pausePanel.SetActive(false);
            settingsPanel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (AdService.Watching || !InputHelper.EscapePressed()) return;

            if (settingsPanel.IsOpen) settingsPanel.Close();
            else if (IsPaused) Resume();
            else Pause();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void Pause()
        {
            IsPaused = true;
            AdService.Banner(false);
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
        }

        public void Resume()
        {
            IsPaused = false;
            FindAnyObjectByType<RoomSelection>()?.RefreshEnding();
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            settingsPanel.gameObject.SetActive(false);
        }

        private void OpenSettings()
        {
            pausePanel.SetActive(false);
            settingsPanel.Open();
        }
    }
}
