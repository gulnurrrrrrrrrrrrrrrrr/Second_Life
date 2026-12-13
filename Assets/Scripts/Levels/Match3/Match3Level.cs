using System.Collections;
using System.Collections.Generic;
using SecondLife.Managers;
using SecondLife.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.Levels.Match3
{
    /// <summary>
    /// The match-3 repair level (scene Level_Match3), shared by every object in every room.
    /// Which level to play comes from the object's RoomObjectData.levelData (set by RoomController via LevelContext).
    /// Win: CompleteLevel() → ProgressManager.CompleteLevel(room, index) → back to the room (handled by LevelBase).
    /// Lose: "Try Again" restarts the same level. Back button: AbortLevel() (no progress change).
    /// </summary>
    public class Match3Level : LevelBase
    {
        [Header("Data")]
        [SerializeField] private Match3TileSet tileSet;
        [Tooltip("Used if the object has no Level Data assigned.")]
        [SerializeField] private Match3LevelData fallbackLevel;

        [Header("Board")]
        [SerializeField] private Match3BoardView boardView;

        [Header("Backdrop")]
        [Tooltip("Full-screen image that shows the level data's LevelBackground sprite.")]
        [SerializeField] private Image LevelBackground;
        [SerializeField] private GameObject objectPropRoot;
        [SerializeField] private Image objectProp;
        [SerializeField] private Text objectLabel;

        [Header("HUD")]
        [SerializeField] private RectTransform goalList;
        [SerializeField] private Match3GoalRow goalRowTemplate;
        [SerializeField] private Text movesLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsPanel settingsPanel;

        [Header("Popups")]
        [SerializeField] private GameObject winPopup;
        [SerializeField] private Image winObjectImage;
        [SerializeField] private GameObject losePopup;
        [SerializeField] private Button tryAgainButton;
        [SerializeField] private Button loseLeaveButton;

        public Match3LevelData Data { get; private set; }
        public Match3BoardView BoardView => boardView;
        public int MovesLeft { get; private set; }
        public bool IsPlaying { get; private set; }
        public IReadOnlyList<int> GoalsRemaining => remaining;

        private readonly List<Match3GoalRow> rows = new List<Match3GoalRow>();
        private RepairWorkbench workbench;
        private HintPopup hints;
        private float seconds;
        private Text clockLabel;
        private bool backgrounded;
        private int shownSecond = -1;
        private int[] remaining = new int[0];

        protected override void OnLevelStarted()
        {
            Data = ObjectData != null && ObjectData.levelData != null ? ObjectData.levelData : fallbackLevel;
            if (Data == null)
            {
                Debug.LogError("[Match3Level] No level data: assign Level Data on the room object or a fallback level.", this);
                return;
            }

            var room = ProgressManager.Instance != null ? ProgressManager.Instance.GetRoomData(Room) : null;
            if (LevelBackground != null)
            {
                Sprite backdrop = Data.LevelBackground != null ? Data.LevelBackground : room?.background;
                if (backdrop != null) LevelBackground.sprite = backdrop;
                LevelBackground.color = new Color32(231, 229, 237, 255);
                LevelBackground.GetComponentInParent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            ApplyStyle(room != null ? RestorationStyle.RoomAccent(Room) : RestorationStyle.Lavender);
            var clock = RestorationStyle.Plate(backButton.transform.parent, "Time", RestorationStyle.Surface);
            Vector2 clockPosition = Data.game == RepairGame.Match3 ? new Vector2(301, -80) : new Vector2(122, -218);
            RestorationStyle.Place(clock.rectTransform, new Vector2(0, 1), clockPosition, new Vector2(210, 104));
            SafeAreaControl.Fit(clock.rectTransform);
            clockLabel = RestorationStyle.Label(clock.transform, "Time left", movesLabel.font, 44, RestorationStyle.Ink);
            RestorationStyle.Place(clockLabel.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(211, 94));
            var window = (RectTransform)losePopup.transform.GetChild(0);
            window.Find("Body").gameObject.SetActive(false);
            window.sizeDelta = new Vector2(760, 690);
            ((RectTransform)window.Find("Title")).anchoredPosition = new Vector2(0, 266);
            ((RectTransform)tryAgainButton.transform).anchoredPosition = new Vector2(0, -78);
            ((RectTransform)loseLeaveButton.transform).anchoredPosition = new Vector2(0, -205);
            LifePanel.Create(window, movesLabel.font, Vector2.one * .5f, new Vector2(0, 153));
            ResetClock();
            SafeAreaControl.Fit((RectTransform)backButton.transform);
            SafeAreaControl.Fit((RectTransform)settingsButton.transform);
            SafeAreaControl.Fit((RectTransform)goalList.parent);
            SafeAreaControl.Fit((RectTransform)movesLabel.transform.parent);

            hints = new HintPopup(backButton.transform.parent, movesLabel.font,
                () => workbench != null ? workbench.GetHint() :
                    "Swap neighboring pieces to line up three or more. Collect the materials shown before you run out of moves.",
                new Vector2(-117, -76));

            bool showProp = Data.showObjectProp && ObjectData != null && ObjectData.brokenSprite != null;
            objectPropRoot.SetActive(showProp && !UnityEngine.Device.Application.isMobilePlatform);
            if (showProp)
            {
                objectProp.sprite = ObjectData.brokenSprite;
                RefreshObjectName();
                Words.Changed += RefreshObjectName;
            }

            backButton.onClick.AddListener(AbortLevel);
            settingsButton.onClick.AddListener(settingsPanel.Open);
            tryAgainButton.onClick.AddListener(StartLevel);
            loseLeaveButton.onClick.AddListener(AbortLevel);
            settingsPanel.gameObject.SetActive(false);
            goalRowTemplate.gameObject.SetActive(false);

            if (Data.game != RepairGame.Match3)
            {
                winPopup.SetActive(false);
                losePopup.SetActive(false);
                boardView.gameObject.SetActive(false);
                goalList.parent.gameObject.SetActive(false);
                movesLabel.transform.parent.gameObject.SetActive(false);
                IsPlaying = true;
                workbench = new RepairWorkbench(boardView.transform, movesLabel.font, Data.game,
                    Index, Data.randomSeed, RestorationStyle.RoomAccent(Room),
                    () => IsPlaying && !IsFinished && !settingsPanel.IsOpen && !hints.IsOpen, () => StartCoroutine(Win()));
                if (Lives.Current.count == 0) Lose(false, false);
                return;
            }

            boardView.SwapAccepted += OnSwapAccepted;
            boardView.TilesCleared += OnTilesCleared;
            boardView.MoveResolved += OnMoveResolved;

            StartLevel();
        }

        private void OnDestroy() => Words.Changed -= RefreshObjectName;

        private void RefreshObjectName()
        {
            var room = ProgressManager.Instance?.GetRoomData(Room);
            var roomName = room != null ? Words.Get(room.displayName) : Words.Pick("Repair", "Ремонт", "Жөндеу");
            Words.Apply(objectLabel, $"{roomName}\n{Words.Get(ObjectData.objectName)}");
        }

        private void ApplyStyle(Color accent)
        {
            RestorationStyle.Button(backButton);
            RestorationStyle.Button(settingsButton);
            RestorationStyle.Button(tryAgainButton, true);
            RestorationStyle.Button(loseLeaveButton);
            RestorationStyle.Dialog(goalList.parent);
            RestorationStyle.Dialog(movesLabel.transform.parent);
            RestorationStyle.Dialog(objectPropRoot.transform);
            RestorationStyle.Dialog(winPopup.transform.GetChild(0));
            RestorationStyle.Dialog(losePopup.transform.GetChild(0));

            if (Data.game != RepairGame.Match3) return;
            if (UnityEngine.Device.Application.isMobilePlatform)
                boardView.transform.localScale = Vector3.one * 1.08f;
            if (boardView.transform.Find("Frame")?.GetComponent<Image>() is Image frame)
                RestorationStyle.Panel(frame, RestorationStyle.Surface);

            StyleHeading(goalList.parent, "Materials", accent);
            StyleHeading(movesLabel.transform.parent, "Moves left", accent);
        }

        private static void StyleHeading(Transform panel, string content, Color accent)
        {
            var title = panel.Find("Title").GetComponent<Text>();
            Words.Apply(title, content);
            title.color = RestorationStyle.Ink;
            title.fontSize = 44;
            var header = RestorationStyle.Plate(panel, "Heading Background", accent);
            header.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
            RestorationStyle.Place(header.rectTransform, title.rectTransform.anchorMin, title.rectTransform.anchoredPosition, new Vector2(298, 66));
        }

        /// <summary>(Re)starts the level with full moves and goals. Used by Try Again.</summary>
        public void StartLevel()
        {
            if (IsFinished || IsPlaying) return;
            if (Lives.Current.count == 0) { Lose(false, false); return; }
            ResetClock();
            losePopup.SetActive(false);
            if (workbench != null)
            {
                IsPlaying = true;
                workbench.Restart();
                return;
            }
            winPopup.SetActive(false);

            MovesLeft = Data.moveLimit;
            remaining = new int[Data.goals.Count];
            for (int i = 0; i < remaining.Length; i++) remaining[i] = Data.goals[i].count;

            foreach (Match3GoalRow r in rows) Destroy(r.gameObject);
            rows.Clear();
            foreach (CollectionGoal goal in Data.goals)
            {
                Match3GoalRow row = Instantiate(goalRowTemplate, goalList);
                row.gameObject.SetActive(true);
                row.Setup(tileSet.GetTileSprite(goal.type));
                rows.Add(row);
            }

            var board = new Match3Board(Data.columns, Data.rows, Data.blockedCells, Data.tileTypes, Data.randomSeed);
            board.FillInitial();
            boardView.Build(board, tileSet);
            boardView.InputEnabled = true;
            IsPlaying = true;
            RefreshHud();
        }

        private void OnApplicationPause(bool paused) => backgrounded = paused;

        private void ResetClock()
        {
            seconds = Data.game switch
            {
                RepairGame.KitchenTiles => 80 + 15 * Index,
                RepairGame.TapNetwork => 65 + 15 * Index,
                RepairGame.QuiltPattern => 125 + 10 * Index,
                _ => 110 + 5 * Index
            };
            shownSecond = -1;
            ShowTime();
        }

        private void ShowTime()
        {
            int left = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (left == shownSecond) return;
            shownSecond = left;
            clockLabel.text = $"{left / 60:00}:{left % 60:00}";
            clockLabel.color = left <= 15 ? RestorationStyle.WarningText : RestorationStyle.Ink;
        }

        private void Update()
        {
            if (backgrounded || IsFinished || clockLabel == null) return;
            if (!IsPlaying && losePopup.activeSelf)
            {
                tryAgainButton.interactable = Lives.Current.count > 0;
                return;
            }
            if (hints != null)
            {
                hints.SetAvailable(IsPlaying && !IsFinished && !settingsPanel.IsOpen && !boardView.Busy);
                if (hints.IsOpen)
                {
                    boardView.InputEnabled = false;
                    if (InputHelper.EscapePressed()) hints.Close();
                    return;
                }
            }
            if (settingsPanel.IsOpen && InputHelper.EscapePressed()) settingsPanel.Close();
            if (IsPlaying && !settingsPanel.IsOpen && !boardView.Busy && !(workbench?.Solved ?? false))
            {
                seconds -= Time.deltaTime;
                ShowTime();
                if (seconds <= 0) { Lose(true); return; }
            }
            if (workbench != null)
            {
                workbench.Tick(Time.unscaledDeltaTime);
                return;
            }
            boardView.InputEnabled = IsPlaying && !settingsPanel.IsOpen;
        }

        private void OnSwapAccepted()
        {
            MovesLeft = Mathf.Max(0, MovesLeft - 1);
            RefreshHud();
        }

        private void OnTilesCleared(ClearStep step)
        {
            foreach (var (tile, _) in step.Cleared)
                for (int i = 0; i < remaining.Length; i++)
                    if (Data.goals[i].type == tile.Type && remaining[i] > 0)
                        remaining[i]--;
            RefreshHud();
        }

        private void OnMoveResolved()
        {
            if (!IsPlaying) return;
            bool won = true;
            foreach (int r in remaining) if (r > 0) won = false;

            if (won) StartCoroutine(Win());
            else if (MovesLeft <= 0) Lose();
        }

        private IEnumerator Win()
        {
            IsPlaying = false;
            if (ObjectData != null && ObjectData.restoredSprite != null)
            {
                winObjectImage.sprite = ObjectData.restoredSprite;
                objectProp.sprite = ObjectData.restoredSprite;
            }
            winObjectImage.gameObject.SetActive(winObjectImage.sprite != null);
            winPopup.SetActive(true);
            CompleteLevel(); // saves progress, then LevelBase returns to the room after its delay
            yield return Pop(winPopup.transform);
        }

        private void Lose(bool timeout = false, bool charge = true)
        {
            if (IsFinished || (charge && !IsPlaying)) return;
            IsPlaying = false;
            boardView.InputEnabled = false;
            if (charge) Lives.Lose();
            var heading = losePopup.transform.GetChild(0).Find("Title").GetComponent<Text>();
            Words.Apply(heading, !charge ? "No lives left" : timeout ? "Time's up!" : "Out of moves!");
            tryAgainButton.interactable = Lives.Current.count > 0;
            losePopup.SetActive(true);
            StartCoroutine(Pop(losePopup.transform));
        }

        private static IEnumerator Pop(Transform popup)
        {
            Transform window = popup.childCount > 0 ? popup.GetChild(0) : popup;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.3f;
                float s = Mathf.LerpUnclamped(0.6f, 1f, 1f + 2.2f * Mathf.Pow(k - 1f, 3) + 1.2f * Mathf.Pow(k - 1f, 2)); // ease-out-back
                window.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            window.localScale = Vector3.one;
        }

        private void RefreshHud()
        {
            movesLabel.text = MovesLeft.ToString();
            movesLabel.color = MovesLeft <= 3 ? RestorationStyle.WarningText : RestorationStyle.Ink;
            for (int i = 0; i < rows.Count; i++) rows[i].SetRemaining(remaining[i]);
        }
    }
}

