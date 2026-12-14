using System;
using System.Collections.Generic;
using System.IO;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Forest.GameSystem;
using Forest.UI.Game;

namespace Forest.Board
{
    public enum BoardId
    {
        Board1 = 1,
        Board2 = 2,
        Board3 = 3,
        Board4 = 4
    }

    [System.Serializable]
    public class GridCellSlot
    {
        [Tooltip("Coordinate arranged from 1A to 1J, 2A to 2J, etc.")]
        public string coordinate;
        [Tooltip("Cell Image component (accepts Image or MPImage).")]
        public Image image;

        public GridCellSlot(string coord, Image img = null)
        {
            coordinate = coord;
            image = img;
        }
    }

    [System.Serializable]
    public class UniqueCellSlot
    {
        [Tooltip("Which board this unique cell belongs to.")]
        public BoardId board = BoardId.Board1;
        [Tooltip("Type of unique cell.")]
        public CellType cellType = CellType.Starter;
        [Tooltip("Global coordinate (e.g. C4, A4, G9, M6, N3, K10, A13, F15, L20, L16).")]
        public string coordinate = "C4";
        [Tooltip("Image component for this unique cell.")]
        public Image image;

        public UniqueCellSlot() { }

        public UniqueCellSlot(BoardId b, CellType type, string coord, Image img = null)
        {
            board = b;
            cellType = type;
            coordinate = coord;
            image = img;
        }
    }

    [DisallowMultipleComponent]
    public sealed class BoardManager : MonoBehaviour
    {
        public static BoardManager Instance { get; private set; }

        [Header("Board References")]
        [Tooltip("Optional: BoardSwitcher that handles swipe/button transitions between Board A..D.")]
        [SerializeField] private BoardSwitcher boardSwitcher;
        [Tooltip("Per-board BoardView components (Element 0 = Board A, 1 = Board B, 2 = Board C, 3 = Board D).")]
        [SerializeField] private BoardView[] boardViews = new BoardView[4];
        [Tooltip("Optional: Slot your 4 separate board GameObjects/prefabs here (Element 0 = Board 1, 1 = Board 2, 2 = Board 3, 3 = Board 4).")]
        [SerializeField] private GameObject[] boardRoots = new GameObject[4];
        [Tooltip("12x12 GridLayoutGroup parent: outer row and column are coordinate labels; inner 10x10 are playable cells. If empty, it is found under the active board root.")]
        [SerializeField] private Transform gridTransform;
        [Tooltip("Optional: container holding the 10 column header labels (C1..C10).")]
        [SerializeField] private Transform columnCountTransform;
        [Tooltip("Optional: container holding the 10 row header labels (R1..R10).")]
        [SerializeField] private Transform rowsCountTransform;

        [Header("Special Cell Rules")]
        [SerializeField] private int treeBonusCoins = 5;

        [Header("Grid Slots (1A to 1J, 2A to 2J ... 10A to 10J)")]
        [Tooltip("100 grid cell slots ordered row-by-row (1A..1J, 2A..2J, etc.). Accepts Image or MPImage.")]
        [SerializeField] private GridCellSlot[] gridSlots = new GridCellSlot[100];

        [Header("Unique Cells (Special Squares)")]
        [Tooltip("Selected board for viewing or editing unique cell slots.")]
        [SerializeField] private BoardId selectedBoard = BoardId.Board1;
        [Tooltip("Duplicate slots for unique/special cells with board enum selection. Accepts Image or MPImage.")]
        [SerializeField] private List<UniqueCellSlot> uniqueCellSlots = new();

        [Header("UI Feedback")]
        [Tooltip("Total coin / score text element.")]
        [SerializeField] private TMP_Text totalCoinText;
        [Tooltip("Optional feedback/audit text displaying word breakdown.")]
        [SerializeField] private TMP_Text feedbackText;
        [Tooltip("Animated notifier for invalid tile actions.")]
        [SerializeField] private BoardNotifier boardNotifier;

        [Header("Dictionary Configuration")]
        [Tooltip("Optional TextAsset containing forrest_dictionary.json")]
        [SerializeField] private TextAsset dictionaryJsonAsset;
        [Tooltip("Optional TextAsset containing forrest_m2_full_dictionary.csv")]
        [SerializeField] private TextAsset dictionaryCsvAsset;
        [SerializeField] private string dictionaryResourceName = "forrest_dictionary";
        [SerializeField] private string dictionaryFileName = "forrest_m2_full_dictionary.csv";

        [Header("Current Play State")]
        [SerializeField] private int playerBoardId = 1;
        [SerializeField] private int activeBoardId = 1;
        [SerializeField] private string currentCardName = "Ant";
        [SerializeField] private int currentCardWeight = 4;
        [SerializeField] private bool isCurrentCardJoker;
        [SerializeField] private bool saidSentence = true;

        public int ActiveBoardId => activeBoardId;
        public string CurrentCardName => currentCardName;
        public int CurrentCardWeight => currentCardWeight;
        public bool IsCurrentCardJoker => isCurrentCardJoker;
        public int TotalCoins { get; private set; }

        public WordDictionary Dictionary { get; } = new();

        private readonly Dictionary<int, BoardGrid> _grids = new();
        private readonly Dictionary<int, List<BoardCellView>> _cellViewsByBoard = new();
        private readonly List<BoardCellView> _cellViews = new(100);
        private readonly List<TMP_Text> _columnLabels = new(10);
        private readonly List<TMP_Text> _rowLabels = new(10);
        private readonly HashSet<string> _claimedTargetCards = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _claimedLinkCards = new(StringComparer.OrdinalIgnoreCase);

        private readonly List<TilePlacement> _stagedPlacements = new();
        private readonly HashSet<BoardCoordinate> _activeHelperCells = new();
        private bool _hasStagedVisitorTile;
        private int _visitorTileBoardId;
        private int _visitorTileCol;
        private int _visitorTileRow;
        private int _visitorTileRackSlot;
        private char _visitorTileLetter;

        public event Action<int> BoardSwitched;
        public event Action<ScoreBreakdown> WordScored;
        public event Action<string> WordFailed;
        public event Action<int> FoxTriggered;
        public event Action<int> TreeTriggered;
        public event Action<string> CardFinished;
        public event Action<int, int, int, char> VisitorHelpTilePlaced;

        public bool IsVisitorHelpActive { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (boardSwitcher == null)
            {
                boardSwitcher = FindAnyObjectByType<BoardSwitcher>(FindObjectsInactive.Include);
            }

            if (boardNotifier == null)
            {
                boardNotifier = GetComponentInChildren<BoardNotifier>(true);
            }

            InitializeDictionary();
            InitializeGrids();
            CacheAllBoardCellViews();
            CacheUIReferences();
        }

        private void Start()
        {
            if (boardSwitcher != null)
            {
                boardSwitcher.OnBoardSwitched -= OnBoardSwitcherChanged;
                boardSwitcher.OnBoardSwitched += OnBoardSwitcherChanged;
                SwitchBoard(boardSwitcher.CurrentBoardIndex + 1);
            }
            else
            {
                SwitchBoard(activeBoardId);
            }
            UpdateCoinDisplay();
        }

        private void OnDestroy()
        {
            if (boardSwitcher != null)
            {
                boardSwitcher.OnBoardSwitched -= OnBoardSwitcherChanged;
            }
        }

        private void OnBoardSwitcherChanged(int boardIndex)
        {
            SwitchBoard(boardIndex + 1);
        }

        public void SetActivePictureCard(string cardName, int cardWeight)
        {
            currentCardName = cardName;
            currentCardWeight = cardWeight;
        }

        public void SwitchBoard(int boardId)
        {
            if (boardId < 1 || boardId > 4) return;

            activeBoardId = boardId;
            selectedBoard = (BoardId)boardId;
            ClearStagedTiles();

            // Toggle active board root GameObject only when BoardSwitcher is not managing transitions
            if (boardSwitcher == null)
            {
                for (int i = 0; i < boardRoots.Length; i++)
                {
                    if (boardRoots[i] != null)
                    {
                        boardRoots[i].SetActive(i == (boardId - 1));
                    }
                }
            }

            ResolveGridParent(boardId);
            if (_cellViewsByBoard.TryGetValue(boardId, out var cachedViews))
            {
                _cellViews.Clear();
                _cellViews.AddRange(cachedViews);
            }
            else
            {
                CacheUIReferences();
            }

            UpdateHeaders(boardId);
            UpdateGridCells(boardId);

            BoardSwitched?.Invoke(boardId);
        }

        public bool TryPlayWord(
            IReadOnlyList<TilePlacement> placements,
            out ScoreBreakdown scoreBreakdown,
            out string errorMessage)
        {
            return TryPlayWord(placements, saidSentence, out scoreBreakdown, out errorMessage);
        }

        public bool TryPlayWord(
            IReadOnlyList<TilePlacement> placements,
            bool didSaySentence,
            out ScoreBreakdown scoreBreakdown,
            out string errorMessage)
        {
            scoreBreakdown = null;
            errorMessage = string.Empty;

            if (!_grids.TryGetValue(activeBoardId, out var grid))
            {
                errorMessage = $"Board {activeBoardId} not found.";
                WordFailed?.Invoke(errorMessage);
                return false;
            }

            bool isFirstPlay = !grid.StarterBonusAwarded;
            bool allowTinyWords = MatchSession.CurrentLevel == GameLevel.Level3;
            var validation = grid.ValidatePlacement(placements, Dictionary, currentCardName, isCurrentCardJoker, allowTinyWords);

            if (!validation.IsValid)
            {
                errorMessage = validation.ErrorMessage;
                NotifyInvalidAction(errorMessage);
                WordFailed?.Invoke(errorMessage);
                return false;
            }

            bool targetAlreadyClaimed = !string.IsNullOrEmpty(currentCardName) && _claimedTargetCards.Contains(currentCardName);
            bool linkAlreadyClaimed = !string.IsNullOrEmpty(currentCardName) && _claimedLinkCards.Contains(currentCardName);

            // Calculate score
            scoreBreakdown = BoardScoreCalculator.CalculateScore(
                grid,
                validation,
                currentCardWeight,
                isFirstPlay,
                treeBonusCoins,
                didSaySentence,
                targetAlreadyClaimed,
                linkAlreadyClaimed);

            // Commit to grid state
            grid.CommitPlacement(placements, validation);

            // Target Word finishes the card and awards card points once
            if (!string.IsNullOrEmpty(currentCardName))
            {
                if (validation.BestCardMatch == WordCardMatchKind.TargetWord)
                {
                    string finishedCard = currentCardName;
                    _claimedTargetCards.Add(finishedCard);
                    currentCardName = string.Empty;
                    currentCardWeight = 0;
                    isCurrentCardJoker = false;
                    CardFinished?.Invoke(finishedCard);
                }
                else if (validation.BestCardMatch == WordCardMatchKind.CardLink)
                {
                    _claimedLinkCards.Add(currentCardName);
                }
            }

            // Update UI cells
            if (activeBoardId == playerBoardId)
            {
                _activeHelperCells.Clear();
            }
            for (int i = 0; i < _cellViews.Count; i++)
            {
                _cellViews[i].StopHelperBlink();
            }
            for (int i = 0; i < placements.Count; i++)
            {
                var p = placements[i];
                int index = p.Row * BoardGrid.Size + p.Col;
                if (index >= 0 && index < _cellViews.Count)
                {
                    _cellViews[index].ClearConnectionOutline();
                    _cellViews[index].SetTile(p.Letter, TileValues.GetLetterScore(p.Letter));
                }
            }

            // Add coins
            AddCoins(scoreBreakdown.TotalScore);

            if (feedbackText != null)
            {
                feedbackText.text = scoreBreakdown.AuditDescription;
            }

            if (validation.ReachesFox) FoxTriggered?.Invoke(activeBoardId);
            if (validation.ReachesTree) TreeTriggered?.Invoke(activeBoardId);

            WordScored?.Invoke(scoreBreakdown);
            return true;
        }

        private struct StagedTileEntry
        {
            public int Col;
            public int Row;
            public char Letter;
            public int SourceRackSlot;

            public StagedTileEntry(int col, int row, char letter, int slot)
            {
                Col = col;
                Row = row;
                Letter = letter;
                SourceRackSlot = slot;
            }
        }

        private readonly List<StagedTileEntry> _stagedEntries = new();

        public void StageTileFromRack(int col, int row, char letter, int rackSlotIndex)
        {
            TryStageTileFromRack(col, row, letter, rackSlotIndex);
        }

        public BoardGrid GetPlayerGrid()
        {
            return _grids.TryGetValue(playerBoardId, out var grid) ? grid : null;
        }

        public BoardGrid GetGrid(int boardId)
        {
            return _grids.TryGetValue(boardId, out var grid) ? grid : null;
        }

        public bool TryPlayWordOnBoard(
            int boardId,
            IReadOnlyList<TilePlacement> placements,
            string cardName,
            int cardWeight,
            bool isCardJoker,
            bool didSaySentence,
            HashSet<string> claimedTargetCards,
            HashSet<string> claimedLinkCards,
            out ScoreBreakdown scoreBreakdown,
            out bool finishedCard)
        {
            scoreBreakdown = null;
            finishedCard = false;

            if (!_grids.TryGetValue(boardId, out var grid))
            {
                return false;
            }

            bool isFirstPlay = !grid.StarterBonusAwarded;
            bool allowTinyWords = MatchSession.CurrentLevel == GameLevel.Level3;
            var validation = grid.ValidatePlacement(placements, Dictionary, cardName, isCardJoker, allowTinyWords);
            if (!validation.IsValid)
            {
                return false;
            }

            bool targetAlreadyClaimed = !string.IsNullOrEmpty(cardName) && claimedTargetCards != null && claimedTargetCards.Contains(cardName);
            bool linkAlreadyClaimed = !string.IsNullOrEmpty(cardName) && claimedLinkCards != null && claimedLinkCards.Contains(cardName);

            scoreBreakdown = BoardScoreCalculator.CalculateScore(
                grid,
                validation,
                cardWeight,
                isFirstPlay,
                treeBonusCoins,
                didSaySentence,
                targetAlreadyClaimed,
                linkAlreadyClaimed);

            grid.CommitPlacement(placements, validation);

            if (!string.IsNullOrEmpty(cardName))
            {
                if (validation.BestCardMatch == WordCardMatchKind.TargetWord)
                {
                    claimedTargetCards?.Add(cardName);
                    finishedCard = true;
                }
                else if (validation.BestCardMatch == WordCardMatchKind.CardLink)
                {
                    claimedLinkCards?.Add(cardName);
                }
            }

            if (activeBoardId == boardId)
            {
                for (int i = 0; i < placements.Count; i++)
                {
                    var p = placements[i];
                    int index = p.Row * BoardGrid.Size + p.Col;
                    if (index >= 0 && index < _cellViews.Count)
                    {
                        _cellViews[index].SetTile(p.Letter, TileValues.GetLetterScore(p.Letter));
                    }
                }
            }

            return true;
        }

        public bool TryPlaceAIHelperTile(int col, int row, char letter)
        {
            if (!_grids.TryGetValue(playerBoardId, out var grid))
            {
                return false;
            }

            if (activeBoardId == playerBoardId && IsStagedCell(col, row))
            {
                return false;
            }

            if (!grid.PlaceHelperTile(col, row, letter))
            {
                return false;
            }

            _activeHelperCells.Add(new BoardCoordinate(col, row));

            if (activeBoardId == playerBoardId)
            {
                int index = row * BoardGrid.Size + col;
                if (index >= 0 && index < _cellViews.Count)
                {
                    _cellViews[index].SetTile(letter, TileValues.GetLetterScore(letter));
                    _cellViews[index].StartHelperBlink();
                }
            }

            return true;
        }

        public void SetVisitorHelpingActive(bool active)
        {
            IsVisitorHelpActive = active;
        }

        public bool CommitVisitorHelpTile(out int boardId, out int col, out int row)
        {
            if (!_hasStagedVisitorTile)
            {
                boardId = 0;
                col = -1;
                row = -1;
                return false;
            }

            boardId = _visitorTileBoardId;
            col = _visitorTileCol;
            row = _visitorTileRow;
            _hasStagedVisitorTile = false;

            if (TileRackController.Instance != null)
            {
                TileRackController.Instance.RefillRack();
            }

            return true;
        }

        public bool DiscardBoardTile(int boardId, int col, int row)
        {
            if (!_grids.TryGetValue(boardId, out var grid)) return false;
            if (!grid.RemoveHelperTile(col, row)) return false;

            if (boardId == playerBoardId)
            {
                _activeHelperCells.Remove(new BoardCoordinate(col, row));
            }

            if (activeBoardId == boardId)
            {
                int index = row * BoardGrid.Size + col;
                if (index >= 0 && index < _cellViews.Count)
                {
                    var cellView = _cellViews[index];
                    cellView.StopHelperBlink();
                    var cellType = grid.Definition.GetCellType(col, row);
                    int starterBonus = (cellType == CellType.Starter) ? grid.Definition.StarterBonus : 0;
                    cellView.Initialize(col, row, cellType, starterBonus);
                    var uniqueSlot = FindUniqueSlot(boardId, col, row);
                    if (uniqueSlot != null && uniqueSlot.image != null)
                    {
                        cellView.SetCustomImage(uniqueSlot.image);
                    }
                }
            }

            return true;
        }

        public bool TryStageTileFromRack(int col, int row, char letter, int rackSlotIndex)
        {
            bool isVisitorHelp = IsVisitorHelpActive;
            if (activeBoardId != playerBoardId && !isVisitorHelp)
            {
                NotifyInvalidAction("You can only play on your own board.");
                return false;
            }

            if (!_grids.TryGetValue(activeBoardId, out var grid))
            {
                return false;
            }

            if (!grid.IsEmpty(col, row))
            {
                NotifyInvalidAction("That cell is already occupied.");
                return false;
            }

            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                if (_stagedEntries[i].Col == col && _stagedEntries[i].Row == row)
                {
                    NotifyInvalidAction("A tile is already placed on this cell.");
                    return false;
                }
            }

            if (grid.PlacedTilesCount == 0 && _stagedEntries.Count == 0)
            {
                BoardCoordinate starter = grid.Definition.StarterCoordinate;
                if (col != starter.Col || row != starter.Row)
                {
                    NotifyInvalidAction("First word must start on the Starter cell (S).");
                    return false;
                }
            }

            if (isVisitorHelp)
            {
                if (_hasStagedVisitorTile)
                {
                    NotifyInvalidAction("You can only place 1 help tile. Tap it to remove first.");
                    return false;
                }

                if (!grid.PlaceHelperTile(col, row, letter))
                {
                    return false;
                }

                int idx = row * BoardGrid.Size + col;
                if (idx >= 0 && idx < _cellViews.Count)
                {
                    _cellViews[idx].SetTile(letter, TileValues.GetLetterScore(letter));
                    _cellViews[idx].StartHelperBlink();
                }

                if (TileRackController.Instance != null && rackSlotIndex >= 0)
                {
                    TileRackController.Instance.ConsumeTileAt(rackSlotIndex);
                }

                _hasStagedVisitorTile = true;
                _visitorTileBoardId = activeBoardId;
                _visitorTileCol = col;
                _visitorTileRow = row;
                _visitorTileRackSlot = rackSlotIndex;
                _visitorTileLetter = letter;
                VisitorHelpTilePlaced?.Invoke(activeBoardId, col, row, letter);
                return true;
            }

            _stagedEntries.Add(new StagedTileEntry(col, row, letter, rackSlotIndex));

            int index = row * BoardGrid.Size + col;
            if (index >= 0 && index < _cellViews.Count)
            {
                _cellViews[index].SetTile(letter, TileValues.GetLetterScore(letter));
            }

            if (TileRackController.Instance != null && rackSlotIndex >= 0)
            {
                TileRackController.Instance.ConsumeTileAt(rackSlotIndex);
            }

            RefreshStagedConnectionOutlines();
            return true;
        }

        private void NotifyInvalidAction(string message)
        {
            if (boardNotifier != null)
            {
                boardNotifier.Show(message);
            }
            if (feedbackText != null)
            {
                feedbackText.text = message;
            }
        }

        public bool IsStagedCell(int col, int row)
        {
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                if (_stagedEntries[i].Col == col && _stagedEntries[i].Row == row)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryMoveStagedTile(int fromCol, int fromRow, int toCol, int toRow)
        {
            if (activeBoardId != playerBoardId) return false;
            if (fromCol == toCol && fromRow == toRow) return false;
            if (!_grids.TryGetValue(activeBoardId, out var grid)) return false;

            if (!grid.IsEmpty(toCol, toRow))
            {
                NotifyInvalidAction("That cell is already occupied.");
                return false;
            }

            int sourceIdx = -1;
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                if (_stagedEntries[i].Col == toCol && _stagedEntries[i].Row == toRow)
                {
                    NotifyInvalidAction("A tile is already placed on this cell.");
                    return false;
                }
                if (_stagedEntries[i].Col == fromCol && _stagedEntries[i].Row == fromRow)
                {
                    sourceIdx = i;
                }
            }

            if (sourceIdx < 0) return false;

            if (grid.PlacedTilesCount == 0 && _stagedEntries.Count == 1)
            {
                BoardCoordinate starter = grid.Definition.StarterCoordinate;
                if (toCol != starter.Col || toRow != starter.Row)
                {
                    NotifyInvalidAction("First word must start on the Starter cell (S).");
                    return false;
                }
            }

            var entry = _stagedEntries[sourceIdx];
            _stagedEntries[sourceIdx] = new StagedTileEntry(toCol, toRow, entry.Letter, entry.SourceRackSlot);

            int oldIndex = fromRow * BoardGrid.Size + fromCol;
            if (oldIndex >= 0 && oldIndex < _cellViews.Count)
            {
                var oldCell = _cellViews[oldIndex];
                var cellType = grid.Definition.GetCellType(fromCol, fromRow);
                int starterBonus = (cellType == CellType.Starter) ? grid.Definition.StarterBonus : 0;
                oldCell.Initialize(fromCol, fromRow, cellType, starterBonus);
                var uniqueSlot = FindUniqueSlot(activeBoardId, fromCol, fromRow);
                if (uniqueSlot != null && uniqueSlot.image != null)
                {
                    oldCell.SetCustomImage(uniqueSlot.image);
                }
            }

            int newIndex = toRow * BoardGrid.Size + toCol;
            if (newIndex >= 0 && newIndex < _cellViews.Count)
            {
                _cellViews[newIndex].SetTile(entry.Letter, TileValues.GetLetterScore(entry.Letter));
            }

            RefreshStagedConnectionOutlines();
            return true;
        }

        public void ReturnAllStagedTilesToRack(bool animate = true)
        {
            for (int i = _stagedEntries.Count - 1; i >= 0; i--)
            {
                var entry = _stagedEntries[i];
                UnstageTileAt(entry.Col, entry.Row, animate);
            }
        }

        public void UnstageTileAt(int col, int row, bool animate = true, Vector3? startWorldPos = null)
        {
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                if (_stagedEntries[i].Col == col && _stagedEntries[i].Row == row)
                {
                    var entry = _stagedEntries[i];
                    _stagedEntries.RemoveAt(i);

                    Vector3 originPos = startWorldPos ?? Vector3.zero;
                    BoardCellView cellView = null;
                    int index = row * BoardGrid.Size + col;
                    if (index >= 0 && index < _cellViews.Count)
                    {
                        cellView = _cellViews[index];
                        if (!startWorldPos.HasValue)
                        {
                            originPos = cellView.transform.position;
                        }
                        var cellType = _grids[activeBoardId].Definition.GetCellType(col, row);
                        int starterBonus = (cellType == CellType.Starter) ? _grids[activeBoardId].Definition.StarterBonus : 0;
                        cellView.Initialize(col, row, cellType, starterBonus);
                    }

                    RefreshStagedConnectionOutlines();

                    TileRackController rack = TileRackController.Instance;
                    if (rack != null && entry.SourceRackSlot >= 0)
                    {
                        if (animate && TryAnimateTileReturnToRack(originPos, entry.Letter, entry.SourceRackSlot, cellView))
                        {
                            rack.RestoreTileAt(entry.SourceRackSlot, entry.Letter, revealImmediately: false);
                        }
                        else
                        {
                            rack.RestoreTileAt(entry.SourceRackSlot, entry.Letter, revealImmediately: true);
                        }
                    }
                    return;
                }
            }
        }

        private bool TryAnimateTileReturnToRack(Vector3 startWorldPos, char letter, int targetSlotIndex, BoardCellView sourceCell)
        {
            TileRackController rack = TileRackController.Instance;
            if (rack == null) return false;

            RectTransform targetSlot = rack.GetSlotRectTransform(targetSlotIndex);
            if (targetSlot == null) return false;

            Canvas rootCanvas = rack.GetComponentInParent<Canvas>();
            if (rootCanvas == null) return false;
            rootCanvas = rootCanvas.rootCanvas;
            RectTransform animLayer = rootCanvas.transform as RectTransform;
            if (animLayer == null) return false;

            Vector2 size = targetSlot.rect.size.sqrMagnitude > 0f
                ? targetSlot.rect.size
                : new Vector2(85f, 85f);

            var flyGo = new GameObject("ReturningTileGhost", typeof(RectTransform), typeof(Image));
            flyGo.transform.SetParent(animLayer, false);

            var img = flyGo.GetComponent<Image>();
            img.color = new Color32(0x62, 0x36, 0x19, 0xFF);
            img.raycastTarget = false;
            if (sourceCell != null && sourceCell.TryGetComponent<Image>(out var cellImg) && cellImg.sprite != null)
            {
                img.sprite = cellImg.sprite;
                img.type = cellImg.type;
            }

            var textGo = new GameObject("Letter", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(flyGo.transform, false);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = char.ToUpperInvariant(letter).ToString();
            tmp.color = new Color32(0xFF, 0xFF, 0xDF, 0xFF);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 42f;
            tmp.raycastTarget = false;
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var flyRect = flyGo.GetComponent<RectTransform>();
            flyRect.anchorMin = new Vector2(0.5f, 0.5f);
            flyRect.anchorMax = new Vector2(0.5f, 0.5f);
            flyRect.pivot = new Vector2(0.5f, 0.5f);
            flyRect.sizeDelta = size;
            flyRect.position = startWorldPos;

            Sequence seq = DOTween.Sequence().SetUpdate(true);
            seq.Join(flyRect.DOMove(targetSlot.position, 0.22f).SetEase(Ease.OutCubic));
            seq.Join(flyRect.DOScale(1f, 0.22f).SetEase(Ease.OutCubic));
            seq.OnComplete(() =>
            {
                if (flyGo != null) Destroy(flyGo);
                if (TileRackController.Instance != null)
                {
                    TileRackController.Instance.SetSlotAlpha(targetSlotIndex, 1f);
                }
            });
            seq.OnKill(() =>
            {
                if (flyGo != null) Destroy(flyGo);
                if (TileRackController.Instance != null)
                {
                    TileRackController.Instance.SetSlotAlpha(targetSlotIndex, 1f);
                }
            });

            return true;
        }

        private readonly List<bool> _stagedConnectedFlags = new(16);
        private readonly Queue<int> _stagedBfsQueue = new(16);

        private void RefreshStagedConnectionOutlines()
        {
            int count = _stagedEntries.Count;
            if (count == 0 || !_grids.TryGetValue(activeBoardId, out var grid)) return;

            _stagedConnectedFlags.Clear();
            _stagedBfsQueue.Clear();

            bool firstPlay = grid.PlacedTilesCount == 0;
            BoardCoordinate starter = grid.Definition.StarterCoordinate;

            for (int i = 0; i < count; i++)
            {
                var e = _stagedEntries[i];
                bool isRoot = firstPlay
                    ? (e.Col == starter.Col && e.Row == starter.Row)
                    : HasAdjacentCommittedTile(grid, e.Col, e.Row);

                _stagedConnectedFlags.Add(isRoot);
                if (isRoot) _stagedBfsQueue.Enqueue(i);
            }

            while (_stagedBfsQueue.Count > 0)
            {
                int currentIdx = _stagedBfsQueue.Dequeue();
                var cur = _stagedEntries[currentIdx];

                for (int j = 0; j < count; j++)
                {
                    if (_stagedConnectedFlags[j]) continue;

                    var other = _stagedEntries[j];
                    int manhattan = Mathf.Abs(cur.Col - other.Col) + Mathf.Abs(cur.Row - other.Row);
                    if (manhattan == 1)
                    {
                        _stagedConnectedFlags[j] = true;
                        _stagedBfsQueue.Enqueue(j);
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                var e = _stagedEntries[i];
                int index = e.Row * BoardGrid.Size + e.Col;
                if (index >= 0 && index < _cellViews.Count)
                {
                    _cellViews[index].SetConnectionOutline(_stagedConnectedFlags[i]);
                }
            }
        }

        private static bool HasAdjacentCommittedTile(BoardGrid grid, int col, int row)
        {
            return (col > 0 && !grid.IsEmpty(col - 1, row))
                || (col < BoardGrid.Size - 1 && !grid.IsEmpty(col + 1, row))
                || (row > 0 && !grid.IsEmpty(col, row - 1))
                || (row < BoardGrid.Size - 1 && !grid.IsEmpty(col, row + 1));
        }

        public bool ValidateStagedWord(out PlacementValidationResult validation, out string error)
        {
            validation = null;
            error = string.Empty;

            if (_stagedEntries.Count == 0)
            {
                error = "No staged tiles to submit.";
                return false;
            }

            if (!_grids.TryGetValue(activeBoardId, out var grid))
            {
                error = $"Board {activeBoardId} not found.";
                return false;
            }

            var placements = new List<TilePlacement>(_stagedEntries.Count);
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                placements.Add(new TilePlacement(_stagedEntries[i].Col, _stagedEntries[i].Row, _stagedEntries[i].Letter));
            }

            bool allowTinyWords = MatchSession.CurrentLevel == GameLevel.Level3;
            validation = grid.ValidatePlacement(placements, Dictionary, currentCardName, isCurrentCardJoker, allowTinyWords);
            if (!validation.IsValid)
            {
                error = validation.ErrorMessage;
                NotifyInvalidAction(error);
                WordFailed?.Invoke(error);
                return false;
            }

            return true;
        }

        public bool SubmitStagedWord(out ScoreBreakdown score, out string error)
        {
            return SubmitStagedWord(saidSentence, out score, out error);
        }

        public bool SubmitStagedWord(bool didSaySentence, out ScoreBreakdown score, out string error)
        {
            if (_stagedEntries.Count == 0)
            {
                score = null;
                error = "No staged tiles to submit.";
                return false;
            }

            var placements = new List<TilePlacement>(_stagedEntries.Count);
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                placements.Add(new TilePlacement(_stagedEntries[i].Col, _stagedEntries[i].Row, _stagedEntries[i].Letter));
            }

            bool success = TryPlayWord(placements, didSaySentence, out score, out error);
            if (success)
            {
                _stagedEntries.Clear();
                if (TileRackController.Instance != null)
                {
                    TileRackController.Instance.RefillRack();
                }
            }
            else
            {
                // Revert staged tiles
                ClearStagedTiles();
            }

            return success;
        }

        public void ClearStagedTiles()
        {
            if (_stagedEntries.Count > 0)
            {
                if (TileRackController.Instance != null)
                {
                    for (int i = 0; i < _stagedEntries.Count; i++)
                    {
                        if (_stagedEntries[i].SourceRackSlot >= 0)
                        {
                            TileRackController.Instance.RestoreTileAt(_stagedEntries[i].SourceRackSlot, _stagedEntries[i].Letter);
                        }
                    }
                }
                _stagedEntries.Clear();
                UpdateGridCells(activeBoardId);
            }
        }

        public void AddCoins(int amount)
        {
            TotalCoins += amount;
            UpdateCoinDisplay();
        }

        private void UpdateCoinDisplay()
        {
            if (totalCoinText != null)
            {
                totalCoinText.text = TotalCoins.ToString();
            }
        }

        public void SetActiveCard(string cardName, int weight, bool isJoker = false)
        {
            currentCardName = cardName;
            currentCardWeight = weight;
            isCurrentCardJoker = isJoker;
        }

        private void InitializeDictionary()
        {
            if (dictionaryJsonAsset != null && Dictionary.LoadFromJsonText(dictionaryJsonAsset.text))
            {
                return;
            }

            TextAsset resourceJson = Resources.Load<TextAsset>(dictionaryResourceName);
            if (resourceJson != null && Dictionary.LoadFromJsonText(resourceJson.text))
            {
                return;
            }

            if (dictionaryCsvAsset != null)
            {
                Dictionary.LoadFromCsvText(dictionaryCsvAsset.text);
                return;
            }

            string projectPath = Path.Combine(Application.dataPath, "..", dictionaryFileName);
            if (File.Exists(projectPath))
            {
                Dictionary.LoadFromFile(projectPath);
                return;
            }

            string streamingPath = Path.Combine(Application.streamingAssetsPath, dictionaryFileName);
            if (File.Exists(streamingPath))
            {
                Dictionary.LoadFromFile(streamingPath);
            }
        }

        private void InitializeGrids()
        {
            SyncBoardRootsFromSwitcher();

            for (int id = 1; id <= 4; id++)
            {
                Transform boardGrid = TryResolveGridTransform(id);
                BoardDefinition def = boardGrid != null
                    ? BoardDefinition.FromGridTransform(id, boardGrid, 8)
                    : BoardDefinition.GetDefinition(id);
                _grids[id] = new BoardGrid(def);
            }
        }

        public BoardGrid GetBoardGrid(int boardId)
        {
            return _grids.TryGetValue(boardId, out var grid) ? grid : null;
        }

        private void SyncBoardRootsFromSwitcher()
        {
            if (boardRoots == null || boardRoots.Length != 4)
            {
                boardRoots = new GameObject[4];
            }

            if (boardViews == null || boardViews.Length != 4)
            {
                boardViews = new BoardView[4];
            }

            for (int i = 0; i < 4; i++)
            {
                if (boardRoots[i] == null && boardSwitcher != null)
                {
                    RectTransform rt = boardSwitcher.GetBoardTransform(i);
                    if (rt != null)
                    {
                        boardRoots[i] = rt.gameObject;
                    }
                }

                if (boardViews[i] == null && boardRoots[i] != null)
                {
                    boardRoots[i].TryGetComponent(out boardViews[i]);
                }
            }
        }

        private Transform TryResolveGridTransform(int boardId)
        {
            int rootIndex = boardId - 1;
            if (boardViews != null && rootIndex >= 0 && rootIndex < boardViews.Length && boardViews[rootIndex] != null)
            {
                if (boardViews[rootIndex].GridTransform != null)
                {
                    return boardViews[rootIndex].GridTransform;
                }
            }

            if (boardRoots == null || rootIndex < 0 || rootIndex >= boardRoots.Length || boardRoots[rootIndex] == null)
            {
                return null;
            }

            var root = boardRoots[rootIndex].transform;
            Transform namedGrid = BoardView.FindChildByName(root, "Grid");
            if (namedGrid != null)
            {
                return namedGrid;
            }

            if (root.childCount == BoardCoordinates.LayoutSize * BoardCoordinates.LayoutSize || root.childCount == BoardGrid.Size * BoardGrid.Size)
            {
                return root;
            }

            return null;
        }

        private void CacheAllBoardCellViews()
        {
            _cellViewsByBoard.Clear();
            for (int id = 1; id <= 4; id++)
            {
                if (!_grids.TryGetValue(id, out var grid)) continue;

                int rootIndex = id - 1;
                if (boardViews != null && rootIndex >= 0 && rootIndex < boardViews.Length && boardViews[rootIndex] != null)
                {
                    var viewList = boardViews[rootIndex].CacheCellViews(grid.Definition, OnCellViewClicked);
                    _cellViewsByBoard[id] = new List<BoardCellView>(viewList);
                    continue;
                }

                Transform targetGrid = TryResolveGridTransform(id);
                if (targetGrid == null) continue;

                var views = new List<BoardCellView>(BoardGrid.Size * BoardGrid.Size);
                int count = Mathf.Min(targetGrid.childCount, BoardGrid.Size * BoardGrid.Size);
                for (int i = 0; i < count; i++)
                {
                    Transform cell = targetGrid.GetChild(i);
                    if (!cell.TryGetComponent<BoardCellView>(out var cellView))
                    {
                        cellView = cell.gameObject.AddComponent<BoardCellView>();
                    }

                    int r = i / BoardGrid.Size;
                    int c = i % BoardGrid.Size;
                    CellType cellType = grid.Definition.GetCellType(c, r);
                    int starterBonus = cellType == CellType.Starter ? grid.Definition.StarterBonus : 0;

                    cellView.Initialize(c, r, cellType, starterBonus);
                    cellView.Clicked -= OnCellViewClicked;
                    cellView.Clicked += OnCellViewClicked;
                    views.Add(cellView);
                }

                _cellViewsByBoard[id] = views;
            }
        }

        private void OnValidate()
        {
            EnsureGridSlotArray();
            EnsureUniqueCellSlots();

            if (Application.isPlaying && activeBoardId != (int)selectedBoard)
            {
                SwitchBoard((int)selectedBoard);
            }
        }

        [ContextMenu("Populate 10x10 Grid Slots From Grid Parent")]
        public void PopulateGridSlotsFromChildren()
        {
            EnsureGridSlotArray();
            if (gridTransform == null) return;

            bool hasCoordinateFrame = gridTransform.childCount == BoardCoordinates.LayoutSize * BoardCoordinates.LayoutSize;
            for (int i = 0; i < gridSlots.Length; i++)
            {
                int sourceIndex = i;
                if (hasCoordinateFrame)
                {
                    int row = i / BoardGrid.Size;
                    int col = i % BoardGrid.Size;
                    sourceIndex = (row + BoardCoordinates.LayoutHeaderOffset) * BoardCoordinates.LayoutSize + col + BoardCoordinates.LayoutHeaderOffset;
                }

                if (sourceIndex >= gridTransform.childCount) break;
                var child = gridTransform.GetChild(sourceIndex);
                if (child.TryGetComponent<Image>(out var img))
                {
                    gridSlots[i].image = img;
                }
            }
        }

        [ContextMenu("Reset Unique Cell Slots To Default")]
        public void ResetUniqueCellSlotsToDefault()
        {
            uniqueCellSlots.Clear();
            for (int id = 1; id <= 4; id++)
            {
                BoardDefinition def = BoardDefinition.GetDefinition(id);
                BoardId boardEnum = (BoardId)id;
                string starterGlobal = BoardCoordinates.ToGlobalCoordinate(id, def.StarterCoordinate.Col, def.StarterCoordinate.Row);
                uniqueCellSlots.Add(new UniqueCellSlot(boardEnum, CellType.Starter, starterGlobal));

                foreach (var kvp in def.SpecialCells)
                {
                    string global = BoardCoordinates.ToGlobalCoordinate(id, kvp.Key.Col, kvp.Key.Row);
                    uniqueCellSlots.Add(new UniqueCellSlot(boardEnum, kvp.Value, global));
                }
            }
        }

        private void EnsureGridSlotArray()
        {
            if (gridSlots == null || gridSlots.Length != 100)
            {
                var old = gridSlots;
                gridSlots = new GridCellSlot[100];
                if (old != null)
                {
                    for (int i = 0; i < Mathf.Min(old.Length, 100); i++)
                    {
                        gridSlots[i] = old[i];
                    }
                }
            }

            for (int r = 0; r < 10; r++)
            {
                int rowNum = r + 1;
                for (int c = 0; c < 10; c++)
                {
                    char colChar = (char)('A' + c);
                    string label = $"{rowNum}{colChar}";
                    int index = r * 10 + c;
                    if (gridSlots[index] == null)
                    {
                        gridSlots[index] = new GridCellSlot(label);
                    }
                    else
                    {
                        gridSlots[index].coordinate = label;
                    }
                }
            }
        }

        private void EnsureUniqueCellSlots()
        {
            if (uniqueCellSlots == null || uniqueCellSlots.Count == 0)
            {
                ResetUniqueCellSlotsToDefault();
            }
        }

        private void CacheUIReferences()
        {
            EnsureGridSlotArray();
            EnsureUniqueCellSlots();

            _cellViews.Clear();

            bool hasCoordinateFrame = gridTransform != null && gridTransform.childCount == BoardCoordinates.LayoutSize * BoardCoordinates.LayoutSize;
            bool hasSlottedImages = false;
            for (int i = 0; i < gridSlots.Length; i++)
            {
                if (gridSlots[i] != null && gridSlots[i].image != null)
                {
                    hasSlottedImages = true;
                    break;
                }
            }

            if (hasCoordinateFrame)
            {
                CacheCoordinateFrame();
            }
            else if (hasSlottedImages)
            {
                for (int i = 0; i < gridSlots.Length; i++)
                {
                    var slot = gridSlots[i];
                    Image img = slot?.image;
                    if (img == null && gridTransform != null && i < gridTransform.childCount)
                    {
                        img = gridTransform.GetChild(i).GetComponent<Image>();
                    }

                    if (img == null) continue;

                    var go = img.gameObject;
                    if (!go.TryGetComponent<BoardCellView>(out var cellView))
                    {
                        cellView = go.AddComponent<BoardCellView>();
                    }

                    int r = i / BoardGrid.Size;
                    int c = i % BoardGrid.Size;
                    cellView.Initialize(c, r, CellType.Plain);
                    cellView.Clicked -= OnCellViewClicked;
                    cellView.Clicked += OnCellViewClicked;
                    _cellViews.Add(cellView);
                }
            }
            else if (gridTransform != null)
            {
                int childCount = gridTransform.childCount;
                    for (int i = 0; i < childCount && i < BoardGrid.Size * BoardGrid.Size; i++)
                {
                    var child = gridTransform.GetChild(i);
                    if (!child.TryGetComponent<BoardCellView>(out var cellView))
                    {
                        cellView = child.gameObject.AddComponent<BoardCellView>();
                    }

                    int r = i / BoardGrid.Size;
                    int c = i % BoardGrid.Size;
                    cellView.Initialize(c, r, CellType.Plain);
                    cellView.Clicked -= OnCellViewClicked;
                    cellView.Clicked += OnCellViewClicked;
                    _cellViews.Add(cellView);
                }
            }

            // Cache column header labels (A-J or K-T)
            if (columnCountTransform != null)
            {
                _columnLabels.Clear();
                for (int i = 0; i < columnCountTransform.childCount; i++)
                {
                    var label = columnCountTransform.GetChild(i).GetComponentInChildren<TMP_Text>(true);
                    if (label != null) _columnLabels.Add(label);
                }
            }

            // Cache row header labels (1-10 or 11-20)
            if (rowsCountTransform != null)
            {
                _rowLabels.Clear();
                for (int i = 0; i < rowsCountTransform.childCount; i++)
                {
                    var label = rowsCountTransform.GetChild(i).GetComponentInChildren<TMP_Text>(true);
                    if (label != null) _rowLabels.Add(label);
                }
            }
        }

        private void CacheCoordinateFrame()
        {
            _columnLabels.Clear();
            _rowLabels.Clear();
            for (int col = 0; col < BoardCoordinates.BoardSize; col++)
            {
                int index = col + BoardCoordinates.LayoutHeaderOffset;
                var header = gridTransform.GetChild(index);
                var label = header.GetComponentInChildren<TMP_Text>(true);
                if (label != null) _columnLabels.Add(label);
            }

            for (int row = 0; row < BoardCoordinates.BoardSize; row++)
            {
                int index = (row + BoardCoordinates.LayoutHeaderOffset) * BoardCoordinates.LayoutSize;
                var header = gridTransform.GetChild(index);
                var label = header.GetComponentInChildren<TMP_Text>(true);
                if (label != null) _rowLabels.Add(label);
            }

            for (int row = 0; row < BoardGrid.Size; row++)
            {
                for (int col = 0; col < BoardGrid.Size; col++)
                {
                    int index = (row + BoardCoordinates.LayoutHeaderOffset) * BoardCoordinates.LayoutSize + col + BoardCoordinates.LayoutHeaderOffset;
                    var cell = gridTransform.GetChild(index);
                    if (!cell.TryGetComponent<BoardCellView>(out var cellView))
                    {
                        cellView = cell.gameObject.AddComponent<BoardCellView>();
                    }

                    cellView.Initialize(col, row, CellType.Plain);
                    cellView.Clicked -= OnCellViewClicked;
                    cellView.Clicked += OnCellViewClicked;
                    _cellViews.Add(cellView);
                }
            }
        }

        private void ResolveGridParent(int boardId)
        {
            Transform resolved = TryResolveGridTransform(boardId);
            if (resolved != null)
            {
                gridTransform = resolved;
            }
        }

        private void UpdateHeaders(int boardId)
        {
            string[] cols = BoardCoordinates.GetColumnsForBoard(boardId);
            for (int i = 0; i < _columnLabels.Count && i < cols.Length; i++)
            {
                _columnLabels[i].text = cols[i];
            }

            string[] rows = BoardCoordinates.GetRowsForBoard(boardId);
            for (int i = 0; i < _rowLabels.Count && i < rows.Length; i++)
            {
                _rowLabels[i].text = rows[i];
            }
        }

        private void UpdateGridCells(int boardId)
        {
            if (!_grids.TryGetValue(boardId, out var grid)) return;

            for (int r = 0; r < BoardGrid.Size; r++)
            {
                for (int c = 0; c < BoardGrid.Size; c++)
                {
                    int index = r * BoardGrid.Size + c;
                    if (index >= _cellViews.Count) continue;

                    var cellView = _cellViews[index];
                    var cellType = grid.Definition.GetCellType(c, r);
                    int starterBonus = (cellType == CellType.Starter) ? grid.Definition.StarterBonus : 0;

                    cellView.Initialize(c, r, cellType, starterBonus);

                    var uniqueSlot = FindUniqueSlot(boardId, c, r);
                    if (uniqueSlot != null && uniqueSlot.image != null)
                    {
                        cellView.SetCustomImage(uniqueSlot.image);
                    }

                    char placedLetter = grid.GetLetter(c, r);
                    if (placedLetter != ' ')
                    {
                        cellView.SetTile(placedLetter, TileValues.GetLetterScore(placedLetter));
                        if (boardId == playerBoardId && _activeHelperCells.Contains(new BoardCoordinate(c, r)))
                        {
                            cellView.StartHelperBlink();
                        }
                    }
                }
            }
        }

        public UniqueCellSlot FindUniqueSlot(int boardId, int col, int row)
        {
            string global = BoardCoordinates.ToGlobalCoordinate(boardId, col, row);
            var boardEnum = (BoardId)boardId;
            for (int i = 0; i < uniqueCellSlots.Count; i++)
            {
                if (uniqueCellSlots[i].board == boardEnum &&
                    string.Equals(uniqueCellSlots[i].coordinate, global, StringComparison.OrdinalIgnoreCase))
                {
                    return uniqueCellSlots[i];
                }
            }
            return null;
        }

        private void OnCellViewClicked(BoardCellView cellView)
        {
            if (IsVisitorHelpActive && _hasStagedVisitorTile
                && activeBoardId == _visitorTileBoardId
                && cellView.Col == _visitorTileCol
                && cellView.Row == _visitorTileRow)
            {
                DiscardBoardTile(_visitorTileBoardId, _visitorTileCol, _visitorTileRow);
                if (TileRackController.Instance != null && _visitorTileRackSlot >= 0)
                {
                    TileRackController.Instance.RestoreTileAt(_visitorTileRackSlot, _visitorTileLetter);
                }
                _hasStagedVisitorTile = false;
                return;
            }

            if (activeBoardId == playerBoardId)
            {
                var coord = new BoardCoordinate(cellView.Col, cellView.Row);
                if (_activeHelperCells.Remove(coord) && _grids.TryGetValue(playerBoardId, out var grid))
                {
                    grid.RemoveHelperTile(cellView.Col, cellView.Row);
                    cellView.StopHelperBlink();
                    var cellType = grid.Definition.GetCellType(cellView.Col, cellView.Row);
                    int starterBonus = (cellType == CellType.Starter) ? grid.Definition.StarterBonus : 0;
                    cellView.Initialize(cellView.Col, cellView.Row, cellType, starterBonus);
                    var uniqueSlot = FindUniqueSlot(playerBoardId, cellView.Col, cellView.Row);
                    if (uniqueSlot != null && uniqueSlot.image != null)
                    {
                        cellView.SetCustomImage(uniqueSlot.image);
                    }
                    return;
                }
            }

            // If clicking an already staged tile on this cell, unstage it back to rack
            for (int i = 0; i < _stagedEntries.Count; i++)
            {
                if (_stagedEntries[i].Col == cellView.Col && _stagedEntries[i].Row == cellView.Row)
                {
                    UnstageTileAt(cellView.Col, cellView.Row);
                    return;
                }
            }

            // If a tile is currently selected in the rack and this cell is empty, stage it
            if (TileRackController.Instance != null && TileRackController.Instance.SelectedSlotIndex >= 0)
            {
                char letter = TileRackController.Instance.SelectedLetter;
                int slot = TileRackController.Instance.SelectedSlotIndex;
                if (letter != ' ' && cellView.CurrentLetter == ' ')
                {
                    StageTileFromRack(cellView.Col, cellView.Row, letter, slot);
                }
            }
        }
    }
}
