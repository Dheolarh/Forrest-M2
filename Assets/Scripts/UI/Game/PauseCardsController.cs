using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Forest.Board;
using Forest.GameSystem;
using Forest.GameSystem.Cards;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class PauseCardsController : MonoBehaviour
    {
        private const int TotalGridSlots = 8;

        [Header("Grid & Prefabs")]
        [SerializeField] private Transform cardGridParent;
        [SerializeField] private PictureCardSlotView cardSlotPrefab;
        [SerializeField] private Button addCardSlotPrefab;
        [SerializeField] private Sprite cardBackSprite;

        [Header("Active / Selected Card Highlight")]
        [SerializeField] [Range(1.05f, 1.3f)] private float selectedScale = 1.15f;
        [SerializeField] private float selectedOutlineWidth = 4f;
        [SerializeField] private Color selectedOutlineColor = new Color(0.24f, 0.78f, 0.24f, 1f);

        [Header("Level-Gated Buttons (Hidden in Level 1 & 2)")]
        [SerializeField] private GameObject[] level3OnlyButtons;
        [SerializeField] private Button holdCardButton;
        [SerializeField] private Button discardCardButton;
        [SerializeField] private CardMarketController cardMarket;
        [SerializeField] private BoardNotifier boardNotifier;

        [Header("Selected Card Inspect")]
        [SerializeField] private SelectedCardPanelController selectedCardPanel;

        [Header("Pause Frame Open / Close")]
        [SerializeField] private GameObject pauseFrameRoot;
        [SerializeField] private CanvasGroup pauseCanvasGroup;
        [SerializeField] private RectTransform pausePanelTransform;
        [SerializeField] private Button openPauseButton;
        [SerializeField] private Button closePauseButton;
        [SerializeField] private bool openOnGameStart = true;
        [SerializeField] private float frameAnimDuration = 0.2f;

        private readonly List<PictureCardSlotView> spawnedCardSlots = new List<PictureCardSlotView>(TotalGridSlots);
        private readonly List<Button> spawnedEmptySlots = new List<Button>(TotalGridSlots);
        private readonly Dictionary<PictureCardDefinition, Vector3> previousCardPositions = new Dictionary<PictureCardDefinition, Vector3>(TotalGridSlots);
        private bool clearedInitialChildren;
        private bool hasBoundOnce;
        private Tween frameFadeTween;
        private Tween frameScaleTween;

        public event Action<int> OnEmptySlotClicked;

        private void Awake()
        {
            if (openPauseButton != null)
            {
                openPauseButton.onClick.AddListener(OpenPauseFrame);
            }

            if (closePauseButton != null)
            {
                closePauseButton.onClick.AddListener(ClosePauseFrame);
            }

            ResolveLevel3Actions();
        }

        private void OnEnable()
        {
            SubscribeToGameManager();
            SubscribeToBoardManager();
            RefreshLevelButtons();
            RefreshGrid();
        }

        private void Start()
        {
            GameObject root = pauseFrameRoot != null ? pauseFrameRoot : gameObject;

            if (openOnGameStart && SceneCurtainController.Instance != null && SceneCurtainController.Instance.IsTransitioning)
            {
                root.SetActive(false);
                SceneCurtainController.Instance.OnCurtainOpened -= HandleCurtainOpened;
                SceneCurtainController.Instance.OnCurtainOpened += HandleCurtainOpened;
            }
            else
            {
                root.SetActive(openOnGameStart);
            }

            SubscribeToGameManager();
            SubscribeToBoardManager();
            RefreshLevelButtons();
            RefreshGrid();
        }

        private void HandleCurtainOpened()
        {
            if (SceneCurtainController.Instance != null)
            {
                SceneCurtainController.Instance.OnCurtainOpened -= HandleCurtainOpened;
            }
            OpenPauseFrame();
        }

        private void OnDestroy()
        {
            if (SceneCurtainController.Instance != null)
            {
                SceneCurtainController.Instance.OnCurtainOpened -= HandleCurtainOpened;
            }
            KillFrameTweens();
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.CardFinished -= HandleBoardCardFinished;
            }
            if (openPauseButton != null)
            {
                openPauseButton.onClick.RemoveListener(OpenPauseFrame);
            }

            if (closePauseButton != null)
            {
                closePauseButton.onClick.RemoveListener(ClosePauseFrame);
            }
            if (holdCardButton != null) holdCardButton.onClick.RemoveListener(HandleHoldClicked);
            if (discardCardButton != null) discardCardButton.onClick.RemoveListener(HandleDiscardClicked);
        }

        public void OpenPauseFrame()
        {
            GameObject root = pauseFrameRoot != null ? pauseFrameRoot : gameObject;
            if (root.activeSelf)
            {
                return;
            }

            root.SetActive(true);
            KillFrameTweens();

            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 0f;
                pauseCanvasGroup.interactable = true;
                pauseCanvasGroup.blocksRaycasts = true;
                frameFadeTween = pauseCanvasGroup.DOFade(1f, frameAnimDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            }

            if (pausePanelTransform != null)
            {
                pausePanelTransform.localScale = Vector3.one * 0.9f;
                frameScaleTween = pausePanelTransform.DOScale(Vector3.one, frameAnimDuration).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        public void ClosePauseFrame()
        {
            KillFrameTweens();
            GameObject root = pauseFrameRoot != null ? pauseFrameRoot : gameObject;
            if (!root.activeSelf)
            {
                return;
            }

            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.interactable = false;
                pauseCanvasGroup.blocksRaycasts = false;
                frameFadeTween = pauseCanvasGroup.DOFade(0f, frameAnimDuration * 0.75f)
                    .SetEase(Ease.InCubic)
                    .SetUpdate(true)
                    .OnComplete(() => root.SetActive(false));
            }
            else
            {
                root.SetActive(false);
            }

            if (pausePanelTransform != null)
            {
                frameScaleTween = pausePanelTransform.DOScale(Vector3.one * 0.9f, frameAnimDuration * 0.75f)
                    .SetEase(Ease.InCubic)
                    .SetUpdate(true);
            }
        }

        private void KillFrameTweens()
        {
            frameFadeTween?.Kill();
            frameFadeTween = null;
            frameScaleTween?.Kill();
            frameScaleTween = null;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLocalHandChanged -= RefreshGrid;
                GameManager.Instance.OnLevelChanged -= HandleLevelChanged;
                GameManager.Instance.OnJokerExpired -= HandleJokerExpired;
            }
        }

        private void SubscribeToGameManager()
        {
            if (GameManager.Instance == null)
            {
                return;
            }

            GameManager.Instance.OnLocalHandChanged -= RefreshGrid;
            GameManager.Instance.OnLocalHandChanged += RefreshGrid;
            GameManager.Instance.OnLevelChanged -= HandleLevelChanged;
            GameManager.Instance.OnLevelChanged += HandleLevelChanged;
            GameManager.Instance.OnJokerExpired -= HandleJokerExpired;
            GameManager.Instance.OnJokerExpired += HandleJokerExpired;
        }

        private void HandleJokerExpired()
        {
            if (boardNotifier != null)
            {
                boardNotifier.Show("Joker time is up!");
            }
            RefreshGrid();
        }

        private void SubscribeToBoardManager()
        {
            if (BoardManager.Instance == null) return;
            BoardManager.Instance.CardFinished -= HandleBoardCardFinished;
            BoardManager.Instance.CardFinished += HandleBoardCardFinished;
        }

        private void HandleBoardCardFinished(string finishedCardName)
        {
            if (GameManager.Instance != null)
            {
                MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                int localBoardIndex = local != null ? local.boardIndex : 0;
                if (GameManager.Instance.FinishActiveCardForPlayer(localBoardIndex))
                {
                    RefreshGrid();
                }
                return;
            }

            PlayerCardHand localHand = GameManager.Instance != null ? GameManager.Instance.GetLocalPlayerHand() : null;
            if (localHand != null && localHand.FinishActiveCard(out PictureCardDefinition _))
            {
                RefreshGrid();
            }
        }

        public void RefreshGrid()
        {
            if (cardGridParent == null || cardSlotPrefab == null || addCardSlotPrefab == null)
            {
                return;
            }

            ClearInitialPlaceholdersOnce();

            PlayerCardHand localHand = GameManager.Instance != null ? GameManager.Instance.GetLocalPlayerHand() : null;
            bool isHeld = GameManager.Instance != null && GameManager.Instance.IsActiveCardHeld;
            if (BoardManager.Instance != null && localHand != null)
            {
                PictureCardDefinition activeCard = isHeld ? null : localHand.ActiveCard;
                if (activeCard != null)
                {
                    BoardManager.Instance.SetActiveCard(activeCard.cardName, activeCard.pointValue, activeCard.isJoker);
                }
                else
                {
                    BoardManager.Instance.SetActiveCard(string.Empty, 0, false);
                }
            }
            IReadOnlyList<PictureCardDefinition> cards = localHand != null ? localHand.Cards : null;
            IReadOnlyList<PictureCardDefinition> usedCards = localHand != null ? localHand.UsedCards : null;
            int unusedCount = cards != null ? Mathf.Min(cards.Count, TotalGridSlots) : 0;
            int usedCount = usedCards != null ? Mathf.Min(usedCards.Count, TotalGridSlots - unusedCount) : 0;
            int totalCardCount = unusedCount + usedCount;
            int selectedIndex = localHand != null ? localHand.SelectedIndex : -1;
            bool animate = hasBoundOnce;

            previousCardPositions.Clear();
            if (animate)
            {
                for (int i = 0; i < spawnedCardSlots.Count; i++)
                {
                    PictureCardSlotView slot = spawnedCardSlots[i];
                    if (slot.gameObject.activeSelf && slot.BoundCard != null)
                    {
                        previousCardPositions[slot.BoundCard] = slot.transform.position;
                    }
                }
            }

            EnsurePoolSizes(totalCardCount, TotalGridSlots - totalCardCount);

            bool showDiscardSlotAtZero = GameManager.Instance != null && GameManager.Instance.HasPendingDiscardSlot;
            int cardStartGridIndex = showDiscardSlotAtZero ? 1 : 0;

            for (int i = 0; i < spawnedCardSlots.Count; i++)
            {
                bool active = i < totalCardCount;
                spawnedCardSlots[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                if (spawnedCardSlots[i].transform.parent != cardGridParent)
                {
                    spawnedCardSlots[i].transform.SetParent(cardGridParent, worldPositionStays: false);
                }

                spawnedCardSlots[i].transform.SetSiblingIndex(cardStartGridIndex + i);
                bool isUsed = i >= unusedCount;
                PictureCardDefinition card = isUsed ? usedCards[i - unusedCount] : cards[i];

                spawnedCardSlots[i].Bind(
                    i,
                    card,
                    !isUsed && i == selectedIndex && !isHeld,
                    selectedScale,
                    selectedOutlineWidth,
                    selectedOutlineColor,
                    isUsed ? null : HandleCardClicked,
                    isUsed ? null : HandleCardDropped,
                    animate,
                    cardBackSprite,
                    isUsed);
            }

            bool isLevel3 = MatchSession.CurrentLevel == GameLevel.Level3;
            int emptyCount = TotalGridSlots - totalCardCount;
            for (int i = 0; i < spawnedEmptySlots.Count; i++)
            {
                bool active = i < emptyCount;
                spawnedEmptySlots[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                spawnedEmptySlots[i].interactable = isLevel3;
                int slotIndex = (showDiscardSlotAtZero && i == 0)
                    ? 0
                    : (showDiscardSlotAtZero ? totalCardCount + i : totalCardCount + i);
                spawnedEmptySlots[i].transform.SetSiblingIndex(slotIndex);
            }

            if (animate && cardGridParent is RectTransform gridRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridRect);
                for (int i = 0; i < totalCardCount; i++)
                {
                    PictureCardDefinition card = spawnedCardSlots[i].BoundCard;
                    if (card != null && previousCardPositions.TryGetValue(card, out Vector3 oldPos))
                    {
                        spawnedCardSlots[i].AnimateMoveFrom(oldPos);
                    }
                }
            }

            hasBoundOnce = totalCardCount > 0;
        }

        private void HandleCardClicked(int index)
        {
            if (GameManager.Instance == null)
            {
                return;
            }

            PlayerCardHand localHand = GameManager.Instance.GetLocalPlayerHand();
            if (localHand == null || localHand.SelectedIndex != index)
            {
                return;
            }

            if (selectedCardPanel != null && index >= 0 && index < localHand.Cards.Count)
            {
                selectedCardPanel.Show(localHand.Cards[index]);
            }
        }

        private void HandleCardDropped(int sourceIndex, int targetIndex)
        {
            // Non-active cards stay face-down and cannot be promoted or acted on
        }

        private void HandleLevelChanged(GameLevel level)
        {
            RefreshLevelButtons();
            RefreshGrid();
        }

        private void RefreshLevelButtons()
        {
            if (level3OnlyButtons == null)
            {
                return;
            }

            bool isLevel3 = MatchSession.CurrentLevel == GameLevel.Level3;
            for (int i = 0; i < level3OnlyButtons.Length; i++)
            {
                if (level3OnlyButtons[i] != null)
                {
                    level3OnlyButtons[i].SetActive(isLevel3);
                }
            }
        }

        private void EnsurePoolSizes(int neededCards, int neededEmpty)
        {
            while (spawnedCardSlots.Count < neededCards)
            {
                PictureCardSlotView slot = Instantiate(cardSlotPrefab, cardGridParent);
                spawnedCardSlots.Add(slot);
            }

            while (spawnedEmptySlots.Count < neededEmpty)
            {
                Button emptySlot = Instantiate(addCardSlotPrefab, cardGridParent);
                int capturedPoolIndex = spawnedEmptySlots.Count;
                emptySlot.onClick.AddListener(() => HandleEmptySlotClicked(capturedPoolIndex));
                spawnedEmptySlots.Add(emptySlot);
            }
        }

        private void HandleEmptySlotClicked(int poolIndex)
        {
            if (poolIndex < 0 || poolIndex >= spawnedEmptySlots.Count)
            {
                return;
            }

            int siblingIndex = spawnedEmptySlots[poolIndex].transform.GetSiblingIndex();
            OnEmptySlotClicked?.Invoke(siblingIndex);

            if (MatchSession.CurrentLevel == GameLevel.Level3 && cardMarket != null)
            {
                cardMarket.OpenMarket();
            }
        }

        private void ResolveLevel3Actions()
        {
            Transform searchRoot = pauseFrameRoot != null ? pauseFrameRoot.transform : transform;
            if (holdCardButton == null)
            {
                Transform t = searchRoot.Find("Hold") ?? FindDescendantByName(searchRoot, "Hold");
                if (t != null) holdCardButton = t.GetComponentInChildren<Button>(true);
            }
            if (discardCardButton == null)
            {
                Transform t = searchRoot.Find("Discard") ?? FindDescendantByName(searchRoot, "Discard");
                if (t != null) discardCardButton = t.GetComponentInChildren<Button>(true);
            }
            if (cardMarket == null) cardMarket = FindFirstObjectByType<CardMarketController>(FindObjectsInactive.Include);
            if (boardNotifier == null) boardNotifier = FindFirstObjectByType<BoardNotifier>(FindObjectsInactive.Include);

            if (holdCardButton != null)
            {
                holdCardButton.onClick.RemoveListener(HandleHoldClicked);
                holdCardButton.onClick.AddListener(HandleHoldClicked);
            }
            if (discardCardButton != null)
            {
                discardCardButton.onClick.RemoveListener(HandleDiscardClicked);
                discardCardButton.onClick.AddListener(HandleDiscardClicked);
            }
        }

        private void HandleHoldClicked()
        {
            if (GameManager.Instance == null) return;
            if (!GameManager.Instance.TryHoldActiveCard(out string error) && boardNotifier != null && !string.IsNullOrEmpty(error))
            {
                boardNotifier.Show(error);
            }
            else if (boardNotifier != null)
            {
                boardNotifier.Show("Your card is on Hold for 20 seconds.");
            }
        }

        private void HandleDiscardClicked()
        {
            if (GameManager.Instance == null) return;
            if (!GameManager.Instance.TryDiscardActiveCard(out string error) && boardNotifier != null && !string.IsNullOrEmpty(error))
            {
                boardNotifier.Show(error);
            }
        }

        private static Transform FindDescendantByName(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendantByName(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private void ClearInitialPlaceholdersOnce()
        {
            if (clearedInitialChildren)
            {
                return;
            }

            clearedInitialChildren = true;
            for (int i = cardGridParent.childCount - 1; i >= 0; i--)
            {
                Destroy(cardGridParent.GetChild(i).gameObject);
            }
        }
    }
}
