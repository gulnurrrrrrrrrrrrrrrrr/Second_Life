using System.Collections;
using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class RoomSelection : MonoBehaviour
    {
        [SerializeField] private Sprite cottage;
        [SerializeField] private Sprite resident;
        private Button moveIn;
        private Font font;
        private ProgressManager progress;
        private GameObject film;
        private CanvasGroup controls;
        private static readonly Vector2 Center = new Vector2(.5f, .5f);

        private void Awake()
        {
            GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var background = transform.Find("Background").GetComponent<Image>();
            RestorationStyle.PaperGrid(background);
            var title = transform.Find("Title").GetComponent<Text>();
            title.text = "Choose a room";
            title.color = RestorationStyle.Ink;
            if (title.TryGetComponent(out Shadow titleShadow)) titleShadow.enabled = false;
            title.fontSize = 76;
            RestorationStyle.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 345), new Vector2(900, 114));

            var hint = transform.Find("Hint").GetComponent<Text>();
            hint.text = "Select a room to see what needs repairing.";
            hint.color = RestorationStyle.Muted;
            if (hint.TryGetComponent(out Shadow hintShadow)) hintShadow.enabled = false;
            RestorationStyle.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 251), new Vector2(1050, 64));

            var image = RestorationStyle.Plate(transform, "Back to Main Menu", RestorationStyle.Surface);
            RestorationStyle.Place(image.rectTransform, new Vector2(0, 1), new Vector2(176, -73), new Vector2(280, 84));
            image.raycastTarget = true;
            SafeAreaControl.Fit(image.rectTransform);
            var back = image.gameObject.AddComponent<Button>();
            back.targetGraphic = image;
            image.gameObject.AddComponent<UIClickSound>();
            var label = RestorationStyle.Label(image.transform, "Label", title.font, 34, RestorationStyle.Ink);
            label.text = "<  Main Menu";
            label.supportRichText = false;
            RestorationStyle.Place(label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256, 74));
            RestorationStyle.Button(back);
            back.onClick.AddListener(() => SceneLoader.Load(SceneNames.MainMenu));
            font = title.font;
            LifePanel.Create(transform, font, Vector2.one, new Vector2(-234, -76));
            moveIn = MakeButton(transform, "Move in", new Vector2(1, 0), new Vector2(-171, 73));
            moveIn.gameObject.SetActive(false);
            moveIn.onClick.AddListener(() =>
            {
                if (film == null && progress != null && progress.HouseRestored)
                    StartCoroutine(MoveIn());
            });
            controls = gameObject.AddComponent<CanvasGroup>();
        }

        private void Start()
        {
            progress = ProgressManager.Instance;
            if (progress != null) progress.ProgressChanged += RefreshEnding;
            RefreshEnding();
        }

        private void OnDestroy()
        {
            AdService.Banner(false);
            if (progress != null) progress.ProgressChanged -= RefreshEnding;
        }

        internal void RefreshEnding()
        {
            bool done = progress != null && progress.HouseRestored;
            moveIn.gameObject.SetActive(done);
            AdService.Banner(film == null, transform);
        }

        private Button MakeButton(Transform parent, string caption, Vector2 anchor, Vector2 at)
        {
            var plate = RestorationStyle.Plate(parent, caption, RestorationStyle.Lavender);
            RestorationStyle.Place(plate.rectTransform, anchor, at, new Vector2(277, 84));
            SafeAreaControl.Fit(plate.rectTransform);
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            plate.gameObject.AddComponent<UIClickSound>();
            var text = RestorationStyle.Label(plate.transform, "Label", font, 36, RestorationStyle.Ink);
            Words.Apply(text, caption);
            RestorationStyle.Place(text.rectTransform, Center, Vector2.zero, new Vector2(254, 76));
            RestorationStyle.Button(button, true);
            return button;
        }

        private IEnumerator MoveIn()
        {
            AdService.Banner(false);
            var stage = RestorationStyle.Plate(transform, "Moving day", RestorationStyle.Surface);
            film = stage.gameObject;
            stage.rectTransform.anchorMin = Vector2.zero;
            stage.rectTransform.anchorMax = Vector2.one;
            stage.rectTransform.offsetMin = stage.rectTransform.offsetMax = Vector2.zero;
            stage.raycastTarget = true;
            film.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            controls.interactable = false;
            var exterior = RestorationStyle.Artwork(stage.transform, "Cottage", cottage, Vector2.zero, new Vector2(1200, 1000));
            var actor = RestorationStyle.Artwork(stage.transform, "Resident", resident, Vector2.zero, new Vector2(120, 210));
            actor.rectTransform.pivot = new Vector2(.5f, 0);
            var curtain = RestorationStyle.Plate(stage.transform, "Dissolve", RestorationStyle.Surface);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            curtain.rectTransform.offsetMin = curtain.rectTransform.offsetMax = Vector2.zero;
            var exit = MakeButton(stage.transform, "Return", new Vector2(1, 0), new Vector2(-171, 73));
            exit.navigation = new Navigation { mode = Navigation.Mode.None };
            exit.onClick.AddListener(CloseFilm);
            exit.Select();

            yield return Walk(actor.rectTransform, new Vector2(-335, -495), new Vector2(-88, -286), 3.4f, .75f, curtain, true);
            yield return Fade(curtain, 0, 1);
            exterior.gameObject.SetActive(false);
            var room = progress.GetRoomData(RoomId.LivingRoom);
            const float scale = .84f;
            var interior = RestorationStyle.Artwork(stage.transform, "Restored living room", room.background, Vector2.zero, new Vector2(1920, 1080) * scale);
            foreach (var decor in room.decor)
                RestorationStyle.Artwork(interior.transform, decor.decorName, decor.sprite, decor.position * scale, decor.size * scale);
            foreach (var item in room.objects)
                RestorationStyle.Artwork(interior.transform, item.objectName, item.restoredSprite, item.position * scale, item.size * scale);
            actor.transform.SetAsLastSibling();
            curtain.transform.SetAsLastSibling();
            exit.transform.SetAsLastSibling();
            actor.rectTransform.sizeDelta = new Vector2(162, 310);
            yield return Walk(actor.rectTransform, new Vector2(-680, -340), new Vector2(-195, -240), 2.8f, 1f, curtain, false);
            var caption = RestorationStyle.Plate(stage.transform, "Homecoming", RestorationStyle.Lavender);
            RestorationStyle.Place(caption.rectTransform, new Vector2(.5f, 1), new Vector2(0, -80), new Vector2(620, 96));
            var message = RestorationStyle.Label(caption.transform, "Caption", font, 52, RestorationStyle.Ink);
            Words.Apply(message, "Welcome home!");
            RestorationStyle.Place(message.rectTransform, Center, Vector2.zero, new Vector2(600, 90));
        }

        private static IEnumerator Walk(RectTransform actor, Vector2 start, Vector2 end, float duration, float endScale, Image curtain, bool entering)
        {
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = time / duration;
                float stride = t * (entering ? 10 : 8) * Mathf.PI;
                actor.anchoredPosition = Vector2.Lerp(start, end, t) + Vector2.up * (Mathf.Abs(Mathf.Sin(stride)) * 7);
                actor.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(stride) * 2);
                actor.localScale = Vector3.one * Mathf.Lerp(1, endScale, t);
                curtain.color = Color.Lerp(RestorationStyle.Surface, Color.clear, Mathf.Clamp01(time / .55f));
                yield return null;
            }
            actor.anchoredPosition = end;
            actor.localRotation = Quaternion.identity;
            actor.localScale = Vector3.one * endScale;
        }

        private static IEnumerator Fade(Image curtain, float from, float to)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .55f)
            {
                curtain.color = Color.Lerp(Color.clear, RestorationStyle.Surface, Mathf.Lerp(from, to, t));
                yield return null;
            }
            curtain.color = RestorationStyle.Surface;
        }

        private void Update()
        {
            if (film != null && InputHelper.EscapePressed()) CloseFilm();
        }

        private void CloseFilm()
        {
            StopAllCoroutines();
            Destroy(film);
            film = null;
            RefreshEnding();
            controls.interactable = true;
            moveIn.Select();
        }
    }
}
