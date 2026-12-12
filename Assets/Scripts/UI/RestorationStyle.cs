using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    internal static class RestorationStyle
    {
        public static readonly Color Ink = new Color32(46, 41, 46, 255);
        public static readonly Color Surface = new Color32(255, 251, 244, 255);
        public static readonly Color Muted = new Color32(93, 89, 105, 255);
        public static readonly Color Lavender = new Color32(222, 211, 242, 255);
        public static readonly Color Sage = new Color32(193, 211, 183, 255);
        public static readonly Color SuccessText = new Color32(62, 91, 51, 255);
        public static readonly Color WarningText = new Color32(143, 78, 36, 255);

        private static Sprite panelSprite;
        private static Sprite gridSprite;

        public static void Panel(Image image, Color color)
        {
            image.sprite = GetPanelSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static void Button(Button button, bool primary = false)
        {
            if (button.targetGraphic is not Image image) return;

            Panel(image, primary ? Lavender : Surface);
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color32(242, 236, 250, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(211, 208, 231, 255);
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) label.color = Ink;
        }

        public static void Dialog(Transform panel)
        {
            if (panel.TryGetComponent(out Image image))
                Panel(image, Surface);
            foreach (Text label in panel.GetComponentsInChildren<Text>(true))
            {
                if (label.GetComponentInParent<Button>(true) == null)
                    label.color = Ink;
            }
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static Image Plate(Transform parent, string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            Panel(image, color);
            return image;
        }

        public static Text Label(Transform parent, string name, Font font, int size, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        public static Image Artwork(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return image;
        }

        public static Color RoomAccent(RoomId room) => room switch
        {
            RoomId.Kitchen => Sage,
            RoomId.Bathroom => new Color32(199, 225, 229, 255),
            RoomId.Bedroom => new Color32(223, 213, 241, 255),
            _ => new Color32(211, 220, 243, 255)
        };

        public static void PaperGrid(Image image)
        {
            if (gridSprite == null)
            {
                const int size = 32;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "Paper Grid Texture",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Repeat
                };
                var pixels = new Color32[size * size];
                Color32 paper = new Color32(251, 247, 242, 255);
                Color32 line = new Color32(229, 226, 234, 255);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = x < 2 || y < 2 ? line : paper;

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                gridSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 80, 0, SpriteMeshType.FullRect);
            }

            image.sprite = gridSprite;
            image.type = Image.Type.Tiled;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        public static RectTransform ProgressBar(Transform parent, Vector2 anchor, Vector2 position, float width)
        {
            Image track = Plate(parent, "Progress Track", new Color32(230, 226, 232, 255));
            Place(track.rectTransform, anchor, position, new Vector2(width, 14));
            Image fill = Plate(track.transform, "Progress Fill", Sage);
            SetProgress(fill.rectTransform, 0, 0);
            return fill.rectTransform;
        }

        public static void SetProgress(RectTransform fill, int completed, int total)
        {
            fill.gameObject.SetActive(completed > 0 && total > 0);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01((float)completed / total) : 0, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        private static Sprite GetPanelSprite()
        {
            if (panelSprite != null) return panelSprite;

            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Restoration Panel Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                if (dx + dy < 3) continue;
                byte shade = (byte)(dx < 3 || dy < 3 || dx + dy < 6 ? 48 : 255);
                pixels[y * size + x] = new Color32(shade, shade, shade, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            panelSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
            panelSprite.name = "Restoration Panel";
            return panelSprite;
        }
    }
}
