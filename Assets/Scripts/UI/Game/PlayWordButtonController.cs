using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Forest.Board;
using Forest.GameSystem;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class PlayWordButtonController : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Button playWordButton;
        [SerializeField] private Image buttonFillImage;
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoardNotifier boardNotifier;
        [SerializeField] private TMP_Text bagCountText;
        [SerializeField] private SayItKeyboardController sayItKeyboard;

        [Header("Hold for FORREST!")]
        [SerializeField] private float holdDelaySeconds = 0.5f;
        [SerializeField] private float forrestDrainSeconds = 1.2f;
        [SerializeField] private bool requireAllCardsFinished = true;

        private SayItSentenceBank _sentenceBank;
        private bool _isAwaitingSayIt;
        private bool _isHolding;
        private bool _suppressNextClick;
        private bool _notifiedCardsRemaining;
        private float _holdElapsed;

        private void Awake()
        {
            if (playWordButton == null)
            {
                TryGetComponent(out playWordButton);
            }

            if (buttonFillImage == null)
            {
                if (playWordButton != null && playWordButton.targetGraphic is Image targetImg)
                {
                    buttonFillImage = targetImg;
                }
                else
                {
                    Transform btnChild = transform.Find("btn");
                    if (btnChild != null) btnChild.TryGetComponent(out buttonFillImage);
                }
            }

            if (playWordButton != null)
            {
                playWordButton.onClick.AddListener(HandlePlayWordClicked);
            }
        }

        private void OnEnable()
        {
            if (TileRackController.Instance != null)
            {
                TileRackController.Instance.BagCountChanged -= HandleBagCountChanged;
                TileRackController.Instance.BagCountChanged += HandleBagCountChanged;
            }
            RefreshBagCount();
        }

        private void Start()
        {
            if (TileRackController.Instance != null)
            {
                TileRackController.Instance.BagCountChanged -= HandleBagCountChanged;
                TileRackController.Instance.BagCountChanged += HandleBagCountChanged;
            }

            RefreshBagCount();
            if (boardManager == null)
            {
                boardManager = BoardManager.Instance;
            }
        }

        private void OnDestroy()
        {
            if (TileRackController.Instance != null)
            {
                TileRackController.Instance.BagCountChanged -= HandleBagCountChanged;
            }

            if (playWordButton != null)
            {
                playWordButton.onClick.RemoveListener(HandlePlayWordClicked);
            }
        }

        private void HandleBagCountChanged(int remainingCount)
        {
            if (bagCountText != null)
            {
                bagCountText.text = remainingCount.ToString();
            }
        }

        private void Update()
        {
            if (!_isHolding)
            {
                return;
            }

            _holdElapsed += Time.unscaledDeltaTime;
            if (_holdElapsed < holdDelaySeconds)
            {
                return;
            }

            if (requireAllCardsFinished && GameManager.Instance != null)
            {
                var hand = GameManager.Instance.GetLocalPlayerHand();
                if (hand != null && hand.Cards.Count > 0)
                {
                    if (!_notifiedCardsRemaining)
                    {
                        _notifiedCardsRemaining = true;
                        _suppressNextClick = true;
                        if (boardNotifier != null)
                        {
                            boardNotifier.Show("Play all your cards, then call FORREST!");
                        }
                    }
                    CancelForrestHold();
                    return;
                }
            }

            _suppressNextClick = true;
            float progress = Mathf.Clamp01((_holdElapsed - holdDelaySeconds) / Mathf.Max(0.05f, forrestDrainSeconds));
            if (buttonFillImage != null)
            {
                buttonFillImage.fillAmount = 1f - progress;
            }

            if (progress >= 1f)
            {
                _isHolding = false;
                TriggerForrestGameEnd();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isAwaitingSayIt) return;
            if (GameManager.Instance != null && GameManager.Instance.IsMatchEnded) return;
            if (playWordButton != null && !playWordButton.interactable) return;

            _isHolding = true;
            _holdElapsed = 0f;
            _suppressNextClick = false;
            _notifiedCardsRemaining = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            CancelForrestHold();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            CancelForrestHold();
        }

        private void CancelForrestHold()
        {
            if (!_isHolding) return;
            _isHolding = false;
            _holdElapsed = 0f;

            if (buttonFillImage != null)
            {
                buttonFillImage.fillAmount = 1f;
            }
        }

        private void TriggerForrestGameEnd()
        {
            if (buttonFillImage != null)
            {
                buttonFillImage.fillAmount = 0f;
            }

            if (playWordButton != null)
            {
                playWordButton.interactable = false;
            }

            bool useFinishSprint = MatchSession.CurrentLevel != GameLevel.Level1
                && MatchSession.CurrentMode == GameMode.Standard;

            if (useFinishSprint)
            {
                GameHudController hud = FindFirstObjectByType<GameHudController>();
                if (hud != null)
                {
                    hud.OnTimerExpired -= HandleForrestSprintExpired;
                    hud.OnTimerExpired += HandleForrestSprintExpired;
                    hud.StartTimer();
                    if (boardNotifier != null)
                    {
                        boardNotifier.Show("FORREST! 90 seconds left!");
                    }
                    return;
                }
            }

            MatchPlayerInfo winner = GameManager.Instance != null ? GameManager.Instance.EndMatch() : null;
            if (boardNotifier != null)
            {
                string msg = winner != null
                    ? $"FORREST! {winner.playerName} wins with {winner.points} points!"
                    : "FORREST!";
                boardNotifier.Show(msg);
            }
        }

        private void HandleForrestSprintExpired()
        {
            MatchPlayerInfo winner = GameManager.Instance != null ? GameManager.Instance.EndMatch() : null;
            if (boardNotifier != null)
            {
                string msg = winner != null
                    ? $"Time is up! {winner.playerName} wins with {winner.points} points!"
                    : "Time's up!";
                boardNotifier.Show(msg);
            }
        }

        public void HandlePlayWordClicked()
        {
            if (_suppressNextClick)
            {
                _suppressNextClick = false;
                return;
            }

            if (_isAwaitingSayIt)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsMatchEnded)
            {
                return;
            }

            BoardManager manager = boardManager != null ? boardManager : BoardManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (!manager.ValidateStagedWord(out PlacementValidationResult validation, out string error))
            {
                if (boardNotifier != null && !string.IsNullOrEmpty(error))
                {
                    boardNotifier.Show(error);
                }

                manager.ReturnAllStagedTilesToRack(animate: true);
                return;
            }

            if (TryStartSayItChallenge(manager, validation))
            {
                return;
            }

            FinalizeWordSubmission(manager, false);
        }

        private bool TryStartSayItChallenge(BoardManager manager, PlacementValidationResult validation)
        {
            if (validation == null ||
                (validation.BestCardMatch != WordCardMatchKind.TargetWord &&
                 validation.BestCardMatch != WordCardMatchKind.CardLink))
            {
                return false;
            }

            SayItKeyboardController keyboard = ResolveSayItKeyboard();
            if (keyboard == null)
            {
                return false;
            }

            if (_sentenceBank == null)
            {
                _sentenceBank = SayItSentenceBank.LoadFromResources();
            }

            if (TryFindSentenceChallenge(validation, out string challengeWord, out string target, out string scrambled))
            {
                _isAwaitingSayIt = true;
                keyboard.OpenChallenge(challengeWord, target, scrambled, didSay =>
                {
                    _isAwaitingSayIt = false;
                    FinalizeWordSubmission(manager, didSay);
                });
                return true;
            }

            return false;
        }

        private SayItKeyboardController ResolveSayItKeyboard()
        {
            if (sayItKeyboard != null)
            {
                return sayItKeyboard;
            }

            sayItKeyboard = FindFirstObjectByType<SayItKeyboardController>(FindObjectsInactive.Include);
            if (sayItKeyboard != null)
            {
                return sayItKeyboard;
            }

            Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(transforms[i].name, "Keyboard Frame", System.StringComparison.OrdinalIgnoreCase))
                {
                    sayItKeyboard = transforms[i].gameObject.AddComponent<SayItKeyboardController>();
                    return sayItKeyboard;
                }
            }

            return null;
        }

        private bool TryFindSentenceChallenge(
            PlacementValidationResult validation,
            out string challengeWord,
            out string targetSentence,
            out string scrambledSentence)
        {
            for (int i = 0; i < validation.FormedWords.Count; i++)
            {
                string word = validation.FormedWords[i].Word;
                if (_sentenceBank.TryGetChallenge(word, out targetSentence, out scrambledSentence))
                {
                    challengeWord = word;
                    return true;
                }
            }

            challengeWord = string.Empty;
            targetSentence = string.Empty;
            scrambledSentence = string.Empty;
            return false;
        }

        private void FinalizeWordSubmission(BoardManager manager, bool didSaySentence)
        {
            if (manager.SubmitStagedWord(didSaySentence, out ScoreBreakdown score, out string error))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.NotifyLocalWordPlayed();
                    if (score != null && score.TotalScore > 0)
                    {
                        GameManager.Instance.AddPlayerPoints(0, score.TotalScore);
                    }
                }

                if (boardNotifier != null && score != null)
                {
                    string summary = score.ScoredWords.Count > 0
                        ? $"Yay! You played {score.ScoredWords[0]} (+{score.TotalScore})"
                        : $"+{score.TotalScore} coins!";
                    boardNotifier.Show(summary);
                }

                RefreshBagCount();
            }
            else if (boardNotifier != null && !string.IsNullOrEmpty(error))
            {
                boardNotifier.Show(error);
            }
        }

        public void RefreshBagCount()
        {
            if (bagCountText != null && TileRackController.Instance != null && TileRackController.Instance.Bag != null)
            {
                bagCountText.text = TileRackController.Instance.Bag.RemainingCount.ToString();
            }
        }
    }
}
