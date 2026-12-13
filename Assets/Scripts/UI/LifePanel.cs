using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    internal sealed class LifePanel : MonoBehaviour
    {
        private static Sprite fullHeart, emptyHeart;
        private readonly Image[] hearts = new Image[LifeClock.Maximum];
        private Text refill;
        private Text reward;
        private Button watch;
        private float nextUpdate;
        private int language = -1;

        private static Sprite MakeHeart(bool full)
        {
            string[] rows = {
                "..###...###..",
                ".#rrr#.#rrr#.",
                "#srrrr#rrwwr#",
                "#ssrrrrrrrwr#",
                "#ssrrrrrrrrr#",
                ".#ssrrrrrrr#.",
                "..#ssrrrrr#..",
                "...#ssrrr#...",
                "....#ssr#....",
                ".....#s#.....",
                "......#......"
            };
            int width = rows[0].Length;
            var texture = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < width; x++)
            {
                Color32 pixel = rows[y][x] switch
                {
                    '#' => full ? RestorationStyle.Ink : RestorationStyle.Muted,
                    's' => full ? new Color32(165, 32, 36, 255) : new Color32(205, 198, 214, 255),
                    'r' => full ? new Color32(238, 33, 42, 255) : new Color32(236, 232, 240, 255),
                    'w' => Color.white,
                    _ => Color.clear
                };
                texture.SetPixel(x, rows.Length - 1 - y, pixel);
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, rows.Length), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

        public static void Create(Transform parent, Font font, Vector2 anchor, Vector2 position, bool horizontal = false)
        {
            var panel = RestorationStyle.Plate(parent, "Lives", RestorationStyle.Surface);
            RestorationStyle.Place(panel.rectTransform, anchor, position, new Vector2(388, 92));
            SafeAreaControl.Fit(panel.rectTransform);
            var view = panel.gameObject.AddComponent<LifePanel>();
            if (fullHeart == null) fullHeart = MakeHeart(true);
            if (emptyHeart == null) emptyHeart = MakeHeart(false);
            for (int i = 0; i < view.hearts.Length; i++)
            {
                var heart = new GameObject("Heart", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                heart.transform.SetParent(panel.transform, false);
                heart.raycastTarget = false;
                view.hearts[i] = heart;
            }
            view.refill = RestorationStyle.Label(panel.transform, "Refill", font, 31, RestorationStyle.Ink);
            RestorationStyle.Place(view.refill.rectTransform, Vector2.one * .5f, new Vector2(124, 0), new Vector2(116, 70));
            view.refill.resizeTextForBestFit = true;
            view.refill.resizeTextMaxSize = 31;
            var button = RestorationStyle.Plate(panel.transform, "Video", RestorationStyle.Lavender);
            var offset = horizontal ? new Vector2(405, 0) : new Vector2(0, -100);
            RestorationStyle.Place(button.rectTransform, Vector2.one * .5f, offset, new Vector2(388, 92));
            button.raycastTarget = true;
            view.watch = button.gameObject.AddComponent<Button>();
            view.watch.targetGraphic = button;
            RestorationStyle.Button(view.watch, true);
            button.gameObject.AddComponent<UIClickSound>();
            var center = Vector2.one * .5f;
            var play = RestorationStyle.Plate(button.transform, "Play", new Color32(255, 226, 158, 255));
            RestorationStyle.Place(play.rectTransform, center, new Vector2(-146, 0), new Vector2(62, 60));
            for (int i = 0; i < 5; i++)
            {
                var pixel = new GameObject("Play stripe", typeof(Image)).GetComponent<Image>();
                pixel.transform.SetParent(play.transform, false);
                pixel.color = RestorationStyle.Ink;
                pixel.raycastTarget = false;
                RestorationStyle.Place(pixel.rectTransform, center, new Vector2(i * 6 - 9, 0), new Vector2(6, 36 - 7 * i));
            }
            view.watch.onClick.AddListener(() => AdService.Watch(view));
            view.reward = RestorationStyle.Label(button.transform, "Reward", font, 31, RestorationStyle.Ink);
            RestorationStyle.Place(view.reward.rectTransform, center, new Vector2(-27, 0), new Vector2(162, 68));
            var bonus = RestorationStyle.Plate(button.transform, "Bonus", RestorationStyle.Surface);
            RestorationStyle.Place(bonus.rectTransform, center, new Vector2(120, 0), new Vector2(118, 60));
            var amount = RestorationStyle.Label(bonus.transform, "Amount", font, 31, RestorationStyle.Ink);
            RestorationStyle.Place(amount.rectTransform, center, new Vector2(-23, 0), new Vector2(54, 52));
            amount.text = "+1";
            RestorationStyle.Artwork(bonus.transform, "Heart", fullHeart, new Vector2(28, 0), new Vector2(39, 33));
            view.Refresh();
        }

        private void OnEnable() => nextUpdate = 0;

        private void Update()
        {
            if (Time.unscaledTime < nextUpdate && language == Words.Language) return;
            Refresh();
        }

        private void Refresh()
        {
            nextUpdate = Time.unscaledTime + .5f;
            language = Words.Language;
            var state = Lives.Current;
            bool recovering = state.count < LifeClock.Maximum;
            var size = recovering ? new Vector2(39, 33) : new Vector2(52, 44);
            float center = recovering ? -60 : 0;
            float spacing = recovering ? 49 : 66;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].sprite = i < state.count ? fullHeart : emptyHeart;
                float x = center + (i - (hearts.Length - 1) * .5f) * spacing;
                RestorationStyle.Place(hearts[i].rectTransform, Vector2.one * .5f, new Vector2(x, 0), size);
            }
            long seconds = System.Math.Max(0, state.nextLife - Lives.Now);
            refill.text = recovering ? $"{seconds / 60:00}:{seconds % 60:00}" : "";
            bool offer = AdService.CanWatch;
            watch.gameObject.SetActive(offer);
            if (offer) Words.Apply(reward, "Watch ad");
        }
    }
}
