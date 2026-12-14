using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Forest.GameSystem;

namespace Forest.Board
{
    [DisallowMultipleComponent]
    public sealed class TileRackController : MonoBehaviour
    {
        public static TileRackController Instance { get; private set; }

        [Header("Capacity")]
        [Tooltip("The rulebook uses 8 letter tiles per rack.")]
        [Range(1, 8)]
        [SerializeField] private int rackCapacity = 8;

        [Header("Rack Container & Prefabs")]
        [Tooltip("Shared rack container; populated at runtime using tilePrefab or opponentTilePrefab.")]
        [SerializeField] private Transform rackContentTransform;
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject opponentTilePrefab;
        [SerializeField] private bool hideOpponentLetters = true;

        [Header("Drag Settings")]
        [SerializeField] private float dragYOffset = 90f;

        public const int MaxRackTiles = 8;
        public int Capacity => rackCapacity;
        public GameObject TilePrefab => tilePrefab;
        public int ActiveRackPlayerIndex { get; private set; }
        public int LocalPlayerIndex { get; private set; }

        private readonly List<RackSlotView> _slots = new(MaxRackTiles);
        private readonly List<char> _rackLetters = new(MaxRackTiles);
        private readonly Dictionary<int, List<char>> _opponentRacks = new();

        private int _selectedSlotIndex = -1;
        private bool _showingOpponentPrefab;

        public int SelectedSlotIndex => _selectedSlotIndex;
        public char SelectedLetter => (_selectedSlotIndex >= 0 && _selectedSlotIndex < _rackLetters.Count && ActiveRackPlayerIndex == LocalPlayerIndex)
            ? _rackLetters[_selectedSlotIndex]
            : ' ';

        public TileBag Bag { get; private set; }

        public event Action<int, char> TileSelected;
        public event Action<int> BagCountChanged;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Bag ??= new TileBag();
            rackCapacity = MaxRackTiles;
            LocalPlayerIndex = MatchSession.HasActiveMatch && MatchSession.GetLocalPlayer() != null
                ? MatchSession.GetLocalPlayer().boardIndex
                : 0;
            ActiveRackPlayerIndex = LocalPlayerIndex;

            RebuildRackViews(useOpponentPrefab: false);
        }

        private void Start()
        {
            if (_rackLetters.Count == 0)
            {
                DealRandomRack();
            }

            int playerCount = MatchSession.HasActiveMatch ? Mathf.Clamp(MatchSession.Players.Count, 1, 4) : 2;
            for (int i = 0; i < playerCount; i++)
            {
                if (i != LocalPlayerIndex && !_opponentRacks.ContainsKey(i))
                {
                    DealOpponentRack(i);
                }
            }
        }

        public void ShowRackForPlayer(int playerIndex)
        {
            if (playerIndex < 0) return;

            ActiveRackPlayerIndex = playerIndex;
            bool isOpponent = playerIndex != LocalPlayerIndex;
            if (isOpponent && !_opponentRacks.ContainsKey(playerIndex))
            {
                DealOpponentRack(playerIndex);
            }

            bool needOpponentPrefab = isOpponent && opponentTilePrefab != null;
            if (needOpponentPrefab != _showingOpponentPrefab)
            {
                RebuildRackViews(needOpponentPrefab);
            }

            _selectedSlotIndex = -1;
            RefreshUI();
        }

        public void SetRack(IReadOnlyList<char> letters)
        {
            _rackLetters.Clear();
            for (int i = 0; i < letters.Count && i < rackCapacity; i++)
            {
                _rackLetters.Add(char.ToUpperInvariant(letters[i]));
            }
            _selectedSlotIndex = -1;
            RefreshUI();
        }

        public char GetLetterAt(int slotIndex)
        {
            return (slotIndex >= 0 && slotIndex < _rackLetters.Count) ? _rackLetters[slotIndex] : ' ';
        }

        public void GetLocalRackLetters(List<char> buffer)
        {
            if (buffer == null) return;
            buffer.Clear();
            for (int i = 0; i < _rackLetters.Count; i++)
            {
                char c = _rackLetters[i];
                if (c != ' ')
                {
                    buffer.Add(c);
                }
            }
        }

        public void GetOpponentRackLetters(int playerIndex, List<char> buffer)
        {
            if (buffer == null) return;
            buffer.Clear();
            if (!_opponentRacks.TryGetValue(playerIndex, out var opp)) return;

            for (int i = 0; i < opp.Count; i++)
            {
                char c = opp[i];
                if (c != ' ')
                {
                    buffer.Add(c);
                }
            }
        }

        public bool TryConsumeOpponentTile(int playerIndex, char letter)
        {
            if (!_opponentRacks.TryGetValue(playerIndex, out var opp)) return false;

            char upper = char.ToUpperInvariant(letter);
            for (int i = 0; i < opp.Count; i++)
            {
                if (opp[i] == upper)
                {
                    opp[i] = ' ';
                    if (ActiveRackPlayerIndex == playerIndex)
                    {
                        RefreshUI();
                    }
                    return true;
                }
            }
            return false;
        }

        public void SwapOpponentTiles(int playerIndex, int count)
        {
            if (count <= 0 || !_opponentRacks.TryGetValue(playerIndex, out var opp) || opp.Count == 0)
            {
                return;
            }

            int swapped = 0;
            for (int i = 0; i < opp.Count && swapped < count; i++)
            {
                if (opp[i] != ' ')
                {
                    Bag.ReturnTile(opp[i]);
                    opp[i] = Bag.Draw();
                    swapped++;
                }
            }

            if (swapped > 0)
            {
                if (ActiveRackPlayerIndex == playerIndex)
                {
                    RefreshUI();
                }
                BagCountChanged?.Invoke(Bag.RemainingCount);
            }
        }

        public bool SwapLocalTiles(int slotIndexA, int slotIndexB)
        {
            if (slotIndexA == slotIndexB) return false;
            if (slotIndexA < 0 || slotIndexA >= _rackLetters.Count) return false;
            if (slotIndexB < 0 || slotIndexB >= _rackLetters.Count) return false;
            if (_rackLetters[slotIndexA] == ' ' || _rackLetters[slotIndexB] == ' ') return false;

            char oldA = _rackLetters[slotIndexA];
            char oldB = _rackLetters[slotIndexB];
            Bag.ReturnTile(oldA);
            Bag.ReturnTile(oldB);

            _rackLetters[slotIndexA] = Bag.Draw();
            _rackLetters[slotIndexB] = Bag.Draw();
            _selectedSlotIndex = -1;

            RefreshUI();
            BagCountChanged?.Invoke(Bag.RemainingCount);
            return true;
        }

        public bool SwapLocalTileWithSpecific(int slotIndex, char marketLetter)
        {
            if (slotIndex < 0 || slotIndex >= _rackLetters.Count || _rackLetters[slotIndex] == ' ')
            {
                return false;
            }

            char upper = char.ToUpperInvariant(marketLetter);
            if (!Bag.TryTakeSpecific(upper))
            {
                return false;
            }

            char oldTile = _rackLetters[slotIndex];
            Bag.ReturnTile(oldTile);
            _rackLetters[slotIndex] = upper;
            _selectedSlotIndex = -1;

            RefreshUI();
            BagCountChanged?.Invoke(Bag.RemainingCount);
            return true;
        }

        public void ConsumeTileAt(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < _rackLetters.Count)
            {
                _rackLetters[slotIndex] = ' ';
                _selectedSlotIndex = -1;
                RefreshUI();
            }
        }

        public void RestoreTileAt(int slotIndex, char letter, bool revealImmediately = true)
        {
            if (slotIndex >= 0 && slotIndex < _rackLetters.Count && _rackLetters[slotIndex] == ' ')
            {
                _rackLetters[slotIndex] = char.ToUpperInvariant(letter);
                RefreshUI();
                if (!revealImmediately)
                {
                    SetSlotAlpha(slotIndex, 0f);
                }
            }
        }

        public void SetSlotAlpha(int slotIndex, float alpha)
        {
            if (slotIndex >= 0 && slotIndex < _slots.Count && _slots[slotIndex] != null)
            {
                if (!_slots[slotIndex].TryGetComponent<CanvasGroup>(out var cg))
                {
                    cg = _slots[slotIndex].gameObject.AddComponent<CanvasGroup>();
                }
                cg.alpha = alpha;
            }
        }

        public RectTransform GetSlotRectTransform(int slotIndex)
        {
            return (slotIndex >= 0 && slotIndex < _slots.Count && _slots[slotIndex] != null)
                ? _slots[slotIndex].transform as RectTransform
                : null;
        }

        public bool IsScreenPointOverRack(Vector2 screenPos, Camera uiCamera)
        {
            RectTransform target = rackContentTransform != null
                ? (rackContentTransform.parent as RectTransform ?? rackContentTransform as RectTransform)
                : transform as RectTransform;
            return target != null && RectTransformUtility.RectangleContainsScreenPoint(target, screenPos, uiCamera);
        }

        public void RefillRack()
        {
            for (int i = 0; i < _rackLetters.Count && i < rackCapacity; i++)
            {
                if (_rackLetters[i] == ' ')
                {
                    _rackLetters[i] = Bag.Draw();
                }
            }

            while (_rackLetters.Count < rackCapacity)
            {
                _rackLetters.Add(Bag.Draw());
            }

            RefreshUI();
            BagCountChanged?.Invoke(Bag.RemainingCount);
        }

        public void DealRandomRack()
        {
            _rackLetters.Clear();
            for (int i = 0; i < rackCapacity; i++)
            {
                _rackLetters.Add(Bag.Draw());
            }
            _selectedSlotIndex = -1;
            RefreshUI();
            BagCountChanged?.Invoke(Bag.RemainingCount);
        }

        public void DealOpponentRack(int playerIndex)
        {
            if (!_opponentRacks.TryGetValue(playerIndex, out var list))
            {
                list = new List<char>(rackCapacity);
                _opponentRacks[playerIndex] = list;
            }
            list.Clear();
            for (int i = 0; i < rackCapacity; i++)
            {
                list.Add(Bag.Draw());
            }
            if (ActiveRackPlayerIndex == playerIndex)
            {
                RefreshUI();
            }
            BagCountChanged?.Invoke(Bag.RemainingCount);
        }

        public void RefillOpponentRack(int playerIndex)
        {
            if (!_opponentRacks.TryGetValue(playerIndex, out var list))
            {
                DealOpponentRack(playerIndex);
                return;
            }

            for (int i = 0; i < list.Count && i < rackCapacity; i++)
            {
                if (list[i] == ' ')
                {
                    list[i] = Bag.Draw();
                }
            }

            while (list.Count < rackCapacity)
            {
                list.Add(Bag.Draw());
            }

            if (ActiveRackPlayerIndex == playerIndex)
            {
                RefreshUI();
            }
            BagCountChanged?.Invoke(Bag.RemainingCount);
        }

        public char GetOpponentLetterAt(int playerIndex, int slotIndex)
        {
            return _opponentRacks.TryGetValue(playerIndex, out var list) && slotIndex >= 0 && slotIndex < list.Count
                ? list[slotIndex]
                : ' ';
        }

        public void ReturnTileToBag(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < _rackLetters.Count && _rackLetters[slotIndex] != ' ')
            {
                Bag.ReturnTile(_rackLetters[slotIndex]);
                _rackLetters[slotIndex] = ' ';
                _selectedSlotIndex = -1;
                RefreshUI();
                BagCountChanged?.Invoke(Bag.RemainingCount);
            }
        }

        public void SelectSlot(int index)
        {
            if (ActiveRackPlayerIndex != LocalPlayerIndex)
            {
                _selectedSlotIndex = -1;
                return;
            }

            if (index < 0 || index >= _rackLetters.Count || _rackLetters[index] == ' ')
            {
                _selectedSlotIndex = -1;
            }
            else
            {
                _selectedSlotIndex = (_selectedSlotIndex == index) ? -1 : index;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].SetSelected(i == _selectedSlotIndex);
            }

            TileSelected?.Invoke(_selectedSlotIndex, SelectedLetter);
        }

        private void RebuildRackViews(bool useOpponentPrefab)
        {
            _slots.Clear();
            _showingOpponentPrefab = useOpponentPrefab;

            if (rackContentTransform == null) return;

            GameObject prefabToUse = (useOpponentPrefab && opponentTilePrefab != null) ? opponentTilePrefab : tilePrefab;
            if (prefabToUse != null)
            {
                for (int i = rackContentTransform.childCount - 1; i >= 0; i--)
                {
                    Destroy(rackContentTransform.GetChild(i).gameObject);
                }

                for (int i = 0; i < MaxRackTiles; i++)
                {
                    Instantiate(prefabToUse, rackContentTransform, false);
                }
            }

            for (int i = 0; i < rackContentTransform.childCount && i < MaxRackTiles; i++)
            {
                var slotObj = rackContentTransform.GetChild(i).gameObject;
                if (!slotObj.TryGetComponent<RackSlotView>(out var slotView))
                {
                    slotView = slotObj.AddComponent<RackSlotView>();
                }
                int slotIndex = i;
                slotView.Initialize(slotIndex, () => SelectSlot(slotIndex));
                if (!slotObj.TryGetComponent<RackTileDragHandler>(out var dragHandler))
                {
                    dragHandler = slotObj.AddComponent<RackTileDragHandler>();
                }
                dragHandler.Configure(slotIndex, dragYOffset);
                _slots.Add(slotView);
            }

            UpdateSlotVisibility();
        }

        private void UpdateSlotVisibility()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(i < rackCapacity);
            }
        }

        private void RefreshUI()
        {
            bool isOpponent = ActiveRackPlayerIndex != LocalPlayerIndex;
            List<char> activeList = isOpponent && _opponentRacks.TryGetValue(ActiveRackPlayerIndex, out var opp)
                ? opp
                : _rackLetters;

            for (int i = 0; i < _slots.Count; i++)
            {
                char letter = (i < activeList.Count) ? activeList[i] : ' ';
                bool hasTile = i < rackCapacity && letter != ' ';
                _slots[i].gameObject.SetActive(hasTile);
                if (!hasTile) continue;

                int points = TileValues.GetLetterScore(letter);
                _slots[i].SetTile(letter, points);
                _slots[i].SetFaceVisible(!isOpponent || !hideOpponentLetters);
                _slots[i].SetSelected(!isOpponent && i == _selectedSlotIndex);
            }
        }
    }

    [DisallowMultipleComponent]
    public sealed class RackSlotView : MonoBehaviour
    {
        [SerializeField] private LetterTileView letterTileView;
        [SerializeField] private TMP_Text letterText;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private Graphic backgroundGraphic;
        [SerializeField] private Button button;

        private Color _normalColor = Color.white;
        private Color _selectedColor = new Color(1f, 0.9f, 0.4f, 1f);

        public void Initialize(int index, Action onClick)
        {
            if (letterTileView == null)
            {
                letterTileView = GetComponentInChildren<LetterTileView>(true);
            }

            if (letterText == null)
            {
                var trans = transform.Find("Letter");
                if (trans != null) letterText = trans.GetComponent<TMP_Text>();
            }

            if (numberText == null)
            {
                var trans = transform.Find("Weight") ?? transform.Find("Number");
                if (trans != null) numberText = trans.GetComponent<TMP_Text>();
            }

            if (backgroundGraphic == null)
            {
                backgroundGraphic = GetComponent<Graphic>();
            }

            if (backgroundGraphic != null)
            {
                _normalColor = backgroundGraphic.color;
            }

            if (button == null)
            {
                button = GetComponent<Button>();
                if (button == null) button = gameObject.AddComponent<Button>();
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
            transform.localScale = Vector3.one * 0.9f;
        }

        public void SetTile(char letter, int points)
        {
            if (letterTileView != null)
            {
                letterTileView.SetLetter(letter);
                return;
            }

            bool hasLetter = letter != ' ';
            if (letterText != null)
            {
                letterText.text = hasLetter ? letter.ToString() : string.Empty;
            }

            if (numberText != null)
            {
                numberText.text = hasLetter ? points.ToString() : string.Empty;
            }
        }

        public void SetFaceVisible(bool isVisible)
        {
            if (letterTileView != null)
            {
                letterTileView.SetFaceVisible(isVisible);
                return;
            }

            if (letterText != null) letterText.gameObject.SetActive(isVisible);
            if (numberText != null) numberText.gameObject.SetActive(isVisible);
        }

        public void SetSelected(bool isSelected)
        {
            transform.localScale = isSelected ? Vector3.one : (Vector3.one * 0.9f);
            if (backgroundGraphic != null)
            {
                backgroundGraphic.color = isSelected ? _selectedColor : _normalColor;
            }
        }
    }
}
