using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Forest.Board;
using Forest.GameSystem;
using Forest.GameSystem.Cards;
using Forest.UI.Game;
using TMPro;
using UnityEngine;

namespace Forest.AISystem
{
    [DisallowMultipleComponent]
    public sealed class AIPlayController : MonoBehaviour
    {
        [Header("AI Pacing")]
        [SerializeField] private float initialDelaySeconds = 20f;
        [SerializeField] private float minThinkSeconds = 30f;
        [SerializeField] private float preferredMinSeconds = 60f;
        [SerializeField] private float maxThinkSeconds = 120f;
        [SerializeField] [Range(0f, 1f)] private float preferredRangeWeight = 0.8f;
        [SerializeField] [Range(0f, 1f)] private float sayItSuccessChance = 0.85f;

        [Header("Optional Notification Banner")]
        [SerializeField] private TMP_Text notificationBannerText;
        [SerializeField] private GameObject notificationBannerFrame;

        private readonly List<char> _aiTilesBuffer = new List<char>(TileRackController.MaxRackTiles);
        private readonly Dictionary<int, HashSet<string>> _claimedTargetsByAI = new Dictionary<int, HashSet<string>>(3);
        private readonly Dictionary<int, HashSet<string>> _claimedLinksByAI = new Dictionary<int, HashSet<string>>(3);
        private readonly HashSet<int> _boardsWithVisitorTile = new HashSet<int>();
        private readonly System.Random _rng = new System.Random();

        private Coroutine _loopCoroutine;
        private bool _forrestSprintStarted;

        private void Awake()
        {
            ResolveBannerText();
            if (notificationBannerText != null)
            {
                notificationBannerText.text = string.Empty;
            }
            if (notificationBannerFrame != null)
            {
                notificationBannerFrame.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_loopCoroutine == null)
            {
                _loopCoroutine = StartCoroutine(AITurnLoop());
            }
        }

        private void OnDisable()
        {
            if (_loopCoroutine != null)
            {
                StopCoroutine(_loopCoroutine);
                _loopCoroutine = null;
            }
        }

        private IEnumerator AITurnLoop()
        {
            if (initialDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(initialDelaySeconds);
            }

            int nextAiCursor = 0;
            while (enabled)
            {
                if (GameManager.Instance != null && GameManager.Instance.IsMatchEnded)
                {
                    yield break;
                }

                float wait = SampleThinkDuration();
                yield return new WaitForSeconds(wait);

                if (GameManager.Instance != null && GameManager.Instance.IsMatchEnded)
                {
                    yield break;
                }

                MatchPlayerInfo ai = PickNextAIOpponent(ref nextAiCursor);
                if (ai != null)
                {
                    ExecuteAITurn(ai);
                }
            }
        }

        private float SampleThinkDuration()
        {
            float min = Mathf.Max(1f, minThinkSeconds);
            float max = Mathf.Max(min, maxThinkSeconds);
            float prefMin = Mathf.Clamp(preferredMinSeconds, min, max);

            if (Random.value <= preferredRangeWeight)
            {
                return Random.Range(prefMin, max);
            }

            return Random.Range(min, prefMin);
        }

        private MatchPlayerInfo PickNextAIOpponent(ref int cursor)
        {
            IReadOnlyList<MatchPlayerInfo> players = MatchSession.Players;
            if (players == null || players.Count == 0) return null;

            int count = players.Count;
            for (int offset = 0; offset < count; offset++)
            {
                int idx = (cursor + offset) % count;
                if (players[idx] != null && players[idx].isAI)
                {
                    cursor = (idx + 1) % count;
                    return players[idx];
                }
            }
            return null;
        }

        public void EvaluateVisitorHelpTile(MatchPlayerInfo ai, int boardId, int col, int row)
        {
            if (ai == null) return;
            BoardManager boardManager = BoardManager.Instance;
            TileRackController rack = TileRackController.Instance;
            GameManager gameManager = GameManager.Instance;
            if (boardManager == null || rack == null || gameManager == null) return;

            BoardGrid grid = boardManager.GetGrid(boardId);
            if (grid == null) return;

            rack.GetOpponentRackLetters(ai.boardIndex, _aiTilesBuffer);
            PlayerCardHand aiHand = gameManager.GetPlayerHand(ai.boardIndex);
            PictureCardDefinition activeCard = aiHand != null ? aiHand.ActiveCard : null;
            string cardName = activeCard != null ? activeCard.cardName : string.Empty;
            bool isJoker = activeCard != null && activeCard.isJoker;

            AIPlayCandidate candidate = AIWordSolver.TryFindPlay(
                grid,
                boardManager.Dictionary,
                cardName,
                isJoker,
                _aiTilesBuffer,
                _rng);

            if (candidate == null)
            {
                boardManager.DiscardBoardTile(boardId, col, row);
                if (notificationBannerText != null)
                {
                    if (notificationBannerFrame != null) notificationBannerFrame.SetActive(true);
                    notificationBannerText.text = $"{ai.playerName} could not use your tile. It was thrown away.";
                }
            }
            else
            {
                _boardsWithVisitorTile.Add(boardId);
            }
        }

        private void ExecuteAITurn(MatchPlayerInfo ai)
        {
            BoardManager boardManager = BoardManager.Instance;
            TileRackController rack = TileRackController.Instance;
            GameManager gameManager = GameManager.Instance;
            if (boardManager == null || rack == null || gameManager == null) return;

            PlayerCardHand aiHand = gameManager.GetPlayerHand(ai.boardIndex);
            if (aiHand != null && aiHand.Cards.Count == 0)
            {
                return;
            }

            int boardId = ai.boardIndex + 1;
            BoardGrid grid = boardManager.GetGrid(boardId);
            if (grid == null) return;

            rack.GetOpponentRackLetters(ai.boardIndex, _aiTilesBuffer);
            if (_aiTilesBuffer.Count == 0)
            {
                rack.RefillOpponentRack(ai.boardIndex);
                rack.GetOpponentRackLetters(ai.boardIndex, _aiTilesBuffer);
                if (_aiTilesBuffer.Count == 0) return;
            }

            PictureCardDefinition activeCard = aiHand != null ? aiHand.ActiveCard : null;
            string cardName = activeCard != null ? activeCard.cardName : string.Empty;
            int cardWeight = activeCard != null ? activeCard.pointValue : 0;
            bool isJoker = activeCard != null && activeCard.isJoker;

            AIPlayCandidate candidate = AIWordSolver.TryFindPlay(
                grid,
                boardManager.Dictionary,
                cardName,
                isJoker,
                _aiTilesBuffer,
                _rng);

            if (candidate == null)
            {
                rack.SwapOpponentTiles(ai.boardIndex, 3);
                return;
            }

            if (!_claimedTargetsByAI.TryGetValue(ai.boardIndex, out var claimedTargets))
            {
                claimedTargets = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                _claimedTargetsByAI[ai.boardIndex] = claimedTargets;
            }

            if (!_claimedLinksByAI.TryGetValue(ai.boardIndex, out var claimedLinks))
            {
                claimedLinks = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                _claimedLinksByAI[ai.boardIndex] = claimedLinks;
            }

            bool didSaySentence = (candidate.MatchKind == WordCardMatchKind.TargetWord || candidate.MatchKind == WordCardMatchKind.CardLink)
                && Random.value <= sayItSuccessChance;

            if (!boardManager.TryPlayWordOnBoard(
                boardId,
                candidate.Placements,
                cardName,
                cardWeight,
                isJoker,
                didSaySentence,
                claimedTargets,
                claimedLinks,
                out ScoreBreakdown score,
                out bool finishedCard))
            {
                return;
            }

            for (int i = 0; i < candidate.Placements.Count; i++)
            {
                rack.TryConsumeOpponentTile(ai.boardIndex, candidate.Placements[i].Letter);
            }
            rack.RefillOpponentRack(ai.boardIndex);

            if (finishedCard)
            {
                gameManager.FinishActiveCardForPlayer(ai.boardIndex);
            }

            if (score != null && score.TotalScore > 0)
            {
                gameManager.AddPlayerPoints(ai.boardIndex, score.TotalScore);
            }

            if (finishedCard && didSaySentence && _boardsWithVisitorTile.Remove(boardId))
            {
                MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                if (local != null)
                {
                    gameManager.AddPlayerPoints(local.boardIndex, 2);
                }
            }

            if (notificationBannerText != null && score != null)
            {
                if (notificationBannerFrame != null)
                {
                    notificationBannerFrame.SetActive(true);
                    notificationBannerFrame.transform.DOComplete();
                    notificationBannerFrame.transform.DOPunchScale(new Vector3(0.06f, 0.06f, 0f), 0.25f, 6, 0.5f).SetUpdate(true);
                }
                notificationBannerText.text = $"{ai.playerName} played <color=red>{candidate.Word}</color> (+{score.TotalScore})";
            }

            bool aiFinishedAll = aiHand != null && aiHand.Cards.Count == 0
                && (MatchSession.CurrentLevel == GameLevel.Level1 || aiHand.HasReceivedSecondBatch);
            if (aiFinishedAll)
            {
                HandleAIFinishedAllCards(ai, gameManager);
            }
        }

        private void HandleAIFinishedAllCards(MatchPlayerInfo ai, GameManager gameManager)
        {
            if (gameManager.IsMatchEnded) return;

            bool useFinishSprint = MatchSession.CurrentLevel != GameLevel.Level1
                && MatchSession.CurrentMode == GameMode.Standard;

            if (useFinishSprint)
            {
                if (_forrestSprintStarted) return;
                _forrestSprintStarted = true;

                GameHudController hud = FindFirstObjectByType<GameHudController>();
                if (hud != null)
                {
                    hud.OnTimerExpired -= HandleAISprintExpired;
                    hud.OnTimerExpired += HandleAISprintExpired;
                    hud.StartTimer();
                }

                if (notificationBannerText != null)
                {
                    if (notificationBannerFrame != null) notificationBannerFrame.SetActive(true);
                    notificationBannerText.text = $"{ai.playerName} called <color=red>FORREST!</color> 90 seconds left!";
                }
                return;
            }

            MatchPlayerInfo winner = gameManager.EndMatch();
            if (notificationBannerText != null)
            {
                if (notificationBannerFrame != null) notificationBannerFrame.SetActive(true);
                notificationBannerText.text = winner != null
                    ? $"{ai.playerName} is done! {winner.playerName} wins with {winner.points} points!"
                    : $"{ai.playerName} finished!";
            }
        }

        private void HandleAISprintExpired()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsMatchEnded) return;
            MatchPlayerInfo winner = GameManager.Instance.EndMatch();
            if (notificationBannerText != null)
            {
                if (notificationBannerFrame != null) notificationBannerFrame.SetActive(true);
                notificationBannerText.text = winner != null
                    ? $"Time is up! {winner.playerName} wins with {winner.points} points!"
                    : "Time's up!";
            }
        }

        private void ResolveBannerText()
        {
            if (notificationBannerText != null && notificationBannerFrame != null) return;

            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Notification Section")
                {
                    if (notificationBannerText == null)
                    {
                        notificationBannerText = all[i].GetComponentInChildren<TMP_Text>(true);
                    }
                    if (notificationBannerFrame == null)
                    {
                        Transform frame = all[i].Find("Frame");
                        if (frame != null) notificationBannerFrame = frame.gameObject;
                    }
                    return;
                }
            }
        }
    }
}
