using System;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    internal sealed class HintPopup
    {
        private readonly Image overlay;
        private readonly Button trigger;
        public bool IsOpen => overlay.gameObject.activeSelf;

        public HintPopup(Transform parent, Font font, Func<string> getHint, Vector2 position)
        {
            var center = new Vector2(.5f, .5f);
            Button MakeButton(Transform holder, string caption, Vector2 anchor, Vector2 at)
            {
                var plate = RestorationStyle.Plate(holder, caption, RestorationStyle.Lavender);
                RestorationStyle.Place(plate.rectTransform, anchor, at, new Vector2(160, 76));
                plate.raycastTarget = true;
                var button = plate.gameObject.AddComponent<Button>();
                button.targetGraphic = plate;
                var label = RestorationStyle.Label(plate.transform, "Label", font, 32, RestorationStyle.Ink);
                Words.Apply(label, caption);
                RestorationStyle.Place(label.rectTransform, center, Vector2.zero, new Vector2(150, 66));
                return button;
            }
            trigger = MakeButton(parent, "Hint", Vector2.one, position);
            if (UnityEngine.Device.Application.isMobilePlatform)
                ((RectTransform)trigger.transform).sizeDelta = new Vector2(182, 104);
            SafeAreaControl.Fit((RectTransform)trigger.transform);
            overlay = new GameObject("Hint overlay", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            overlay.transform.SetParent(parent, false);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
            overlay.color = new Color32(36, 30, 45, 140);
            var card = RestorationStyle.Plate(overlay.transform, "Hint card", RestorationStyle.Surface);
            RestorationStyle.Place(card.rectTransform, center, Vector2.zero, new Vector2(760, 410));
            var heading = RestorationStyle.Label(card.transform, "Title", font, 48, RestorationStyle.Ink);
            Words.Apply(heading, "Hint");
            RestorationStyle.Place(heading.rectTransform, center, new Vector2(0, 143), new Vector2(700, 65));
            var body = RestorationStyle.Label(card.transform, "Instructions", font, 32, RestorationStyle.Ink);
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 23;
            body.resizeTextMaxSize = 32;
            RestorationStyle.Place(body.rectTransform, center, new Vector2(0, 14), new Vector2(672, 174));
            var close = MakeButton(card.transform, "Close", center, new Vector2(0, -133));
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            close.onClick.AddListener(Close);
            overlay.gameObject.SetActive(false);
            trigger.onClick.AddListener(() => {
                if (!trigger.interactable) return;
                Words.Apply(body, getHint());
                overlay.transform.SetAsLastSibling();
                overlay.gameObject.SetActive(true);
                close.Select();
            });
        }

        public void SetAvailable(bool available) => trigger.gameObject.SetActive(available);

        public void Close()
        {
            overlay.gameObject.SetActive(false);
            trigger.Select();
        }
    }
}
