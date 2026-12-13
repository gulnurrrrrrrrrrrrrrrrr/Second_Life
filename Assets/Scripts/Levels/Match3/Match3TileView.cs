using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecondLife.Levels.Match3
{
    /// <summary>The visual for one Tile (Assets/Prefabs/Match3/Tile.prefab). Forwards clicks/drags to the board.</summary>
    public class Match3TileView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image specialOverlay;

        public Tile Tile { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        private Match3BoardView board;

        public void Init(Match3BoardView owner, Tile tile, float size)
        {
            board = owner;
            Tile = tile;
            Rect.sizeDelta = new Vector2(size, size);
            gameObject.name = $"Tile_{tile.Id}_{tile.Type}";
            Refresh(owner.TileSet);
        }

        public void Refresh(Match3TileSet set)
        {
            icon.sprite = set.GetTileSprite(Tile.Type);
            Sprite special = set.GetSpecialSprite(Tile.Special);
            specialOverlay.sprite = special;
            specialOverlay.gameObject.SetActive(special != null);
        }

        public void OnPointerDown(PointerEventData e) => board.OnTilePointerDown(this, e);
        public void OnDrag(PointerEventData e) => board.OnTileDrag(this, e);
        public void OnPointerUp(PointerEventData e) => board.OnTilePointerUp(this, e);
    }
}
