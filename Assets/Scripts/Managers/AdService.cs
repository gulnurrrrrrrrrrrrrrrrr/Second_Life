using UnityEngine;
using SecondLife.UI;
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#else
using UnityEngine.UI;
#endif

namespace SecondLife.Managers
{
    internal static class AdService
    {
        public static bool CanWatch => Lives.Current.count == 0 && Available;

        public static void Watch(LifePanel owner)
        {
            if (!CanWatch) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Watching = true;
            banner?.Hide();
            bool granted = false;
            rewarded.Show(_ => Dispatch(() =>
            {
                if (granted) return;
                granted = true;
                Lives.Reward();
            }));
#else
            owner.StartCoroutine(PreviewReward(owner));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const string BannerId = "ca-app-pub-3940256099942544/6300978111";
        private const string RewardId = "ca-app-pub-3940256099942544/5224354917";
        private static BannerView banner;
        private static RewardedAd rewarded;
        private static bool initialized, bannerWanted;
        private static int generation;
        private static System.Threading.SynchronizationContext main;
        public static bool Watching { get; private set; }
        public static bool Available => !Watching && rewarded != null && rewarded.CanShowAd();
        public static bool OptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        private static void Dispatch(System.Action action)
        {
            main?.Post(_ => { if (main != null) action(); }, null);
        }

        public static void Start()
        {
            main = System.Threading.SynchronizationContext.Current;
            CheckConsentUpdate();
        }

        public static void Privacy() => ConsentForm.ShowPrivacyOptionsForm(_ => Dispatch(CheckConsent));

        private static void CheckConsent()
        {
            ClearAds();
            if (ConsentInformation.CanRequestAds()) Initialize();
            else Retry(CheckConsentUpdate);
        }

        private static void CheckConsentUpdate()
        {
            ConsentInformation.Update(new ConsentRequestParameters(), error => Dispatch(() =>
            {
                if (error != null) CheckConsent();
                else ConsentForm.LoadAndShowConsentFormIfRequired(_ => Dispatch(CheckConsent));
            }));
        }

        private static void Initialize()
        {
            if (initialized) LoadAds();
            else MobileAds.Initialize(_ => Dispatch(LoadAds));
        }

        private static void LoadAds()
        {
            initialized = true;
            LoadReward();
            Banner(bannerWanted);
        }

        public static void Banner(bool visible, Transform parent = null)
        {
            bannerWanted = visible;
            if (!visible || Watching)
            {
                banner?.Hide();
                return;
            }
            if (!initialized) return;
            if (banner == null)
            {
                var view = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                banner = view;
                view.OnBannerAdLoaded += () => Dispatch(() =>
                {
                    if (banner == view && (!bannerWanted || Watching)) view.Hide();
                });
                view.OnBannerAdLoadFailed += _ => Dispatch(() => Retry(() =>
                {
                    if (banner != view) return;
                    view.Destroy();
                    banner = null;
                    Banner(bannerWanted);
                }));
                view.LoadAd(new AdRequest());
            }
            banner.Show();
        }

        private static void LoadReward()
        {
            int request = generation;
            RewardedAd.Load(RewardId, new AdRequest(), (ad, error) => Dispatch(() =>
            {
                if (request != generation)
                {
                    ad?.Destroy();
                    return;
                }
                if (error != null || ad == null)
                {
                    Retry(LoadReward);
                    return;
                }
                rewarded = ad;
                ad.OnAdFullScreenContentClosed += () => Dispatch(() => FinishReward(ad));
                ad.OnAdFullScreenContentFailed += _ => Dispatch(() => FinishReward(ad));
            }));
        }

        private static void FinishReward(RewardedAd ad)
        {
            if (rewarded != ad) return;
            rewarded = null;
            Watching = false;
            ad.Destroy();
            Banner(bannerWanted);
            LoadReward();
        }

        private static async void Retry(System.Action load)
        {
            int request = generation;
            await System.Threading.Tasks.Task.Delay(60000);
            if (request == generation && main != null) load();
        }

        private static void ClearAds()
        {
            generation++;
            banner?.Destroy();
            rewarded?.Destroy();
            banner = null;
            rewarded = null;
            initialized = false;
            Watching = false;
        }

        public static void Stop()
        {
            main = null;
            bannerWanted = false;
            ClearAds();
        }
#else
        public static void Stop()
        {
            foreach (var sprite in previews.Values)
            {
                if (sprite == null) continue;
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
            previews.Clear();
        }
        public static void Start() { }
        public static void Privacy() { }
        public static bool OptionsRequired => false;
        private static GameObject banner;
        private static GameObject overlay;
        public static bool Watching => overlay != null;
        public static bool Available => !Watching;

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> previews = new();

        private static Sprite LoadPreview(string resource)
        {
            if (previews.TryGetValue(resource, out var cached) && cached != null) return cached;
            var source = Resources.Load<TextAsset>(resource);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (source == null || !texture.LoadImage(source.bytes, true))
            {
                Object.Destroy(texture);
                Debug.LogError($"Cannot load AdMob preview {resource}");
                return null;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            previews[resource] = sprite;
            return sprite;
        }

        private static Image TestImage(Transform parent, string resource, Vector2 size)
        {
            var sprite = LoadPreview(resource);
            if (sprite == null) return null;
            var image = new GameObject(resource, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.raycastTarget = false;
            RestorationStyle.Place(image.rectTransform, Vector2.one * .5f, Vector2.zero, size);
            return image;
        }

        public static void Banner(bool visible, Transform parent = null)
        {
            if (visible && banner == null)
            {
                var size = new Vector2(896, 140);
                var image = TestImage(parent, "AdMob320x50", size);
                if (image == null) return;
                RestorationStyle.Place(image.rectTransform, new Vector2(.5f, 0), new Vector2(0, 86), size);
                SafeAreaControl.Fit(image.rectTransform);
                banner = image.gameObject;
            }
            if (banner != null) banner.SetActive(visible);
        }

        private static System.Collections.IEnumerator PreviewReward(LifePanel owner)
        {
            var canvas = owner.GetComponentInParent<Canvas>().rootCanvas;
            overlay = new GameObject("Reward preview", typeof(RectTransform), typeof(Image));
            var background = overlay.GetComponent<Image>();
            background.transform.SetParent(canvas.transform, false);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            background.color = new Color32(22, 20, 30, 246);
            var events = UnityEngine.EventSystems.EventSystem.current;
            bool navigation = events != null && events.sendNavigationEvents;
            try
            {
                if (events != null) events.sendNavigationEvents = false;
                var ad = TestImage(background.transform, "AdMob1024x768", new Vector2(1280, 960));
                if (ad == null) yield break;
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var clock = RestorationStyle.Plate(ad.transform, "Countdown", RestorationStyle.Lavender);
                RestorationStyle.Place(clock.rectTransform, Vector2.one * .5f, new Vector2(-522, 423), new Vector2(180, 84));
                var timer = RestorationStyle.Label(clock.transform, "Time left", font, 44, RestorationStyle.Ink);
                RestorationStyle.Place(timer.rectTransform, Vector2.one * .5f, Vector2.zero, new Vector2(164, 76));
                var close = RestorationStyle.Plate(ad.transform, "Close", RestorationStyle.Surface);
                close.raycastTarget = true;
                RestorationStyle.Place(close.rectTransform, Vector2.one * .5f, new Vector2(510, 423), new Vector2(216, 84));
                bool cancelled = false;
                var button = close.gameObject.AddComponent<Button>();
                button.targetGraphic = close;
                button.onClick.AddListener(() => cancelled = true);
                var label = RestorationStyle.Label(close.transform, "Label", font, 32, RestorationStyle.Ink);
                RestorationStyle.Place(label.rectTransform, Vector2.one * .5f, Vector2.zero, new Vector2(200, 75));
                Words.Apply(label, "Close");
                int shown = 0;
                for (float remaining = 30f; remaining > 0; remaining -= Time.unscaledDeltaTime)
                {
                    int seconds = Mathf.CeilToInt(remaining);
                    if (seconds != shown)
                    {
                        shown = seconds;
                        timer.text = $"00:{seconds:00}";
                    }
                    yield return null;
                    if (cancelled || InputHelper.EscapePressed()) yield break;
                }
                Lives.Reward();
            }
            finally
            {
                if (events != null) events.sendNavigationEvents = navigation;
                Object.Destroy(overlay);
            }
        }
#endif
    }
}
