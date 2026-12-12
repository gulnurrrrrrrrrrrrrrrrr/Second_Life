using System.Collections.Generic;
using SecondLife.Levels;
using SecondLife.Managers;
using SecondLife.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecondLife.Rooms
{
    /// <summary>
    /// Drives one room scene. Reads its RoomData asset, spawns a RoomObjectView per object,
    /// keeps each one's look in sync with ProgressManager and starts levels when clicked.
    /// The same component (inside Assets/Prefabs/Rooms/Room.prefab) is used in every room scene.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private RoomData roomData;

        [Header("Scene references")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private RectTransform decorContainer;
        [SerializeField] private RectTransform objectContainer;
        [SerializeField] private RoomObjectView objectPrefab;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text progressLabel;
        [SerializeField] private Button backButton;

        private readonly List<RoomObjectView> views = new List<RoomObjectView>();
        private RectTransform progressFill;
        private Text hintLabel;
        private HintPopup hints;
        private int hoveredObject = -1;
        private int focusedObject = -1;

        public RoomData Data => roomData;

        private void Awake()
        {
            GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (backgroundImage != null)
            {
                var backdrop = RestorationStyle.Plate(backgroundImage.transform.parent, "Room Paper Backdrop", RestorationStyle.Surface);
                backdrop.transform.SetSiblingIndex(backgroundImage.transform.GetSiblingIndex());
                backdrop.rectTransform.anchorMin = Vector2.zero;
                backdrop.rectTransform.anchorMax = Vector2.one;
                backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
                RestorationStyle.PaperGrid(backdrop);
                float stageScale = UnityEngine.Device.Application.isMobilePlatform ? .96f : .875f;
                RestorationStyle.Place(backgroundImage.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(1920, 1080) * stageScale);
                decorContainer.localScale = Vector3.one * stageScale;
                objectContainer.localScale = Vector3.one * stageScale;
            }
            if (backButton != null)
            {
                RestorationStyle.Button(backButton);
                RestorationStyle.Place((RectTransform)backButton.transform, new Vector2(0, 1),
                    new Vector2(222, -75), new Vector2(384, 94));
                backButton.GetComponentInChildren<Text>().fontSize = 34;
                SafeAreaControl.Fit((RectTransform)backButton.transform);
                backButton.onClick.AddListener(() => SceneLoader.Load(SceneNames.Corridor));
            }

            if (titleLabel != null)
            {
                Color titleColor = roomData != null ? RestorationStyle.RoomAccent(roomData.roomId) : RestorationStyle.Surface;
                var plate = RestorationStyle.Plate(titleLabel.transform.parent, "Room Title Plate", titleColor);
                RestorationStyle.Place(plate.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -75), new Vector2(510, 96));
                plate.transform.SetSiblingIndex(titleLabel.transform.GetSiblingIndex());
                titleLabel.fontSize = 58;
                titleLabel.color = RestorationStyle.Ink;
                if (titleLabel.TryGetComponent(out Shadow titleShadow)) titleShadow.enabled = false;

                hintLabel = titleLabel.transform.parent.Find("Hint")?.GetComponent<Text>();
                if (hintLabel != null)
                {
                    hintLabel.gameObject.SetActive(false);
                    hints = new HintPopup(transform, titleLabel.font, () => hintLabel.text, new Vector2(-117, -186));
                }
            }

            if (progressLabel != null)
            {
                var plate = RestorationStyle.Plate(progressLabel.transform.parent, "Room Progress Plate", RestorationStyle.Surface);
                RestorationStyle.Place(plate.rectTransform, Vector2.one, new Vector2(-194, -75), new Vector2(310, 104));
                plate.transform.SetSiblingIndex(progressLabel.transform.GetSiblingIndex());
                SafeAreaControl.Fit(plate.rectTransform);
                var labelRect = progressLabel.rectTransform;
                labelRect.SetParent(plate.transform, false);
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                RestorationStyle.Place(labelRect, new Vector2(0.5f, 0.5f), new Vector2(0, 13), new Vector2(284, 54));
                progressLabel.alignment = TextAnchor.MiddleCenter;
                progressLabel.fontSize = 32;
                if (progressLabel.TryGetComponent(out Shadow progressShadow)) progressShadow.enabled = false;
                progressFill = RestorationStyle.ProgressBar(plate.transform, new Vector2(0.5f, 0), new Vector2(0, 21), 252);
            }
        }

        private void Update()
        {
            if (hints != null && hints.IsOpen && InputHelper.EscapePressed()) hints.Close();
        }

        private void Start()
        {
            if (roomData == null)
            {
                Debug.LogError($"[RoomController] No RoomData assigned in scene '{gameObject.scene.name}'.", this);
                return;
            }

            BuildRoom();
            Refresh();
            Words.Changed += Refresh;

            if (ProgressManager.Instance != null)
                ProgressManager.Instance.ProgressChanged += Refresh;
        }

        private void OnDestroy()
        {
            Words.Changed -= Refresh;
            if (ProgressManager.Instance != null)
                ProgressManager.Instance.ProgressChanged -= Refresh;
        }

        private void BuildRoom()
        {
            if (backgroundImage != null && roomData.background != null)
                backgroundImage.sprite = roomData.background;
            if (titleLabel != null)
                Words.Apply(titleLabel, roomData.displayName);

            // Decoration: plain images, drawn behind the objects.
            foreach (RoomDecorData decor in roomData.decor)
                RestorationStyle.Artwork(decorContainer, $"Decor_{decor.decorName}", decor.sprite, decor.position, decor.size);

            // Repairable objects.
            for (int i = 0; i < roomData.objects.Count; i++)
            {
                RoomObjectView view = Instantiate(objectPrefab, objectContainer);
                view.Setup(this, i, roomData.objects[i]);
                views.Add(view);
            }
        }

        /// <summary>Re-reads progress and updates every object's sprite/lock state.</summary>
        public void Refresh()
        {
            ProgressManager pm = ProgressManager.Instance;
            if (pm == null || roomData == null) return;

            for (int i = 0; i < views.Count; i++)
            {
                RoomObjectView.State state =
                    pm.IsCompleted(roomData.roomId, i) ? RoomObjectView.State.Completed :
                    pm.IsUnlocked(roomData.roomId, i) ? RoomObjectView.State.Unlocked :
                    RoomObjectView.State.Locked;
                views[i].SetState(state);
            }

            if (progressLabel != null)
            {
                RoomProgress p = pm.GetRoomProgress(roomData.roomId);
                Words.Apply(progressLabel, $"{Words.Get("Restored")} {p}");
                progressLabel.color = p.IsComplete ? RestorationStyle.SuccessText : RestorationStyle.Ink;
                RestorationStyle.SetProgress(progressFill, p.Completed, p.Total);
            }
            RefreshHint();
        }

        internal void SetHoveredObject(int index)
        {
            hoveredObject = index;
            RefreshHint();
        }

        internal void ClearHoveredObject(int index)
        {
            if (hoveredObject == index) SetHoveredObject(-1);
        }

        internal void SetFocusedObject(int index)
        {
            focusedObject = index;
            RefreshHint();
        }

        internal void ClearFocusedObject(int index)
        {
            if (focusedObject == index) SetFocusedObject(-1);
        }

        private void RefreshHint()
        {
            ProgressManager progress = ProgressManager.Instance;
            if (hintLabel == null || roomData == null || progress == null) return;

            int index = hoveredObject >= 0 ? hoveredObject : focusedObject;
            if (index < 0)
            {
                for (int i = 0; i < roomData.objects.Count; i++)
                {
                    if (!progress.IsUnlocked(roomData.roomId, i) || progress.IsCompleted(roomData.roomId, i)) continue;
                    index = i;
                    break;
                }
                hintLabel.text = index < 0
                    ? Words.Get("Room restored! Select an item to replay its puzzle.")
                    : string.Format(Words.Get("Repair {0}"), Words.Get(roomData.objects[index].objectName));
                hintLabel.color = index < 0 ? RestorationStyle.SuccessText : RestorationStyle.Ink;
                return;
            }

            string itemName = roomData.objects[index].objectName;
            bool completed = progress.IsCompleted(roomData.roomId, index);
            bool unlocked = progress.IsUnlocked(roomData.roomId, index);
            hintLabel.text = string.Format(Words.Get(completed ? "Replay {0}" : unlocked ? "Repair {0}" : "Repair {0} first"),
                Words.Get(unlocked ? itemName : roomData.objects[index - 1].objectName));
            hintLabel.color = completed ? RestorationStyle.SuccessText : unlocked ? RestorationStyle.Ink : RestorationStyle.Muted;
        }

        /// <summary>Called by a RoomObjectView. Starts that object's level if it is playable.</summary>
        public void OnObjectClicked(int index)
        {
            ProgressManager pm = ProgressManager.Instance;
            if (pm == null || !pm.IsUnlocked(roomData.roomId, index))
                return;

            RoomObjectData obj = roomData.objects[index];
            LevelContext.Set(roomData.roomId, index, obj, SceneManager.GetActiveScene().name);

            string levelScene = obj.levelSceneName;
            if (!SceneLoader.CanLoad(levelScene))
            {
                if (!string.IsNullOrEmpty(levelScene) && levelScene != SceneNames.DefaultLevel)
                    Debug.LogWarning($"[RoomController] Level scene '{levelScene}' is not in the build; using the default match-3 level scene.");
                levelScene = SceneNames.DefaultLevel;
            }
            SceneLoader.Load(levelScene);
        }
    }
}

