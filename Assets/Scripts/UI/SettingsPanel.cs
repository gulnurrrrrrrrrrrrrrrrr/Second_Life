using System;
using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    /// <summary>
    /// Music/SFX volume sliders (Assets/Prefabs/UI/SettingsPanel.prefab).
    /// Sliders write straight to AudioManager, which updates the AudioMixer and PlayerPrefs.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button backButton;

        /// <summary>Raised when the panel closes (PauseMenu uses it to show itself again).</summary>
        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;
        private GameObject policy;
        private Text policyBody;
        private Button language;
        private Button privacyOptions;
        private Transform window;

        private void Awake()
        {
            window = backButton.transform.parent;
            ((RectTransform)window).sizeDelta = new Vector2(960, 866);
            foreach (string child in new[] { "Title", "MusicLabel", "MusicSlider", "SFXLabel", "SFXSlider" })
                ((RectTransform)window.Find(child)).anchoredPosition += Vector2.up * 108;
            var reset = window.Find("Reset Progress");
            if (reset != null) ((RectTransform)reset).anchoredPosition = new Vector2(-176, -338);
            ((RectTransform)backButton.transform).anchoredPosition = new Vector2(reset != null ? 185 : 0, -338);
            language = Option("Language", -186, -94, 310);
            language.onClick.AddListener(() =>
            {
                Words.SetLanguage((Words.Language + 1) % 3);
                RefreshLanguage();
            });
            Option("Privacy Policy", 166, -94, 374).onClick.AddListener(() => policy.SetActive(true));
            privacyOptions = Option("Ad privacy", 0, -204, 462);
            privacyOptions.onClick.AddListener(AdService.Privacy);
            var card = RestorationStyle.Plate(transform, "Privacy", RestorationStyle.Surface);
            policy = card.gameObject;
            card.raycastTarget = true;
            RestorationStyle.Place(card.rectTransform, Vector2.one * .5f, Vector2.zero, new Vector2(1050, 905));
            policyBody = RestorationStyle.Label(card.transform, "Policy", backButton.GetComponentInChildren<Text>().font, 35, RestorationStyle.Ink);
            policyBody.alignment = TextAnchor.MiddleLeft;
            RestorationStyle.Place(policyBody.rectTransform, Vector2.one * .5f, new Vector2(0, 60), new Vector2(944, 710));
            var dismiss = Option("Close", 0, -356, 330);
            dismiss.transform.SetParent(card.transform, false);
            dismiss.onClick.AddListener(() => policy.SetActive(false));
            policy.SetActive(false);
            RestorationStyle.Dialog(backButton.transform.parent);
            RestorationStyle.Button(backButton, true);
            musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
            sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetSfxVolume(v));
            backButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            privacyOptions.gameObject.SetActive(AdService.OptionsRequired);
            RefreshLanguage();
            if (AudioManager.Instance == null) return;
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }

        public void Open()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        private Button Option(string caption, float x, float y, float width)
        {
            var button = Instantiate(backButton, window);
            button.name = caption;
            button.onClick = new Button.ButtonClickedEvent();
            RestorationStyle.Place((RectTransform)button.transform, Vector2.one * .5f, new Vector2(x, y), new Vector2(width, 90));
            Words.Apply(button.GetComponentInChildren<Text>(), caption);
            RestorationStyle.Button(button);
            return button;
        }

        private void RefreshLanguage()
        {
            Words.Apply(language.GetComponentInChildren<Text>(), Words.Pick("Language · EN", "Язык · RU", "Тіл · KZ"));
            Words.Apply(policyBody, Words.Get("Privacy Policy") + "  ·  Second Life\n\n" + Words.Pick(
                "Progress, language, sound, lives and reward times are stored on this device. Reset Progress clears room progress. Clearing app data removes local settings and saves.\n\nOn Android, Google AdMob may process IP address, device and advertising IDs, interactions and diagnostics for ad delivery, measurement and fraud prevention. Rewarded ads are optional. Where available, change consent under Ad privacy.\n\nGoogle Privacy Policy: policies.google.com/privacy",
                "Прогресс, язык, звук, жизни и время наград хранятся на устройстве. Сброс прогресса очищает результаты комнат. Очистка данных приложения удаляет настройки и сохранения.\n\nНа Android Google AdMob может обрабатывать IP-адрес, идентификаторы устройства и рекламы, действия и диагностику для показа рекламы, измерений и защиты от мошенничества. Просмотр рекламы за награду добровольный. Изменить согласие можно в настройках рекламы, если они доступны.\n\nПолитика Google: policies.google.com/privacy",
                "Ойын нәтижесі, тіл, дыбыс, жан саны мен сыйлық уақыты құрылғыда сақталады. Нәтижені өшіру бөлмелердегі жетістіктерді жояды. Қолданба деректерін тазарту баптаулар мен сақталған ойынды өшіреді.\n\nAndroid жүйесінде Google AdMob жарнама көрсету, өлшеу және алаяқтықтың алдын алу үшін IP мекенжайын, құрылғы мен жарнама идентификаторларын, әрекеттер мен диагностика деректерін өңдеуі мүмкін. Жарнаманы көру ерікті. Қолжетімді болса, келісімді жарнама баптауларынан өзгертіңіз.\n\nGoogle саясаты: policies.google.com/privacy"));
        }

        internal void AddResetProgressButton()
        {
            var reset = Instantiate(backButton, backButton.transform.parent);
            reset.name = "Reset Progress";
            var center = new Vector2(.5f, .5f);
            RestorationStyle.Place((RectTransform)reset.transform, center, new Vector2(-176, -338), new Vector2(350, 94));
            RestorationStyle.Place((RectTransform)backButton.transform, center, new Vector2(185, -338), new Vector2(304, 94));
            var label = reset.GetComponentInChildren<Text>(true);
            label.text = "Reset Progress";
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = 38;
            RestorationStyle.Button(reset);
            reset.onClick = new Button.ButtonClickedEvent();
            reset.onClick.AddListener(() =>
            {
                if (ProgressManager.Instance == null) return;
                ProgressManager.Instance.ResetProgress();
                Close();
            });
        }

        public void Close()
        {
            if (policy.activeSelf) { policy.SetActive(false); return; }
            AudioManager.Instance?.SaveSettings();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
