using System.Collections.Generic;
using DG.Tweening;
using Forest.Board;
using Forest.GameSystem;
using MPUIKIT;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class RescueController : MonoBehaviour
    {
        private const int MaxSwapsPerPhase = 2;

        [Header("References")]
        [SerializeField] private Button rescueButton;
        [SerializeField] private GameObject rescueFrameRoot;
        [SerializeField] private Button swapButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Transform marketTilesContainer;
        [SerializeField] private Transform playerTilesContainer;
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private int maxMarketTiles = 20;
        [SerializeField] private BoardNotifier boardNotifier;
        [SerializeField] private float animDuration = 0.2f;
        [SerializeField] private Color selectedOutlineColor = new Color(0.24f, 0.78f, 0.24f, 1f);
        [SerializeField] private float selectedOutlineWidth = 4f;

        private readonly List<char> _marketLetters = new List<char>(24);
        private readonly List<char> _localLetters = new List<char>(TileRackController.MaxRackTiles);

        private CanvasGroup _canvasGroup;
        private Sequence _popSequence;
        private int _selectedMarketSlot = -1;
        private int _selectedPlayerSlot = -1;
        private int _swapsInShelter;
        private int _swapsAfterShelter;

        private void Awake()
        {
            ResolveReferences();
            BindListeners();
            if (rescueFrameRoot != null)
            {
                rescueFrameRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            MatchSession.OnLevelChanged += HandleLevelChanged;
            RefreshRescueButtonVisibility();
        }

        private void Start()
        {
            RefreshRescueButtonVisibility();
        }

        private void OnDisable()
        {
            MatchSession.OnLevelChanged -= HandleLevelChanged;
        }

        private void OnDestroy()
        {
            _popSequence?.Kill();
            if (rescueButton != null) rescueButton.onClick.RemoveListener(OpenRescueFrame);
            if (swapButton != null) swapButton.onClick.RemoveListener(HandleSwapClicked);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseRescueFrame);
        }

        private void HandleLevelChanged(GameLevel level)
        {
            RefreshRescueButtonVisibility();
        }

        private void RefreshRescueButtonVisibility()
        {
            if (FindFirstObjectByType<LevelButtonSectionSwitcher>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            if (rescueButton == null) return;
            bool isLevel3 = MatchSession.CurrentLevel == GameLevel.Level3;
            if (rescueButton.gameObject != gameObject)
            {
                rescueButton.gameObject.SetActive(isLevel3);
            }
        }

        public void OpenRescueFrame()
        {
            if (MatchSession.CurrentLevel != GameLevel.Level3) return;

            if (!CanUseRescue(out string error))
            {
                if (boardNotifier != null && !string.IsNullOrEmpty(error))
                {
                    boardNotifier.Show(error);
                }
                return;
            }

            ResolveReferences();
            if (rescueFrameRoot == null) return;

            _selectedMarketSlot = -1;
            _selectedPlayerSlot = -1;
            PopulateMarketTiles();
            PopulatePlayerTiles();
            UpdateSwapButtonState();

            rescueFrameRoot.SetActive(true);
            if (_canvasGroup == null && !rescueFrameRoot.TryGetComponent(out _canvasGroup))
            {
                _canvasGroup = rescueFrameRoot.AddComponent<CanvasGroup>();
            }

            _popSequence?.Kill();
            _canvasGroup.alpha = 0f;
            rescueFrameRoot.transform.localScale = Vector3.one * 0.9f;

            _popSequence = DOTween.Sequence().SetUpdate(true);
            _popSequence.Join(_canvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutCubic));
            _popSequence.Join(rescueFrameRoot.transform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack));
        }

        public void CloseRescueFrame()
        {
            if (rescueFrameRoot == null || !rescueFrameRoot.activeSelf) return;

            _popSequence?.Kill();
            if (_canvasGroup == null) rescueFrameRoot.TryGetComponent(out _canvasGroup);

            _popSequence = DOTween.Sequence().SetUpdate(true);
            if (_canvasGroup != null)
            {
                _popSequence.Join(_canvasGroup.DOFade(0f, animDuration * 0.75f).SetEase(Ease.InQuad));
            }
            _popSequence.Join(rescueFrameRoot.transform.DOScale(Vector3.one * 0.9f, animDuration * 0.75f).SetEase(Ease.InBack));
            _popSequence.OnComplete(() =>
            {
                if (rescueFrameRoot != null) rescueFrameRoot.SetActive(false);
                rescueFrameRoot.transform.localScale = Vector3.one;
                if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            });
        }

        private bool CanUseRescue(out string error)
        {
            error = string.Empty;
            if (GameManager.Instance == null) return true;

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            int localIdx = local != null ? local.boardIndex : 0;
            bool inShelter = GameManager.Instance.IsPlayerInShelter(localIdx);

            if (inShelter && _swapsInShelter >= MaxSwapsPerPhase)
            {
                error = "You rescued 2 tiles already in your first 5 cards.";
                return false;
            }
            if (!inShelter && _swapsAfterShelter >= MaxSwapsPerPhase)
            {
                error = "You rescued 2 tiles already in your last 3 cards.";
                return false;
            }
            return true;
        }

        private void PopulateMarketTiles()
        {
            if (marketTilesContainer == null || TileRackController.Instance == null || TileRackController.Instance.Bag == null)
            {
                return;
            }

            int targetCount = marketTilesContainer.childCount > 0
                ? Mathf.Max(marketTilesContainer.childCount, maxMarketTiles)
                : maxMarketTiles;
            TileRackController.Instance.Bag.GetTileSample(_marketLetters, targetCount);
            PopulateTileContainer(marketTilesContainer, _marketLetters, isMarket: true);
        }

        private void PopulatePlayerTiles()
        {
            if (playerTilesContainer == null || TileRackController.Instance == null) return;

            _localLetters.Clear();
            for (int i = 0; i < TileRackController.MaxRackTiles; i++)
            {
                _localLetters.Add(TileRackController.Instance.GetLetterAt(i));
            }

            PopulateTileContainer(playerTilesContainer, _localLetters, isMarket: false);
        }

        private void PopulateTileContainer(Transform container, List<char> letters, bool isMarket)
        {
            GameObject prefab = tilePrefab != null
                ? tilePrefab
                : (TileRackController.Instance != null ? TileRackController.Instance.TilePrefab : null);

            if (prefab == null && container.childCount > 0)
            {
                prefab = container.GetChild(0).gameObject;
            }

            while (container.childCount < letters.Count && prefab != null)
            {
                Instantiate(prefab, container, false);
            }

            for (int i = 0; i < container.childCount; i++)
            {
                Transform child = container.GetChild(i);
                bool hasTile = i < letters.Count && letters[i] != ' ';
                child.gameObject.SetActive(hasTile);
                if (!hasTile) continue;

                char letter = letters[i];
                if (child.TryGetComponent<LetterTileView>(out var ltv))
                {
                    ltv.SetLetter(letter);
                }
                else
                {
                    TMP_Text[] texts = child.GetComponentsInChildren<TMP_Text>(true);
                    if (texts.Length > 0) texts[0].text = letter.ToString();
                    if (texts.Length > 1) texts[1].text = TileValues.GetLetterScore(letter).ToString();
                }

                if (!child.TryGetComponent<Button>(out Button btn))
                {
                    btn = child.gameObject.AddComponent<Button>();
                }
                int capturedIdx = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    if (isMarket) SelectMarketTile(capturedIdx);
                    else SelectPlayerTile(capturedIdx);
                });
                child.localScale = Vector3.one * (isMarket ? 1f : 0.9f);
                ApplySelectionOutline(child, false);
            }
        }

        private void SelectMarketTile(int index)
        {
            _selectedMarketSlot = (_selectedMarketSlot == index) ? -1 : index;
            RefreshContainerHighlight(marketTilesContainer, _selectedMarketSlot, 1f, 1.12f);
            UpdateSwapButtonState();
        }

        private void SelectPlayerTile(int index)
        {
            _selectedPlayerSlot = (_selectedPlayerSlot == index) ? -1 : index;
            RefreshContainerHighlight(playerTilesContainer, _selectedPlayerSlot, 0.9f, 1f);
            UpdateSwapButtonState();
        }

        private void RefreshContainerHighlight(Transform container, int selectedIndex, float defaultScale, float selectedScale)
        {
            if (container == null) return;
            for (int i = 0; i < container.childCount; i++)
            {
                Transform child = container.GetChild(i);
                if (!child.gameObject.activeSelf) continue;
                bool selected = i == selectedIndex;
                child.DOScale(selected ? selectedScale : defaultScale, 0.12f).SetUpdate(true);
                ApplySelectionOutline(child, selected);
            }
        }

        private void ApplySelectionOutline(Transform tileTransform, bool selected)
        {
            MPImage mp = tileTransform.GetComponentInChildren<MPImage>(true);
            if (mp != null)
            {
                mp.OutlineColor = selectedOutlineColor;
                mp.OutlineWidth = selected ? selectedOutlineWidth : 0f;
                return;
            }

            Outline outline = tileTransform.GetComponent<Outline>();
            if (outline == null && selected)
            {
                outline = tileTransform.gameObject.AddComponent<Outline>();
            }
            if (outline != null)
            {
                outline.enabled = selected;
                outline.effectColor = selectedOutlineColor;
                outline.effectDistance = new Vector2(selectedOutlineWidth, -selectedOutlineWidth);
            }
        }

        private void UpdateSwapButtonState()
        {
            if (swapButton != null)
            {
                swapButton.interactable = _selectedMarketSlot >= 0
                    && _selectedMarketSlot < _marketLetters.Count
                    && _selectedPlayerSlot >= 0
                    && CanUseRescue(out _);
            }
        }

        private void HandleSwapClicked()
        {
            if (_selectedMarketSlot < 0 || _selectedMarketSlot >= _marketLetters.Count || _selectedPlayerSlot < 0) return;
            if (TileRackController.Instance == null) return;

            if (!CanUseRescue(out string error))
            {
                if (boardNotifier != null && !string.IsNullOrEmpty(error)) boardNotifier.Show(error);
                return;
            }

            char marketLetter = _marketLetters[_selectedMarketSlot];
            if (TileRackController.Instance.SwapLocalTileWithSpecific(_selectedPlayerSlot, marketLetter))
            {
                if (GameManager.Instance != null)
                {
                    MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                    int localIdx = local != null ? local.boardIndex : 0;
                    if (GameManager.Instance.IsPlayerInShelter(localIdx)) _swapsInShelter++;
                    else _swapsAfterShelter++;
                }

                _selectedMarketSlot = -1;
                _selectedPlayerSlot = -1;

                if (!CanUseRescue(out _))
                {
                    CloseRescueFrame();
                    if (boardNotifier != null) boardNotifier.Show("Rescue done! Great job!");
                }
                else
                {
                    PopulateMarketTiles();
                    PopulatePlayerTiles();
                    UpdateSwapButtonState();
                }
            }
        }

        private void BindListeners()
        {
            if (rescueButton != null)
            {
                rescueButton.onClick.RemoveListener(OpenRescueFrame);
                rescueButton.onClick.AddListener(OpenRescueFrame);
            }
            if (swapButton != null)
            {
                swapButton.onClick.RemoveListener(HandleSwapClicked);
                swapButton.onClick.AddListener(HandleSwapClicked);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseRescueFrame);
                closeButton.onClick.AddListener(CloseRescueFrame);
            }
        }

        private void ResolveReferences()
        {
            if (rescueButton == null)
            {
                Transform t = FindSceneObjectByName("Rescue");
                if (t != null) rescueButton = t.GetComponentInChildren<Button>(true);
            }
            if (rescueFrameRoot == null)
            {
                Transform t = FindSceneObjectByName("Rescue Frame");
                if (t != null) rescueFrameRoot = t.gameObject;
            }
            if (rescueFrameRoot != null)
            {
                if (swapButton == null)
                {
                    Transform t = FindDescendant(rescueFrameRoot.transform, "Swap Button");
                    if (t != null) swapButton = t.GetComponentInChildren<Button>(true);
                }
                if (closeButton == null)
                {
                    Transform t = FindDescendant(rescueFrameRoot.transform, "Close");
                    if (t != null) closeButton = t.GetComponentInChildren<Button>(true);
                }
            }
            if (boardNotifier == null)
            {
                boardNotifier = FindFirstObjectByType<BoardNotifier>(FindObjectsInactive.Include);
            }
        }

        private static Transform FindSceneObjectByName(string objectName)
        {
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == objectName) return all[i];
            }
            return null;
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendant(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
