using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecondLife.Levels.Match3
{
    /// <summary>
    /// Draws a Match3Board with UI Images, handles tap-tap and drag swaps, and animates the steps the board
    /// reports (clear → fall/spawn → cascade → shuffle). Knows nothing about goals or moves; it raises events.
    /// </summary>
    public class Match3BoardView : MonoBehaviour
    {
        [Tooltip("Largest area the board may use. The board is centered in it with square cells.")]
        [SerializeField] private RectTransform boardArea;
        [Tooltip("Frame behind the board, resized to fit it.")]
        [SerializeField] private RectTransform frame;
        [SerializeField] private RectTransform cellLayer;
        [Tooltip("Has a RectMask2D so new tiles entering from above are hidden until they reach the board.")]
        [SerializeField] private RectTransform tileMask;
        [SerializeField] private Match3TileView tilePrefab;
        [SerializeField] private float framePadding = 24f;

        [Header("Timing (seconds)")]
        [SerializeField] private float swapTime = 0.14f;
        [SerializeField] private float clearTime = 0.16f;
        [SerializeField] private float fallTimePerCell = 0.06f;
        [SerializeField] private float shuffleTime = 0.35f;

        /// <summary>A swap was accepted (the level should spend a move).</summary>
        public event Action SwapAccepted;
        /// <summary>Tiles were removed from the board (count them toward goals).</summary>
        public event Action<ClearStep> TilesCleared;
        /// <summary>A move and all its cascades finished animating.</summary>
        public event Action MoveResolved;

        public Match3TileSet TileSet { get; private set; }
        public Match3Board Board { get; private set; }
        public bool Busy { get; private set; }
        public bool InputEnabled { get; set; } = true;

        private readonly Dictionary<int, Match3TileView> views = new Dictionary<int, Match3TileView>();
        private float cell;
        private Image selection;
        private Match3TileView pressed;
        private int pointerId;
        private Vector2Int? selected;
        private bool dragConsumed;

        // ------------------------------------------------------------------ build

        public void Build(Match3Board board, Match3TileSet set)
        {
            StopAllCoroutines();
            Busy = false;
            Board = board;
            TileSet = set;
            selected = null;
            views.Clear();
            foreach (Transform c in cellLayer) Destroy(c.gameObject);
            foreach (Transform c in tileMask) Destroy(c.gameObject);

            Vector2 area = boardArea.rect.size;
            cell = Mathf.Floor(Mathf.Min(area.x / board.Width, area.y / board.Height));
            var size = new Vector2(cell * board.Width, cell * board.Height);
            cellLayer.sizeDelta = size;
            tileMask.sizeDelta = size;
            if (frame != null) frame.sizeDelta = size + Vector2.one * framePadding * 2f;

            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    var p = new Vector2Int(x, y);
                    if (board.IsBlocked(p)) continue; // blocked cells are simply left empty
                    var go = new GameObject($"Cell_{x}_{y}", typeof(RectTransform), typeof(Image));
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(cellLayer, false);
                    rt.sizeDelta = new Vector2(cell, cell);
                    rt.anchoredPosition = CellPos(p);
                    var img = go.GetComponent<Image>();
                    img.sprite = (x + y) % 2 == 0 ? set.Cell_Dark : set.Cell_Light;
                    img.raycastTarget = false;
                }

            var sel = new GameObject("Selection", typeof(RectTransform), typeof(Image));
            ((RectTransform)sel.transform).SetParent(cellLayer, false);
            ((RectTransform)sel.transform).sizeDelta = new Vector2(cell, cell) * 1.08f;
            selection = sel.GetComponent<Image>();
            selection.sprite = set.Tile_Selected;
            selection.raycastTarget = false;
            sel.SetActive(false);

            foreach (var (tile, pos) in board.AllTiles())
                CreateView(tile, CellPos(pos));
        }

        private Match3TileView CreateView(Tile tile, Vector2 at)
        {
            Match3TileView v = Instantiate(tilePrefab, tileMask);
            v.Init(this, tile, cell * 0.9f);
            v.Rect.anchoredPosition = at;
            views[tile.Id] = v;
            return v;
        }

        public Vector2 CellPos(Vector2Int p) =>
            new Vector2((p.x - (Board.Width - 1) / 2f) * cell, (p.y - (Board.Height - 1) / 2f) * cell);

        private Vector2Int? PosOf(Match3TileView v)
        {
            foreach (var (tile, pos) in Board.AllTiles())
                if (tile == v.Tile) return pos;
            return null;
        }

        // ------------------------------------------------------------------ input

        private bool CanInteract => InputEnabled && !Busy && Board != null;

        public void OnTilePointerDown(Match3TileView v, PointerEventData e)
        {
            if (!CanInteract || pressed != null) return;
            pressed = v;
            pointerId = e.pointerId;
            dragConsumed = false;
        }

        public void OnTileDrag(Match3TileView v, PointerEventData e)
        {
            if (!CanInteract || pressed != v || e.pointerId != pointerId || dragConsumed) return;
            Vector2 delta = e.position - e.pressPosition;
            float threshold = cell * 0.35f * transform.lossyScale.x;
            if (delta.magnitude < threshold) return;

            dragConsumed = true;
            Vector2Int? from = PosOf(v);
            if (from == null) return;
            Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? new Vector2Int(delta.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, delta.y > 0 ? 1 : -1);
            Select(null);
            RequestSwap(from.Value, from.Value + dir);
        }

        public void OnTilePointerUp(Match3TileView v, PointerEventData e)
        {
            if (pressed != v || e.pointerId != pointerId) return;
            pressed = null;
            if (!CanInteract || dragConsumed) return;
            Vector2Int? p = PosOf(v);
            if (p == null) return;

            if (selected.HasValue && Match3Board.AreAdjacent(selected.Value, p.Value))
            {
                Vector2Int a = selected.Value;
                Select(null);
                RequestSwap(a, p.Value);
            }
            else
            {
                Select(selected == p ? null : p);
            }
        }

        private void Select(Vector2Int? p)
        {
            selected = p;
            selection.gameObject.SetActive(p.HasValue);
            if (p.HasValue) selection.rectTransform.anchoredPosition = CellPos(p.Value);
        }

        /// <summary>Swap two cells (also used by tests/hints). Ignored while animating.</summary>
        public void RequestSwap(Vector2Int a, Vector2Int b)
        {
            if (!CanInteract || Board.Get(a) == null || Board.Get(b) == null) return;
            StartCoroutine(SwapRoutine(a, b));
        }

        // ------------------------------------------------------------------ animation

        private IEnumerator SwapRoutine(Vector2Int a, Vector2Int b)
        {
            Busy = true;
            Match3TileView va = views[Board.Get(a).Id], vb = views[Board.Get(b).Id];
            yield return MoveTogether(new[] { (va, CellPos(b)), (vb, CellPos(a)) }, swapTime);

            SwapResult result = Board.TrySwap(a, b);
            if (!result.Valid)
            {
                yield return MoveTogether(new[] { (va, CellPos(a)), (vb, CellPos(b)) }, swapTime);
                Busy = false;
                yield break;
            }

            SwapAccepted?.Invoke();
            foreach (BoardStep step in result.Steps)
            {
                switch (step)
                {
                    case ClearStep clear: yield return ClearRoutine(clear); break;
                    case FallStep fall: yield return FallRoutine(fall); break;
                    case ShuffleStep shuffle:
                        foreach (var (tile, _) in shuffle.Placements) views[tile.Id].Refresh(TileSet);
                        yield return MoveTogether(shuffle.Placements.Select(p => (views[p.tile.Id], CellPos(p.pos))).ToArray(), shuffleTime);
                        break;
                }
            }
            Busy = false;
            MoveResolved?.Invoke();
        }

        private IEnumerator ClearRoutine(ClearStep step)
        {
            foreach (var (tile, _) in step.Upgraded)
                if (views.TryGetValue(tile.Id, out var v)) v.Refresh(TileSet);

            var dying = step.Cleared.Where(c => views.ContainsKey(c.tile.Id)).Select(c => views[c.tile.Id]).ToList();
            TilesCleared?.Invoke(step);

            for (float t = 0; t < clearTime; t += Time.unscaledDeltaTime)
            {
                float s = 1f - t / clearTime;
                foreach (var v in dying) v.Rect.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            foreach (var v in dying)
            {
                views.Remove(v.Tile.Id);
                Destroy(v.gameObject);
            }
        }

        private IEnumerator FallRoutine(FallStep step)
        {
            var moves = new List<(Match3TileView, Vector2)>();
            int maxDistance = 1;
            foreach (var (tile, from, to) in step.Moves)
            {
                moves.Add((views[tile.Id], CellPos(to)));
                maxDistance = Mathf.Max(maxDistance, from.y - to.y);
            }
            foreach (var (tile, to, order) in step.Spawns)
            {
                Vector2 start = CellPos(new Vector2Int(to.x, Board.Height + order));
                moves.Add((CreateView(tile, start), CellPos(to)));
                maxDistance = Mathf.Max(maxDistance, Board.Height + order - to.y);
            }
            yield return MoveTogether(moves.ToArray(), Mathf.Min(0.45f, fallTimePerCell * maxDistance));
        }

        private static IEnumerator MoveTogether((Match3TileView view, Vector2 to)[] items, float duration)
        {
            var from = items.Select(i => i.view.Rect.anchoredPosition).ToArray();
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                for (int i = 0; i < items.Length; i++)
                    if (items[i].view != null) items[i].view.Rect.anchoredPosition = Vector2.LerpUnclamped(from[i], items[i].to, k);
                yield return null;
            }
            foreach (var (view, to) in items)
                if (view != null) view.Rect.anchoredPosition = to;
        }
    }
}
