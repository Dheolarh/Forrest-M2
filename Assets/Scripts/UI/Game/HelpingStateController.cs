using DG.Tweening;
using Forest.Board;
using Forest.GameSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class HelpingStateController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button helpButton;
        [SerializeField] private GameObject helpingStateFrame;
        [SerializeField] private Button helpNowButton;
        [SerializeField] private Button endHelpButton;
        [SerializeField] private Button continueSwapButton;
        [SerializeField] private BoardSwitcher boardSwitcher;
        [SerializeField] private BoardNotifier boardNotifier;
        [SerializeField] private StuckHelpController stuckHelpController;

        [Header("Seed Visit Settings")]
        [SerializeField] private int maxSeedVisits = 3;
        [SerializeField] private int visitRewardPoints = 4;
        [SerializeField] [Range(0f, 1f)] private float aiAcceptChance = 0.85f;
        [SerializeField] private bool testBypassShelter = false;
        [SerializeField] private float animDuration = 0.2f;
        [SerializeField] private float startHelpTimeoutSeconds = 10f;

        private readonly System.Collections.Generic.List<Button> _boundHelpButtons = new System.Collections.Generic.List<Button>(3);
        private CanvasGroup _frameCanvasGroup;
        private Sequence _animSequence;
        private Tween _startHelpTimeoutTween;
        private MatchPlayerInfo _activeHostAI;
        private int _visitsUsed;
        private bool _isReadyToHelp;
        private bool _isHelpingActive;
        private bool _tileGivenThisVisit;

        public bool IsHelpingActive => _isHelpingActive;

        public void SetBypassShelter(bool bypass)
        {
            testBypassShelter = bypass;
            RefreshHelpButtonInteractable();
        }

        private void Awake()
        {
            ResolveReferences();
            BindListeners();
            if (helpingStateFrame != null)
            {
                helpingStateFrame.SetActive(false);
            }
        }

        private void OnEnable()
        {
            MatchSession.OnLevelChanged += HandleLevelChanged;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLocalHandChanged += RefreshHelpButtonInteractable;
                GameManager.Instance.OnSecondCardBatchDealt += HandleSecondBatchDealt;
            }
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.VisitorHelpTilePlaced -= HandleVisitorTilePlaced;
                BoardManager.Instance.VisitorHelpTilePlaced += HandleVisitorTilePlaced;
            }
            RefreshHelpButtonInteractable();
        }

        private void Start()
        {
            RefreshHelpButtonInteractable();
        }

        private void OnDisable()
        {
            MatchSession.OnLevelChanged -= HandleLevelChanged;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLocalHandChanged -= RefreshHelpButtonInteractable;
                GameManager.Instance.OnSecondCardBatchDealt -= HandleSecondBatchDealt;
            }
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.VisitorHelpTilePlaced -= HandleVisitorTilePlaced;
            }
        }

        private void HandleLevelChanged(GameLevel level)
        {
            RefreshHelpButtonInteractable();
        }

        private void HandleSecondBatchDealt(int boardIndex)
        {
            RefreshHelpButtonInteractable();
        }

        private void RefreshHelpButtonInteractable()
        {
            bool canHelp = true;
            if (MatchSession.CurrentLevel != GameLevel.Level1 && !testBypassShelter && GameManager.Instance != null)
            {
                MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                int localIdx = local != null ? local.boardIndex : 0;
                canHelp = !GameManager.Instance.IsPlayerInShelter(localIdx);
            }

            for (int i = 0; i < _boundHelpButtons.Count; i++)
            {
                if (_boundHelpButtons[i] != null)
                {
                    _boundHelpButtons[i].interactable = canHelp;
                }
            }
        }

        private void OnDestroy()
        {
            _animSequence?.Kill();
            _startHelpTimeoutTween?.Kill();
            for (int i = 0; i < _boundHelpButtons.Count; i++)
            {
                if (_boundHelpButtons[i] != null) _boundHelpButtons[i].onClick.RemoveListener(HandleHelpButtonClicked);
            }
            if (helpNowButton != null) helpNowButton.onClick.RemoveListener(StartHelpingNow);
            if (endHelpButton != null) endHelpButton.onClick.RemoveListener(EndHelpingSession);
            if (continueSwapButton != null) continueSwapButton.onClick.RemoveListener(HandleContinueSwapClicked);
        }

        private void HandleHelpButtonClicked()
        {
            if (_isHelpingActive || _isReadyToHelp) return;
            if (MatchSession.CurrentLevel == GameLevel.Level1) return;

            if (_visitsUsed >= maxSeedVisits)
            {
                if (boardNotifier != null)
                {
                    boardNotifier.Show($"You used all {maxSeedVisits} Seed Visits!");
                }
                return;
            }

            MatchPlayerInfo aiHost = FindFirstAIOpponent();
            if (aiHost == null) return;

            if (!testBypassShelter && GameManager.Instance != null && GameManager.Instance.IsPlayerInShelter(aiHost.boardIndex))
            {
                if (boardNotifier != null)
                {
                    boardNotifier.Show($"{aiHost.playerName} is still in The Shelter (first 5 cards). Help later!");
                }
                return;
            }

            bool accepted = Random.value <= aiAcceptChance;
            if (stuckHelpController != null)
            {
                string msg = accepted
                    ? $"<color=#2ECC71>{aiHost.playerName} said yes to your help!</color>"
                    : $"<color=#E74C3C>{aiHost.playerName} said no to your help.</color>";
                stuckHelpController.ShowNotificationResponse(aiHost.avatar, msg, aiHost.avatarBgColor);
            }

            if (!accepted) return;

            _activeHostAI = aiHost;
            _isReadyToHelp = true;
            _isHelpingActive = false;
            _tileGivenThisVisit = false;
            OpenHelpingStateFrame();
        }

        private void StartHelpingNow()
        {
            if (!_isReadyToHelp || _isHelpingActive) return;

            _startHelpTimeoutTween?.Kill();
            _startHelpTimeoutTween = null;
            _isReadyToHelp = false;
            _isHelpingActive = true;
            _tileGivenThisVisit = false;

            SetButtonActive(helpNowButton, false);
            SetButtonActive(endHelpButton, true);
            SetButtonActive(continueSwapButton, false);

            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.SetVisitorHelpingActive(true);
            }

            if (_activeHostAI != null && boardSwitcher != null && boardSwitcher.CurrentBoardIndex != _activeHostAI.boardIndex)
            {
                boardSwitcher.SwitchToBoard(_activeHostAI.boardIndex);
            }

            if (boardNotifier != null)
            {
                boardNotifier.Show("Put 1 tile on any board to help!");
            }
        }

        private void HandleContinueSwapClicked()
        {
            if (!_isHelpingActive || _activeHostAI == null || BoardManager.Instance == null)
            {
                return;
            }

            BoardManager.Instance.SetVisitorHelpingActive(true);
            if (boardSwitcher != null && boardSwitcher.CurrentBoardIndex != _activeHostAI.boardIndex)
            {
                boardSwitcher.SwitchToBoard(_activeHostAI.boardIndex);
            }
        }

        private void HandleVisitorTilePlaced(int helpedBoardId, int col, int row, char letter)
        {
            if (!_isHelpingActive) return;

            if (boardNotifier != null)
            {
                boardNotifier.Show("Tap the tile to change it, or tap Done Helping.");
            }
        }

        private void EndHelpingSession()
        {
            if (!_isHelpingActive && !_isReadyToHelp) return;

            _isReadyToHelp = false;
            _isHelpingActive = false;

            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.SetVisitorHelpingActive(false);
                if (BoardManager.Instance.CommitVisitorHelpTile(out int helpedBoardId, out int col, out int row))
                {
                    _visitsUsed++;
                    MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                    if (local != null && GameManager.Instance != null && visitRewardPoints > 0)
                    {
                        GameManager.Instance.AddPlayerPoints(local.boardIndex, visitRewardPoints);
                    }

                    if (boardNotifier != null)
                    {
                        boardNotifier.Show($"+{visitRewardPoints} Visit Points!");
                    }

                    if (_activeHostAI != null && helpedBoardId == _activeHostAI.boardIndex + 1)
                    {
                        var aiPlay = FindFirstObjectByType<Forest.AISystem.AIPlayController>(FindObjectsInactive.Include);
                        if (aiPlay != null)
                        {
                            aiPlay.EvaluateVisitorHelpTile(_activeHostAI, helpedBoardId, col, row);
                        }
                    }
                }
            }

            MatchPlayerInfo localPlayer = MatchSession.GetLocalPlayer();
            int localBoardIndex = localPlayer != null ? localPlayer.boardIndex : 0;
            if (boardSwitcher != null && boardSwitcher.CurrentBoardIndex != localBoardIndex)
            {
                boardSwitcher.SwitchToBoard(localBoardIndex);
            }

            CloseHelpingStateFrame();
        }

        private void OpenHelpingStateFrame()
        {
            if (helpingStateFrame == null) return;

            helpingStateFrame.SetActive(true);
            SetButtonActive(helpNowButton, true);
            SetButtonActive(endHelpButton, false);
            SetButtonActive(continueSwapButton, false);

            if (_frameCanvasGroup == null && !helpingStateFrame.TryGetComponent(out _frameCanvasGroup))
            {
                _frameCanvasGroup = helpingStateFrame.AddComponent<CanvasGroup>();
            }

            _animSequence?.Kill();
            _frameCanvasGroup.alpha = 0f;
            helpingStateFrame.transform.localScale = Vector3.one * 0.9f;

            _animSequence = DOTween.Sequence().SetUpdate(true);
            _animSequence.Join(_frameCanvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutCubic));
            _animSequence.Join(helpingStateFrame.transform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack));

            _startHelpTimeoutTween?.Kill();
            if (startHelpTimeoutSeconds > 0f)
            {
                _startHelpTimeoutTween = DOVirtual.DelayedCall(startHelpTimeoutSeconds, () =>
                {
                    if (_isReadyToHelp && !_isHelpingActive)
                    {
                        _isReadyToHelp = false;
                        CloseHelpingStateFrame();
                    }
                }).SetUpdate(true);
            }
        }

        private void CloseHelpingStateFrame()
        {
            if (helpingStateFrame == null || !helpingStateFrame.activeSelf) return;

            _animSequence?.Kill();
            if (_frameCanvasGroup == null) helpingStateFrame.TryGetComponent(out _frameCanvasGroup);

            _animSequence = DOTween.Sequence().SetUpdate(true);
            if (_frameCanvasGroup != null)
            {
                _animSequence.Join(_frameCanvasGroup.DOFade(0f, animDuration * 0.75f).SetEase(Ease.InQuad));
            }
            _animSequence.Join(helpingStateFrame.transform.DOScale(Vector3.one * 0.9f, animDuration * 0.75f).SetEase(Ease.InBack));
            _animSequence.OnComplete(() =>
            {
                if (helpingStateFrame != null) helpingStateFrame.SetActive(false);
                helpingStateFrame.transform.localScale = Vector3.one;
                if (_frameCanvasGroup != null) _frameCanvasGroup.alpha = 1f;
            });
        }

        private MatchPlayerInfo FindFirstAIOpponent()
        {
            var players = MatchSession.Players;
            if (players == null) return null;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].isAI) return players[i];
            }
            return null;
        }

        private void BindListeners()
        {
            _boundHelpButtons.Clear();
            if (helpButton != null)
            {
                helpButton.onClick.RemoveListener(HandleHelpButtonClicked);
                helpButton.onClick.AddListener(HandleHelpButtonClicked);
                _boundHelpButtons.Add(helpButton);
            }

            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != "Help") continue;
                Button btn = all[i].GetComponentInChildren<Button>(true);
                if (btn != null && !_boundHelpButtons.Contains(btn))
                {
                    btn.onClick.RemoveListener(HandleHelpButtonClicked);
                    btn.onClick.AddListener(HandleHelpButtonClicked);
                    _boundHelpButtons.Add(btn);
                }
            }

            if (helpNowButton != null)
            {
                helpNowButton.onClick.RemoveListener(StartHelpingNow);
                helpNowButton.onClick.AddListener(StartHelpingNow);
            }
            if (endHelpButton != null)
            {
                endHelpButton.onClick.RemoveListener(EndHelpingSession);
                endHelpButton.onClick.AddListener(EndHelpingSession);
            }
            if (continueSwapButton != null)
            {
                continueSwapButton.onClick.RemoveListener(HandleContinueSwapClicked);
                continueSwapButton.onClick.AddListener(HandleContinueSwapClicked);
            }
        }

        private void ResolveReferences()
        {
            if (helpButton == null)
            {
                Transform t = FindSceneObjectByName("Help");
                if (t != null) t.TryGetComponent(out helpButton);
            }
            if (helpingStateFrame == null)
            {
                Transform t = FindSceneObjectByName("Helping State Frame");
                if (t != null) helpingStateFrame = t.gameObject;
            }
            if (helpingStateFrame != null)
            {
                if (helpNowButton == null)
                {
                    Transform t = FindDescendant(helpingStateFrame.transform, "Start Help")
                        ?? FindDescendant(helpingStateFrame.transform, "Help Now");
                    if (t != null) helpNowButton = t.GetComponentInChildren<Button>(true);
                }
                if (endHelpButton == null)
                {
                    Transform t = FindDescendant(helpingStateFrame.transform, "End Help");
                    if (t != null) endHelpButton = t.GetComponentInChildren<Button>(true);
                }
                if (continueSwapButton == null)
                {
                    Transform t = FindDescendant(helpingStateFrame.transform, "Continue Swap");
                    if (t != null) continueSwapButton = t.GetComponentInChildren<Button>(true);
                }
            }
            if (boardSwitcher == null) boardSwitcher = FindFirstObjectByType<BoardSwitcher>(FindObjectsInactive.Include);
            if (boardNotifier == null) boardNotifier = FindFirstObjectByType<BoardNotifier>(FindObjectsInactive.Include);
            if (stuckHelpController == null) stuckHelpController = FindFirstObjectByType<StuckHelpController>(FindObjectsInactive.Include);
        }

        private static void SetButtonActive(Button btn, bool active)
        {
            if (btn == null) return;
            if (btn.name == "btn" && btn.transform.parent != null)
            {
                btn.transform.parent.gameObject.SetActive(active);
            }
            btn.gameObject.SetActive(active);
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
