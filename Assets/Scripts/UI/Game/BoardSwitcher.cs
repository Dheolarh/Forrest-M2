using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;
using Forest.GameSystem;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class BoardSwitcher : MonoBehaviour
    {
        [Header("Boards (Board A, B, C, D)")]
        [SerializeField] private RectTransform[] boards = new RectTransform[4];
        [SerializeField] private int fallbackActiveBoardCount = 2;
        [SerializeField] private int maxActiveBoards = 2;

        [Header("Swipe Detection")]
        [SerializeField] private RectTransform swipeArea;
        [SerializeField] private Transform blockingPopupsRoot;
        [SerializeField] private float minSwipeDistance = 60f;
        [SerializeField] private bool wrapAround = true;

        [Header("Slide Animation")]
        [SerializeField] private float slideDuration = 0.28f;
        [SerializeField] private float slideOffset = 800f;
        [SerializeField] private Ease slideEase = Ease.OutCubic;

        private LayoutGroup parentLayoutGroup;
        private Camera uiCamera;
        private Vector2 pressStartPos;
        private bool trackingSwipe;
        private bool isTransitioning;

        private RectTransform outgoingBoard;
        private RectTransform incomingBoard;
        private Vector2 outgoingRestingPos;
        private Vector2 incomingRestingPos;
        private Tween outgoingMoveTween;
        private Tween outgoingFadeTween;
        private Tween incomingMoveTween;
        private Tween incomingFadeTween;

        public int CurrentBoardIndex { get; private set; }
        public int ActiveBoardCount { get; private set; }

        public RectTransform GetBoardTransform(int index)
        {
            if (boards == null || index < 0 || index >= boards.Length) return null;
            return boards[index];
        }

        public event Action<int> OnBoardSwitched;

        private void Awake()
        {
            if (swipeArea == null)
            {
                swipeArea = transform as RectTransform;
            }

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCamera = rootCanvas.worldCamera;
            }

            DisableHorizontalScrollRect();
        }

        private void Start()
        {
            InitializeBoards();
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || swipeArea == null)
            {
                return;
            }

            if (HasActiveBlockingPopup())
            {
                trackingSwipe = false;
                return;
            }

            if (pointer.press.wasPressedThisFrame)
            {
                Vector2 pos = pointer.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(swipeArea, pos, uiCamera))
                {
                    pressStartPos = pos;
                    trackingSwipe = true;
                }
            }
            else if (trackingSwipe && pointer.press.wasReleasedThisFrame)
            {
                trackingSwipe = false;
                Vector2 delta = pointer.position.ReadValue() - pressStartPos;
                if (Mathf.Abs(delta.x) < minSwipeDistance || Mathf.Abs(delta.x) <= Mathf.Abs(delta.y))
                {
                    return;
                }

                if (delta.x < 0f)
                {
                    NextBoard();
                }
                else
                {
                    PreviousBoard();
                }
            }
        }

        private void OnDestroy()
        {
            KillActiveTweens();
        }

        public void InitializeBoards()
        {
            if (boards == null || boards.Length == 0)
            {
                return;
            }

            if (boards[0] != null && boards[0].parent != null)
            {
                boards[0].parent.TryGetComponent(out parentLayoutGroup);
            }

            ActiveBoardCount = MatchSession.HasActiveMatch
                ? Mathf.Clamp(MatchSession.Players.Count, 1, boards.Length)
                : Mathf.Clamp(fallbackActiveBoardCount, 1, boards.Length);

            if (maxActiveBoards > 0)
            {
                ActiveBoardCount = Mathf.Min(ActiveBoardCount, maxActiveBoards);
            }

            MatchPlayerInfo localPlayer = MatchSession.GetLocalPlayer();
            int startIndex = (localPlayer != null && localPlayer.boardIndex >= 0 && localPlayer.boardIndex < ActiveBoardCount)
                ? localPlayer.boardIndex
                : 0;

            CurrentBoardIndex = startIndex;

            for (int i = 0; i < boards.Length; i++)
            {
                if (boards[i] != null)
                {
                    boards[i].gameObject.SetActive(i == startIndex);
                }
            }

            OnBoardSwitched?.Invoke(CurrentBoardIndex);
        }

        public void NextBoard()
        {
            if (ActiveBoardCount <= 1)
            {
                return;
            }

            int next = CurrentBoardIndex + 1;
            if (next >= ActiveBoardCount)
            {
                if (!wrapAround)
                {
                    return;
                }
                next = 0;
            }

            SwitchToBoard(next, direction: 1, animate: true);
        }

        public void PreviousBoard()
        {
            if (ActiveBoardCount <= 1)
            {
                return;
            }

            int prev = CurrentBoardIndex - 1;
            if (prev < 0)
            {
                if (!wrapAround)
                {
                    return;
                }
                prev = ActiveBoardCount - 1;
            }

            SwitchToBoard(prev, direction: -1, animate: true);
        }

        public void SwitchToBoard(int targetIndex, int direction = 1, bool animate = true)
        {
            if (boards == null || targetIndex < 0 || targetIndex >= ActiveBoardCount)
            {
                return;
            }

            if (targetIndex == CurrentBoardIndex && !isTransitioning)
            {
                return;
            }

            CompleteActiveTransition();

            RectTransform fromBoard = boards[CurrentBoardIndex];
            RectTransform toBoard = boards[targetIndex];
            if (toBoard == null)
            {
                return;
            }

            CurrentBoardIndex = targetIndex;

            if (!animate || fromBoard == null || fromBoard == toBoard)
            {
                if (fromBoard != null && fromBoard != toBoard)
                {
                    fromBoard.gameObject.SetActive(false);
                }
                toBoard.gameObject.SetActive(true);
                OnBoardSwitched?.Invoke(CurrentBoardIndex);
                return;
            }

            isTransitioning = true;
            outgoingBoard = fromBoard;
            incomingBoard = toBoard;

            if (parentLayoutGroup != null)
            {
                parentLayoutGroup.enabled = false;
            }

            outgoingRestingPos = outgoingBoard.anchoredPosition;
            incomingRestingPos = outgoingRestingPos;

            float width = slideOffset > 0f ? slideOffset : Mathf.Max(outgoingBoard.rect.width, 600f);
            int dir = direction >= 0 ? 1 : -1;

            incomingBoard.gameObject.SetActive(true);
            incomingBoard.anchoredPosition = new Vector2(incomingRestingPos.x + (dir * width), incomingRestingPos.y);

            CanvasGroup outGroup = GetOrAddCanvasGroup(outgoingBoard);
            CanvasGroup inGroup = GetOrAddCanvasGroup(incomingBoard);
            outGroup.alpha = 1f;
            inGroup.alpha = 0f;

            outgoingMoveTween = outgoingBoard
                .DOAnchorPosX(outgoingRestingPos.x - (dir * width), slideDuration)
                .SetEase(slideEase)
                .SetUpdate(true);

            outgoingFadeTween = outGroup
                .DOFade(0f, slideDuration * 0.8f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            incomingMoveTween = incomingBoard
                .DOAnchorPosX(incomingRestingPos.x, slideDuration)
                .SetEase(slideEase)
                .SetUpdate(true)
                .OnComplete(FinishTransition);

            incomingFadeTween = inGroup
                .DOFade(1f, slideDuration * 0.8f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            OnBoardSwitched?.Invoke(CurrentBoardIndex);
        }

        private void DisableHorizontalScrollRect()
        {
            ScrollRect scrollRect = GetComponent<ScrollRect>();
            if (scrollRect == null)
            {
                scrollRect = GetComponentInChildren<ScrollRect>(true);
            }
            if (scrollRect == null)
            {
                scrollRect = GetComponentInParent<ScrollRect>();
            }

            if (scrollRect != null)
            {
                scrollRect.horizontal = false;
                if (scrollRect.content != null)
                {
                    Vector2 pos = scrollRect.content.anchoredPosition;
                    scrollRect.content.anchoredPosition = new Vector2(0f, pos.y);
                }
            }
        }

        private bool HasActiveBlockingPopup()
        {
            if (blockingPopupsRoot == null)
            {
                return false;
            }

            for (int i = 0; i < blockingPopupsRoot.childCount; i++)
            {
                if (blockingPopupsRoot.GetChild(i).gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        private void FinishTransition()
        {
            if (!isTransitioning)
            {
                return;
            }

            if (outgoingBoard != null)
            {
                outgoingBoard.anchoredPosition = outgoingRestingPos;
                GetOrAddCanvasGroup(outgoingBoard).alpha = 1f;
                outgoingBoard.gameObject.SetActive(false);
            }

            if (incomingBoard != null)
            {
                incomingBoard.anchoredPosition = incomingRestingPos;
                GetOrAddCanvasGroup(incomingBoard).alpha = 1f;
            }

            if (parentLayoutGroup != null)
            {
                parentLayoutGroup.enabled = true;
            }

            outgoingBoard = null;
            incomingBoard = null;
            isTransitioning = false;
        }

        private void CompleteActiveTransition()
        {
            if (!isTransitioning)
            {
                return;
            }

            KillActiveTweens();
            FinishTransition();
        }

        private void KillActiveTweens()
        {
            outgoingMoveTween?.Kill();
            outgoingMoveTween = null;
            outgoingFadeTween?.Kill();
            outgoingFadeTween = null;
            incomingMoveTween?.Kill();
            incomingMoveTween = null;
            incomingFadeTween?.Kill();
            incomingFadeTween = null;
        }

        private static CanvasGroup GetOrAddCanvasGroup(RectTransform target)
        {
            if (!target.TryGetComponent(out CanvasGroup group))
            {
                group = target.gameObject.AddComponent<CanvasGroup>();
            }
            return group;
        }
    }
}
