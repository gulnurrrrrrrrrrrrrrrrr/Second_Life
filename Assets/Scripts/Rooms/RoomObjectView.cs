using SecondLife.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecondLife.Rooms
{
    /// <summary>
    /// The clickable object in a room (Assets/Prefabs/Rooms/RoomObject.prefab).
    /// Shows the broken or restored sprite from RoomObjectData, plus a padlock when locked.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class RoomObjectView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public enum State { Locked, Unlocked, Completed }

        [SerializeField] private Image image;
        [SerializeField] private Button button;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private Text nameLabel;

        [Header("Look")]
        [SerializeField] private Color lockedTint = new Color(0.83f, 0.85f, 0.80f, 1f);
        [SerializeField] private float hoverScale = 1.06f;

        private RoomObjectData data;
        private State state;
        private RoomController owner;
        private int index;
        private Image repairMarker;

        public void Setup(RoomController owner, int index, RoomObjectData objectData)
        {
            this.owner = owner;
            this.index = index;
            data = objectData;
            gameObject.name = $"Object_{index}_{objectData.objectName}";

            var rt = (RectTransform)transform;
            rt.anchoredPosition = objectData.position;
            rt.sizeDelta = objectData.size;

            if (nameLabel != null)
            {
                nameLabel.gameObject.SetActive(false);
                repairMarker = RestorationStyle.Plate(transform, "Repair Available", RestorationStyle.Lavender);
                repairMarker.raycastTarget = true;
                RestorationStyle.Place(repairMarker.rectTransform, new Vector2(0.66f, 0.85f), Vector2.zero, new Vector2(46, 48));
                var mark = RestorationStyle.Label(repairMarker.transform, "Marker", nameLabel.font, 34, RestorationStyle.Ink);
                mark.text = "!";
                RestorationStyle.Place(mark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(46, 46));
                repairMarker.gameObject.SetActive(false);
            }
            if (lockOverlay != null && lockOverlay.TryGetComponent(out Image lockImage))
                lockImage.raycastTarget = true;
            if (image is RoomObjectImage objectImage)
            {
                objectImage.RepairMarker = repairMarker != null ? repairMarker.rectTransform : null;
                objectImage.LockMarker = lockOverlay != null ? lockOverlay.transform as RectTransform : null;
            }
            button.onClick.AddListener(() => owner.OnObjectClicked(index));
        }

        public void SetState(State newState)
        {
            state = newState;
            image.alphaHitTestMinimumThreshold = 0;
            image.sprite = state == State.Completed ? data.restoredSprite : data.brokenSprite;
            if (image.sprite != null && image.sprite.texture.isReadable && !image.sprite.packed)
                image.alphaHitTestMinimumThreshold = 0.2f;
            image.color = state == State.Locked ? lockedTint : Color.white;
            button.interactable = state != State.Locked;
            if (lockOverlay != null) lockOverlay.SetActive(state == State.Locked);
            if (repairMarker != null) repairMarker.gameObject.SetActive(state == State.Unlocked);
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (state != State.Locked) transform.localScale = Vector3.one * hoverScale;
            owner?.SetHoveredObject(index);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
            owner?.ClearHoveredObject(index);
        }

        public void OnSelect(BaseEventData eventData) => owner?.SetFocusedObject(index);
        public void OnDeselect(BaseEventData eventData) => owner?.ClearFocusedObject(index);
    }
}
