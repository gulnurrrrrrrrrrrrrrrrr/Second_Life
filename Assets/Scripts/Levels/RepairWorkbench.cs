using System;
using System.Collections.Generic;
using SecondLife.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.Levels
{
    internal sealed class RepairWorkbench : PuzzleCanvas
    {
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private readonly Transform surface;
        private readonly Font font;
        private readonly Text title;
        private readonly Action completed;
        private readonly Func<bool> canPlay;
        private readonly RepairGame kind;
        private readonly int variant;
        private readonly System.Random random;
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<Image> lines = new List<Image>();
        private int pieceCount, lineCount;
        private RepairPuzzle puzzle;
        public bool Solved => puzzle.Won;
        private bool reported;

        private sealed class Piece
        {
            public Image Image;
            public Text Text;
            public Button Button;
            public int Action;
        }

        public RepairWorkbench(Transform board, Font font, RepairGame kind, int variant, int seed, Color accent, Func<bool> canPlay, Action completed)
        {
            this.font = font;
            this.kind = kind;
            this.variant = Mathf.Clamp(variant, 0, 3);
            this.canPlay = canPlay;
            this.completed = completed;
            random = seed == 0 ? new System.Random() : new System.Random(seed);
            Image panel = RestorationStyle.Plate(board.parent, "Repair workbench", RestorationStyle.Surface);
            panel.transform.SetSiblingIndex(board.GetSiblingIndex() + 1);
            RestorationStyle.Place(panel.rectTransform, Center, new Vector2(-115, 0), new Vector2(1120, 760));
            if (UnityEngine.Device.Application.isMobilePlatform)
            {
                panel.rectTransform.anchoredPosition = Vector2.zero;
                panel.rectTransform.localScale = Vector3.one * 1.27f;
            }

            Image heading = RestorationStyle.Plate(panel.transform, "Title bar", accent);
            RestorationStyle.Place(heading.rectTransform, Center, new Vector2(0, 304), new Vector2(1056, 100));
            title = Label(heading.transform, "Puzzle title", 52, Vector2.zero, new Vector2(1010, 92));

            Image mat = RestorationStyle.Plate(panel.transform, "Work mat", new Color32(242, 239, 245, 255));
            RestorationStyle.Place(mat.rectTransform, Center, new Vector2(0, -4), new Vector2(1020, 468));
            surface = mat.transform;
            if (kind == RepairGame.KitchenTiles || kind == RepairGame.TapNetwork)
            {
                var drag = mat.gameObject.AddComponent<WorkbenchDrag>();
                drag.Trace = kind == RepairGame.TapNetwork;
                drag.ActionAt = go => pieces.Find(p => p.Image.gameObject == go)?.Action ?? -1;
                drag.Input = Press;
                drag.Grab = (id, pos) => {
                    if (!canPlay() || !(puzzle is KitchenTiles tray) || !tray.Grab(id, pos.x, pos.y)) return false;
                    Render();
                    return true;
                };
                drag.Hover = pos => {
                    if (!canPlay() || !(puzzle is KitchenTiles tray)) return;
                    tray.Hover(pos.x, pos.y);
                    Render();
                };
                drag.Drop = pos => {
                    if (!(puzzle is KitchenTiles tray)) return;
                    tray.Hover(pos.x, pos.y);
                    tray.Drop(canPlay());
                    Render();
                };
                drag.Extend = id =>
                {
                    if (canPlay() && puzzle is TapNetwork taps && !taps.Won) { taps.TraceTo(id); Render(); }
                };
            }


            Image restart = RestorationStyle.Plate(panel.transform, "Restart puzzle", RestorationStyle.Lavender);
            RestorationStyle.Place(restart.rectTransform, Center, new Vector2(0, -303), new Vector2(216, 74));
            restart.raycastTarget = true;
            Button reset = restart.gameObject.AddComponent<Button>();
            reset.targetGraphic = restart;
            restart.gameObject.AddComponent<UIClickSound>();
            Words.Apply(Label(restart.transform, "Label", 32, Vector2.zero, new Vector2(206, 65)), "Restart");
            reset.onClick.AddListener(() => { if (canPlay() && !Solved) Restart(); });
            Restart();
        }

        private Text Label(Transform parent, string name, int size, Vector2 at, Vector2 area)
        {
            Text label = RestorationStyle.Label(parent, name, font, size, RestorationStyle.Ink);
            RestorationStyle.Place(label.rectTransform, Center, at, area);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Math.Min(22, size);
            label.resizeTextMaxSize = size;
            return label;
        }

        public string GetHint()
        {
            if (puzzle is QuiltPattern && !puzzle.Won)
            {
                puzzle.Press(26);
                Render();
                return Words.Get(puzzle.Guide) + "\n\n" + Words.Get(puzzle.Status);
            }
            return puzzle.Guide;
        }

        public void Restart()
        {
            reported = false;
            puzzle = RepairPuzzle.Create(kind, random, variant);
            Words.Apply(title, puzzle.Title);

            Render();
        }

        public void Tick(float dt)
        {
            if (!canPlay() || reported) return;
            if (puzzle.Tick(dt)) Render();
            if (puzzle.Won && (!(puzzle is KitchenTiles tray) || tray.Sealed))
            {
                reported = true;
                completed();
            }
        }

        private void Press(int id)
        {
            if (!canPlay() || puzzle.Won || id < 0) return;
            puzzle.Press(id);

            Render();
        }

        private void Render()
        {
            pieceCount = lineCount = 0;
            puzzle.Draw(this);
            for (int i = pieceCount; i < pieces.Count; i++) pieces[i].Image.gameObject.SetActive(false);
            for (int i = lineCount; i < lines.Count; i++) lines[i].gameObject.SetActive(false);

        }

        private static Color ColorFor(Paint paint) => paint switch
        {
            Paint.Lavender => RestorationStyle.Lavender,
            Paint.Mint => RestorationStyle.Sage,
            Paint.Blue => new Color32(191, 219, 235, 255),
            Paint.Honey => new Color32(244, 215, 155, 255),
            Paint.Peach => new Color32(235, 183, 146, 255),
            Paint.Teal => new Color32(135, 201, 196, 255),
            Paint.Lilac => new Color32(181, 158, 213, 255),
            Paint.Oat => new Color32(209, 191, 162, 255),
            Paint.Dark => new Color32(75, 72, 84, 255),
            _ => RestorationStyle.Surface
        };

        public override void Box(int action, float x, float y, float width, float height, string text, Paint paint)
        {
            if (pieceCount == pieces.Count)
            {
                var p = new Piece { Image = RestorationStyle.Plate(surface, "Piece", Color.white) };
                p.Button = p.Image.gameObject.AddComponent<Button>();
                p.Button.targetGraphic = p.Image;
                p.Text = Label(p.Image.transform, "Face", 35, Vector2.zero, Vector2.zero);
                p.Text.rectTransform.anchorMin = Vector2.zero;
                p.Text.rectTransform.anchorMax = Vector2.one;
                p.Text.rectTransform.offsetMin = new Vector2(5, 2);
                p.Text.rectTransform.offsetMax = new Vector2(-5, -2);
                p.Button.onClick.AddListener(() => Press(p.Action));
                pieces.Add(p);
            }
            Piece piece = pieces[pieceCount++];
            piece.Action = action;
            piece.Image.gameObject.SetActive(true);
            piece.Image.transform.SetAsLastSibling();
            RestorationStyle.Place(piece.Image.rectTransform, Center, new Vector2(x, y), new Vector2(width, height));
            piece.Image.color = ColorFor(paint);
            piece.Image.raycastTarget = action >= 0;
            piece.Button.enabled = action >= 0;
            piece.Text.color = paint == Paint.Dark ? RestorationStyle.Surface : RestorationStyle.Ink;
            if (text.Length > 3) Words.Apply(piece.Text, text);
            else piece.Text.text = text;
            piece.Text.resizeTextMinSize = width < 32 ? 8 : 18;
        }

        public override void Line(float x1, float y1, float x2, float y2, float thickness, Paint paint)
        {
            if (lineCount == lines.Count)
                lines.Add(RestorationStyle.Plate(surface, "Line", Color.white));
            Image image = lines[lineCount++];
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
            Vector2 delta = new Vector2(x2 - x1, y2 - y1);
            RestorationStyle.Place(image.rectTransform, Center, new Vector2((x1 + x2) / 2, (y1 + y2) / 2), new Vector2(delta.magnitude + 2, thickness));
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            image.color = ColorFor(paint);
        }
    }
}


