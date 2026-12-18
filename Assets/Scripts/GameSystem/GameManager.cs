using System;
using System.Collections.Generic;
using UnityEngine;
using Forest.AISystem;
using Forest.GameSystem.Cards;

namespace Forest.GameSystem
{
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Post-Matchmaking Defaults (Direct Scene Test)")]
        [SerializeField] private GameMode fallbackMode = GameMode.Standard;
        [SerializeField] private GameLevel fallbackStartingLevel = GameLevel.Level1;
        [SerializeField] [Range(1, 3)] private int fallbackAiOpponentCount = 1;
        [SerializeField] private AIAvatarCatalog fallbackAvatarCatalog;

        [Header("Picture Cards")]
        [SerializeField] private PictureCardCatalog pictureCardCatalog;

        private readonly List<AIPlayerController> aiControllers = new List<AIPlayerController>(3);
        private readonly Dictionary<int, PlayerCardHand> playerHands = new Dictionary<int, PlayerCardHand>(4);
        private PictureCardDeck cardDeck;
        private bool isInitialized;

        public GameMode CurrentMode => MatchSession.CurrentMode;
        public GameLevel CurrentLevel => MatchSession.CurrentLevel;
        public IReadOnlyList<MatchPlayerInfo> Players => MatchSession.Players;
        public IReadOnlyList<AIPlayerController> AIControllers => aiControllers;
        public PictureCardDeck CardDeck => cardDeck;

        public bool IsMatchEnded { get; private set; }

        public event Action<GameLevel> OnLevelChanged;
        public event Action<MatchPlayerInfo> OnPlayerPointsChanged;
        public event Action OnLocalHandChanged;
        public event Action<PictureCardDefinition> OnActiveCardChanged;
        public event Action<int> OnSecondCardBatchDealt;
        public event Action<MatchPlayerInfo> OnMatchEnded;
        public event Action OnJokerExpired;

        private const float HoldDurationSeconds = 20f;
        private const float DiscardCooldownSeconds = 30f;
        private const float JokerDurationSeconds = 30f;

        private bool _isActiveCardHeld;
        private float _holdRemainingSeconds;
        private bool _isJokerTimerActive;
        private float _jokerRemainingSeconds;
        private string _lastHeldCardName = string.Empty;
        private bool _lastActionWasHold;
        private bool _lastActionWasDiscard;
        private float _lastDiscardTime = -999f;
        private int _buysInShelter;
        private int _buysAfterShelter;
        private int _discardsInShelter;
        private int _discardsAfterShelter;

        public bool IsActiveCardHeld => _isActiveCardHeld;
        public float HoldRemainingSeconds => _holdRemainingSeconds;
        public bool IsJokerTimerActive => _isJokerTimerActive;
        public float JokerRemainingSeconds => _jokerRemainingSeconds;
        public bool HasPendingDiscardSlot => MatchSession.CurrentLevel == GameLevel.Level3 &&
            ((MatchSession.GetLocalPlayer() is MatchPlayerInfo lp && IsPlayerInShelter(lp.boardIndex))
                ? (_buysInShelter < 1 && _buysInShelter < _discardsInShelter)
                : (_buysAfterShelter < 1 && _buysAfterShelter < _discardsAfterShelter));

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializePostMatchmaking();
        }

        private void OnEnable()
        {
            MatchSession.OnLevelChanged += HandleSessionLevelChanged;
        }

        private void OnDisable()
        {
            MatchSession.OnLevelChanged -= HandleSessionLevelChanged;
        }

        private void Start()
        {
            if (!isInitialized)
            {
                InitializePostMatchmaking();
            }
        }

        private void Update()
        {
            if (_isActiveCardHeld)
            {
                _holdRemainingSeconds -= Time.unscaledDeltaTime;
                if (_holdRemainingSeconds <= 0f)
                {
                    _holdRemainingSeconds = 0f;
                    _isActiveCardHeld = false;
                    PlayerCardHand localHand = GetLocalPlayerHand();
                    PictureCardDefinition active = localHand != null ? localHand.ActiveCard : null;
                    OnLocalHandChanged?.Invoke();
                    NotifyActiveCardChanged(active);
                }
            }

            if (_isJokerTimerActive && !IsMatchEnded)
            {
                _jokerRemainingSeconds -= Time.unscaledDeltaTime;
                if (_jokerRemainingSeconds <= 0f)
                {
                    _jokerRemainingSeconds = 0f;
                    _isJokerTimerActive = false;
                    MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                    int localIdx = local != null ? local.boardIndex : 0;
                    FinishActiveCardForPlayer(localIdx);
                    OnJokerExpired?.Invoke();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializePostMatchmaking()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;

            if (!MatchSession.HasActiveMatch)
            {
                AIMatchmaker.CreatePrototypeMatch(
                    fallbackMode,
                    fallbackStartingLevel,
                    fallbackAiOpponentCount,
                    fallbackAvatarCatalog);
            }

            RebuildAIControllers();
            DealInitialCards();
        }

        public PlayerCardHand GetLocalPlayerHand()
        {
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            return local != null ? GetPlayerHand(local.boardIndex) : null;
        }

        public PlayerCardHand GetPlayerHand(int boardIndex)
        {
            return playerHands.TryGetValue(boardIndex, out PlayerCardHand hand) ? hand : null;
        }

        public bool SelectLocalCard(int index)
        {
            PlayerCardHand hand = GetLocalPlayerHand();
            if (hand == null || !hand.SelectIndex(index))
            {
                return false;
            }

            OnLocalHandChanged?.Invoke();
            NotifyActiveCardChanged(hand.ActiveCard);
            return true;
        }

        public bool PromoteCardToActive(int fromIndex)
        {
            PlayerCardHand hand = GetLocalPlayerHand();
            if (hand == null || !hand.MoveToFront(fromIndex))
            {
                return false;
            }

            OnLocalHandChanged?.Invoke();
            NotifyActiveCardChanged(hand.ActiveCard);
            return true;
        }

        private void DealInitialCards()
        {
            playerHands.Clear();
            if (pictureCardCatalog == null || pictureCardCatalog.Cards == null || pictureCardCatalog.Cards.Count == 0)
            {
                Debug.LogWarning("[GameManager] PictureCardCatalog is missing or empty; no cards dealt.");
                return;
            }

            bool includeJoker = MatchSession.CurrentLevel == GameLevel.Level3;
            bool preferEasyFirst = MatchSession.CurrentLevel == GameLevel.Level1;
            int initialCardCount = MatchSession.CurrentLevel == GameLevel.Level1 ? 4 : 5;

            cardDeck = new PictureCardDeck(pictureCardCatalog, includeJoker);

            IReadOnlyList<MatchPlayerInfo> roster = MatchSession.Players;
            for (int i = 0; i < roster.Count; i++)
            {
                var hand = new PlayerCardHand();
                List<PictureCardDefinition> dealt = cardDeck.DrawCards(initialCardCount, preferEasyFirst);
                hand.SetInitialCards(dealt);
                playerHands[roster[i].boardIndex] = hand;
            }

            PlayerCardHand localHand = GetLocalPlayerHand();
            OnLocalHandChanged?.Invoke();
            OnActiveCardChanged?.Invoke(localHand != null ? localHand.ActiveCard : null);
        }

        public bool IsPlayerInShelter(int boardIndex)
        {
            if (MatchSession.CurrentLevel == GameLevel.Level1)
            {
                return false;
            }

            PlayerCardHand hand = GetPlayerHand(boardIndex);
            return hand != null && !hand.HasReceivedSecondBatch;
        }

        public bool ForceExitShelterForTest(int boardIndex)
        {
            if (MatchSession.CurrentLevel == GameLevel.Level1 || cardDeck == null)
            {
                return false;
            }

            PlayerCardHand hand = GetPlayerHand(boardIndex);
            if (hand == null || hand.HasReceivedSecondBatch)
            {
                return false;
            }

            while (hand.Cards.Count > 0)
            {
                if (!hand.FinishActiveCard(out _)) break;
            }

            List<PictureCardDefinition> nextThree = cardDeck.DrawCards(3, preferEasyFirst: false);
            hand.AddCards(nextThree, markSecondBatch: true);
            OnSecondCardBatchDealt?.Invoke(boardIndex);

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            if (local != null && local.boardIndex == boardIndex)
            {
                _isJokerTimerActive = false;
                _jokerRemainingSeconds = 0f;
                _lastActionWasDiscard = false;
                _lastActionWasHold = false;
                OnLocalHandChanged?.Invoke();
                NotifyActiveCardChanged(hand.ActiveCard);
            }

            return true;
        }

        public void GiveLocalJokerForTest()
        {
            if (pictureCardCatalog == null || pictureCardCatalog.Cards == null) return;
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            PlayerCardHand hand = local != null ? GetPlayerHand(local.boardIndex) : null;
            if (hand == null) return;

            PictureCardDefinition joker = null;
            for (int i = 0; i < pictureCardCatalog.Cards.Count; i++)
            {
                if (pictureCardCatalog.Cards[i] != null && pictureCardCatalog.Cards[i].isJoker)
                {
                    joker = pictureCardCatalog.Cards[i];
                    break;
                }
            }

            if (joker == null) return;
            cardDeck?.TryTakeSpecificCard(joker);
            hand.AddCard(joker);
            hand.MoveToFront(hand.Cards.Count - 1);
            OnLocalHandChanged?.Invoke();
            NotifyActiveCardChanged(hand.ActiveCard);
        }

        private void NotifyActiveCardChanged(PictureCardDefinition activeCard)
        {
            if (activeCard != null && activeCard.isJoker && !_isActiveCardHeld)
            {
                _isJokerTimerActive = true;
                _jokerRemainingSeconds = JokerDurationSeconds;
            }
            else if (activeCard == null || !activeCard.isJoker)
            {
                _isJokerTimerActive = false;
                _jokerRemainingSeconds = 0f;
            }

            OnActiveCardChanged?.Invoke(activeCard);
        }

        public bool FinishActiveCardForPlayer(int boardIndex)
        {
            PlayerCardHand hand = GetPlayerHand(boardIndex);
            if (hand == null || !hand.FinishActiveCard(out _))
            {
                return false;
            }

            if (MatchSession.CurrentLevel != GameLevel.Level1
                && !hand.HasReceivedSecondBatch
                && hand.Cards.Count == 0
                && cardDeck != null)
            {
                List<PictureCardDefinition> nextThree = cardDeck.DrawCards(3, preferEasyFirst: false);
                hand.AddCards(nextThree, markSecondBatch: true);
                OnSecondCardBatchDealt?.Invoke(boardIndex);
            }

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            if (local != null && local.boardIndex == boardIndex)
            {
                _isJokerTimerActive = false;
                _jokerRemainingSeconds = 0f;
                _lastActionWasDiscard = false;
                _lastActionWasHold = false;
                OnLocalHandChanged?.Invoke();
                NotifyActiveCardChanged(hand.ActiveCard);
            }

            return true;
        }

        public void NotifyLocalWordPlayed()
        {
            _lastActionWasDiscard = false;
            _lastActionWasHold = false;
        }

        public bool TryHoldActiveCard(out string error)
        {
            error = string.Empty;
            if (MatchSession.CurrentLevel != GameLevel.Level3)
            {
                error = "Hold is for Level 3 only.";
                return false;
            }

            if (_isActiveCardHeld)
            {
                error = $"This card is on Hold ({Mathf.CeilToInt(_holdRemainingSeconds)}s left).";
                return false;
            }

            PlayerCardHand hand = GetLocalPlayerHand();
            PictureCardDefinition active = hand != null ? hand.ActiveCard : null;
            if (active == null)
            {
                error = "You have no card to Hold.";
                return false;
            }

            if (active.isJoker)
            {
                error = "The Joker can't be put on Hold.";
                return false;
            }

            if (string.Equals(_lastHeldCardName, active.cardName, StringComparison.OrdinalIgnoreCase))
            {
                error = "You can't Hold the same card twice in a row.";
                return false;
            }

            _isActiveCardHeld = true;
            _holdRemainingSeconds = HoldDurationSeconds;
            _lastHeldCardName = active.cardName;
            _lastActionWasHold = true;
            _lastActionWasDiscard = false;

            OnLocalHandChanged?.Invoke();
            OnActiveCardChanged?.Invoke(null);
            return true;
        }

        public bool TryDiscardActiveCard(out string error)
        {
            error = string.Empty;
            if (MatchSession.CurrentLevel != GameLevel.Level3)
            {
                error = "Discard is for Level 3 only.";
                return false;
            }

            if (_isActiveCardHeld)
            {
                error = "You can't Discard a card on Hold.";
                return false;
            }

            if (_lastActionWasDiscard)
            {
                error = "You can't Discard twice in a row. Play a word first!";
                return false;
            }

            PlayerCardHand hand = GetLocalPlayerHand();
            PictureCardDefinition active = hand != null ? hand.ActiveCard : null;
            if (active == null)
            {
                error = "You have no card to Discard.";
                return false;
            }

            if (active.isJoker)
            {
                error = "The Joker can't be discarded.";
                return false;
            }

            if (!hand.RemoveCardAt(hand.SelectedIndex, out PictureCardDefinition discarded))
            {
                error = "Could not discard active card.";
                return false;
            }

            cardDeck?.AddToUsed(discarded);
            _lastActionWasDiscard = true;
            _lastActionWasHold = false;
            _lastDiscardTime = Time.unscaledTime;

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            bool inShelter = local != null && IsPlayerInShelter(local.boardIndex);
            bool hasBuyRemaining = inShelter ? (_buysInShelter < 1) : (_buysAfterShelter < 1);

            if (hasBuyRemaining)
            {
                if (inShelter) _discardsInShelter++;
                else _discardsAfterShelter++;
            }
            else if (cardDeck != null)
            {
                PictureCardDefinition replacement = cardDeck.DrawSingle(preferEasyFirst: false);
                if (replacement != null)
                {
                    hand.AddCard(replacement);
                    hand.MoveToFront(hand.Cards.Count - 1);
                }
            }

            OnLocalHandChanged?.Invoke();
            OnActiveCardChanged?.Invoke(hand.ActiveCard);
            return true;
        }

        public bool CanBuyCard(PictureCardDefinition cardToBuy, out string error)
        {
            error = string.Empty;
            if (MatchSession.CurrentLevel != GameLevel.Level3)
            {
                error = "Buy is for Level 3 only.";
                return false;
            }

            if (cardToBuy == null)
            {
                error = "Pick a card to buy first.";
                return false;
            }

            if (_isActiveCardHeld || _lastActionWasHold)
            {
                error = "You can't Buy right after a Hold.";
                return false;
            }

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            if (local == null)
            {
                error = "Local player not found.";
                return false;
            }

            PlayerCardHand hand = GetPlayerHand(local.boardIndex);
            if (hand == null || (hand.Cards.Count + hand.UsedCards.Count) >= 8)
            {
                error = "Your card spots are full.";
                return false;
            }

            bool inShelter = IsPlayerInShelter(local.boardIndex);
            if (inShelter && _buysInShelter >= _discardsInShelter)
            {
                error = "Discard a card first. Then buy a new one.";
                return false;
            }
            if (!inShelter && _buysAfterShelter >= _discardsAfterShelter)
            {
                error = "Discard a card first. Then buy a new one.";
                return false;
            }
            if (inShelter && _buysInShelter >= 1)
            {
                error = "You can only Buy 1 card in your first 5 cards.";
                return false;
            }

            if (!inShelter && _buysAfterShelter >= 1)
            {
                error = "You can only Buy 1 card in your last 3 cards.";
                return false;
            }

            if (local.points < cardToBuy.pointValue)
            {
                error = $"You need {cardToBuy.pointValue} coins to buy {cardToBuy.cardName}.";
                return false;
            }

            return true;
        }

        public bool TryBuyCard(PictureCardDefinition cardToBuy, out string error)
        {
            if (!CanBuyCard(cardToBuy, out error))
            {
                return false;
            }

            if (cardDeck == null || !cardDeck.TryTakeSpecificCard(cardToBuy))
            {
                error = "Oh no! Someone took that card.";
                return false;
            }

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            PlayerCardHand hand = GetPlayerHand(local.boardIndex);

            AddPlayerPoints(local.boardIndex, -cardToBuy.pointValue);
            hand.AddCard(cardToBuy);
            hand.MoveToFront(hand.Cards.Count - 1);
            _lastActionWasHold = false;
            _lastActionWasDiscard = false;

            if (IsPlayerInShelter(local.boardIndex))
            {
                _buysInShelter++;
            }
            else
            {
                _buysAfterShelter++;
            }

            OnLocalHandChanged?.Invoke();
            OnActiveCardChanged?.Invoke(hand.ActiveCard);
            return true;
        }

        public void ResetLevel3ActionLimitsForTest()
        {
            _isActiveCardHeld = false;
            _holdRemainingSeconds = 0f;
            _lastHeldCardName = string.Empty;
            _lastActionWasHold = false;
            _lastActionWasDiscard = false;
            _lastDiscardTime = -999f;
            _buysInShelter = 0;
            _buysAfterShelter = 0;
            _discardsInShelter = 0;
            _discardsAfterShelter = 0;
            PlayerCardHand localHand = GetLocalPlayerHand();
            OnLocalHandChanged?.Invoke();
            OnActiveCardChanged?.Invoke(localHand != null ? localHand.ActiveCard : null);
        }

        public bool AdvanceLevel()
        {
            return MatchSession.TryAdvanceLevel();
        }

        public void SetLevel(GameLevel level)
        {
            MatchSession.SetLevel(level);
        }

        public void AddPlayerPoints(int boardIndex, int delta)
        {
            if (delta == 0)
            {
                return;
            }

            IReadOnlyList<MatchPlayerInfo> roster = MatchSession.Players;
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].boardIndex == boardIndex)
                {
                    roster[i].points = Mathf.Max(0, roster[i].points + delta);
                    OnPlayerPointsChanged?.Invoke(roster[i]);
                    return;
                }
            }
        }

        public MatchPlayerInfo EndMatch()
        {
            if (IsMatchEnded)
            {
                return GetLeadingPlayer();
            }

            IsMatchEnded = true;
            MatchPlayerInfo winner = GetLeadingPlayer();
            OnMatchEnded?.Invoke(winner);
            return winner;
        }

        private MatchPlayerInfo GetLeadingPlayer()
        {
            IReadOnlyList<MatchPlayerInfo> roster = MatchSession.Players;
            if (roster == null || roster.Count == 0) return null;

            MatchPlayerInfo best = roster[0];
            for (int i = 1; i < roster.Count; i++)
            {
                if (roster[i] != null && (best == null || roster[i].points > best.points))
                {
                    best = roster[i];
                }
            }
            return best;
        }

        private void HandleSessionLevelChanged(GameLevel newLevel)
        {
            for (int i = 0; i < aiControllers.Count; i++)
            {
                aiControllers[i].SetLevel(newLevel);
            }

            OnLevelChanged?.Invoke(newLevel);
        }

        private void RebuildAIControllers()
        {
            aiControllers.Clear();
            IReadOnlyList<MatchPlayerInfo> roster = MatchSession.Players;
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].isAI)
                {
                    aiControllers.Add(new AIPlayerController(roster[i], MatchSession.CurrentLevel));
                }
            }
        }
    }
}
