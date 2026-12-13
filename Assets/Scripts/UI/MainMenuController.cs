using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    /// <summary>Play / Settings / Quit on the main menu.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsPanel settingsPanel;

        private void Awake()
        {
            ApplyLayout();
            LifePanel.Create(transform, playButton.GetComponentInChildren<Text>().font, new Vector2(0, 1), new Vector2(235, -68), true);
            settingsPanel.AddResetProgressButton();
            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(settingsPanel.Open);
            quitButton.onClick.AddListener(Quit);
            settingsPanel.gameObject.SetActive(false);
        }

        private void ApplyLayout()
        {
            var background = transform.Find("Background").GetComponent<Image>();
            var artAnchor = new Vector2(0.707f, 0.5f);
            background.GetComponent<AspectRatioFitter>().enabled = false;
            background.preserveAspect = true;
            Vector2 artSize = new Vector2(958, 780);
            if (background.sprite != null)
            {
                Vector2 source = background.sprite.rect.size;
                artSize = source * Mathf.Min(artSize.x / source.x, artSize.y / source.y);
            }
            var artPosition = Vector2.zero;
            RestorationStyle.Place(background.rectTransform, artAnchor, artPosition, artSize);
            var frame = RestorationStyle.Plate(transform, "House Illustration Frame", RestorationStyle.Surface);
            RestorationStyle.Place(frame.rectTransform, artAnchor, artPosition, artSize + new Vector2(22, 22));
            frame.transform.SetSiblingIndex(background.transform.GetSiblingIndex());

            var dim = transform.Find("Dim").GetComponent<Image>();
            RestorationStyle.PaperGrid(dim);
            dim.transform.SetAsFirstSibling();

            var menuAnchor = new Vector2(0.23f, 0.5f);
            var title = transform.Find("Title").GetComponent<Text>();
            title.text = "Second\nLife";
            title.fontSize = 136;
            title.lineSpacing = 0.9f;
            title.alignment = TextAnchor.MiddleLeft;
            title.color = RestorationStyle.Ink;
            if (title.TryGetComponent(out Shadow titleShadow)) titleShadow.enabled = false;
            RestorationStyle.Place(title.rectTransform, menuAnchor, new Vector2(0, 195), new Vector2(590, 320));

            var subtitle = transform.Find("Subtitle").GetComponent<Text>();
            if (subtitle.TryGetComponent(out Shadow subtitleShadow)) subtitleShadow.enabled = false;
            subtitle.text = "Restore the old house,\none room at a time.";
            subtitle.fontSize = 36;
            subtitle.alignment = TextAnchor.MiddleLeft;
            subtitle.color = RestorationStyle.Muted;
            transform.Find("Credits").GetComponent<Text>().color = RestorationStyle.Muted;
            RestorationStyle.Place(subtitle.rectTransform, menuAnchor, new Vector2(0, -44), new Vector2(590, 110));

            RestorationStyle.Place((RectTransform)playButton.transform, menuAnchor, new Vector2(-60, -157), new Vector2(470, 88));
            RestorationStyle.Place((RectTransform)settingsButton.transform, menuAnchor, new Vector2(-182, -255), new Vector2(226, 80));
            RestorationStyle.Place((RectTransform)quitButton.transform, menuAnchor, new Vector2(62, -255), new Vector2(226, 80));
            RestorationStyle.Button(playButton, true);
            RestorationStyle.Button(settingsButton);
            RestorationStyle.Button(quitButton);
            if (UnityEngine.Device.Application.isMobilePlatform)
            {
                RestorationStyle.Place((RectTransform)playButton.transform, menuAnchor, new Vector2(-60, -162), new Vector2(510, 116));
                RestorationStyle.Place((RectTransform)settingsButton.transform, menuAnchor, new Vector2(-192, -296), new Vector2(244, 112));
                RestorationStyle.Place((RectTransform)quitButton.transform, menuAnchor, new Vector2(72, -296), new Vector2(244, 112));
            }

            var scaler = GetComponent<CanvasScaler>();
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private void Update()
        {
            if (settingsPanel.IsOpen && InputHelper.EscapePressed())
                settingsPanel.Close();
        }

        /// <summary>Continues in the last Corridor/Room scene, or starts in the Corridor.</summary>
        private void Play()
        {
            string scene = ProgressManager.Instance != null ? ProgressManager.Instance.GetContinueScene() : SceneNames.Corridor;
            SceneLoader.Load(scene);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
