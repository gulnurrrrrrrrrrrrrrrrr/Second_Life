using SecondLife.Managers;
using SecondLife.Rooms;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    /// <summary>
    /// A corridor door (Assets/Prefabs/Corridor/Door.prefab). Opens its room and shows "completed/total".
    /// Uses the room's art to preview the space on the selection card.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class DoorButton : MonoBehaviour
    {
        [SerializeField] private RoomData room;
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text progressLabel;

        private RectTransform progressFill;
        private Image[] previewObjects;

        private void Awake()
        {
            var button = GetComponent<Button>();
            button.onClick.AddListener(Open);
            if (room == null) return;

            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -57);
            rect.sizeDelta = new Vector2(426, 437);
            var background = (Image)button.targetGraphic;
            Sprite door = background.sprite;
            background.preserveAspect = false;
            RestorationStyle.Button(button);

            const float previewScale = 0.2f;
            Vector2 previewCenter = new Vector2(0, 84);
            var preview = RestorationStyle.Artwork(transform, "Room Preview", room.background ?? door,
                previewCenter, new Vector2(384, 216));
            preview.transform.SetAsFirstSibling();
            foreach (RoomDecorData decor in room.decor)
                RestorationStyle.Artwork(preview.transform, decor.decorName, decor.sprite,
                    decor.position * previewScale, decor.size * previewScale);

            previewObjects = new Image[room.objects.Count];
            for (int i = 0; i < room.objects.Count; i++)
            {
                RoomObjectData item = room.objects[i];
                previewObjects[i] = RestorationStyle.Artwork(preview.transform, item.objectName, item.brokenSprite,
                    item.position * previewScale, item.size * previewScale);
            }

            Color accent = RestorationStyle.RoomAccent(room.roomId);
            var stripe = RestorationStyle.Plate(transform, "Room Accent", accent);
            RestorationStyle.Place(stripe.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -33), new Vector2(384, 8));
            if (nameLabel != null)
            {
                nameLabel.alignment = TextAnchor.MiddleCenter;
                nameLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                nameLabel.color = RestorationStyle.Ink;
                if (nameLabel.TryGetComponent(out Shadow nameShadow)) nameShadow.enabled = false;
                RestorationStyle.Place(nameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -79), new Vector2(378, 66));
            }

            if (progressLabel != null && progressLabel.transform.parent.TryGetComponent(out Image badge))
            {
                RestorationStyle.Panel(badge, accent);
                RestorationStyle.Place(badge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -155), new Vector2(384, 80));
                progressLabel.rectTransform.anchoredPosition = new Vector2(0, 11);
                progressLabel.fontSize = 38;
                progressFill = RestorationStyle.ProgressBar(badge.transform, new Vector2(0.5f, 0), new Vector2(0, 17), 330);
            }
        }

        private void Start()
        {
            if (room == null)
                Debug.LogWarning($"[DoorButton] '{name}' has no RoomData assigned.", this);
            Refresh();
            Words.Changed += Refresh;
            if (ProgressManager.Instance != null) ProgressManager.Instance.ProgressChanged += Refresh;
        }

        private void OnDestroy()
        {
            Words.Changed -= Refresh;
            if (ProgressManager.Instance != null) ProgressManager.Instance.ProgressChanged -= Refresh;
        }

        public void Refresh()
        {
            if (room == null) return;
            if (nameLabel != null) Words.Apply(nameLabel, room.displayName);

            ProgressManager progress = ProgressManager.Instance;
            if (progress == null) return;

            for (int i = 0; i < previewObjects.Length; i++)
            {
                RoomObjectData item = room.objects[i];
                previewObjects[i].sprite = progress.IsCompleted(room.roomId, i) ? item.restoredSprite : item.brokenSprite;
            }

            if (progressLabel != null)
            {
                RoomProgress p = progress.GetRoomProgress(room.roomId);
                Words.Apply(progressLabel, p.IsComplete ? "Restored" : $"{Words.Get("Restored")} {p}");
                progressLabel.color = p.IsComplete ? RestorationStyle.SuccessText : RestorationStyle.Ink;
                if (progressFill != null) RestorationStyle.SetProgress(progressFill, p.Completed, p.Total);
            }
        }

        private void Open()
        {
            if (room != null) SceneLoader.Load(room.sceneName);
        }
    }
}
