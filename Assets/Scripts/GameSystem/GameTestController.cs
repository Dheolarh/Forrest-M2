using Forest.UI.Game;
using UnityEngine;

namespace Forest.GameSystem
{
    [DisallowMultipleComponent]
    public sealed class GameTestController : MonoBehaviour
    {
        [Header("=== LEVEL 1 (BASIC) ===")]
        [SerializeField] private bool switchToLevel1;
        [SerializeField] private bool finishActiveCard;

        [Header("=== LEVEL 2: BEFORE SEED VISIT (SHELTER - 5 CARDS) ===")]
        [SerializeField] private bool switchToLevel2;
        [SerializeField] private bool bypassShelterForHelp;
        [SerializeField] private bool exitShelterDealLast3;

        [Header("=== LEVEL 2: SEED VISIT & AFTER (LAST 3 CARDS) ===")]
        [SerializeField] private bool triggerAISeedVisit;
        [SerializeField] private bool aiExitShelterDealLast3;

        [Header("=== LEVEL 3 (FORREST: HOLD / BUY / DISCARD / JOKER) ===")]
        [SerializeField] private bool switchToLevel3;
        [SerializeField] private bool give20Coins;
        [SerializeField] private bool drawJokerCard;
        [SerializeField] private bool resetHoldBuyDiscardLimits;

        private bool _lastBypassShelter;

        private void Update()
        {
            if (switchToLevel1)
            {
                switchToLevel1 = false;
                ApplyLevel(GameLevel.Level1);
            }
            if (finishActiveCard)
            {
                finishActiveCard = false;
                FinishLocalCard();
            }

            if (switchToLevel2)
            {
                switchToLevel2 = false;
                ApplyLevel(GameLevel.Level2);
            }
            if (bypassShelterForHelp != _lastBypassShelter)
            {
                _lastBypassShelter = bypassShelterForHelp;
                var helping = FindFirstObjectByType<HelpingStateController>(FindObjectsInactive.Include);
                if (helping != null)
                {
                    helping.SetBypassShelter(bypassShelterForHelp);
                }
            }
            if (exitShelterDealLast3)
            {
                exitShelterDealLast3 = false;
                ExitShelter();
            }
            if (triggerAISeedVisit)
            {
                triggerAISeedVisit = false;
                TriggerAISeedVisit();
            }
            if (aiExitShelterDealLast3)
            {
                aiExitShelterDealLast3 = false;
                ExitAIShelter();
            }

            if (switchToLevel3)
            {
                switchToLevel3 = false;
                ApplyLevel(GameLevel.Level3);
            }
            if (give20Coins)
            {
                give20Coins = false;
                GiveCoins(20);
            }
            if (drawJokerCard)
            {
                drawJokerCard = false;
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.GiveLocalJokerForTest();
                }
            }
            if (resetHoldBuyDiscardLimits)
            {
                resetHoldBuyDiscardLimits = false;
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResetLevel3ActionLimitsForTest();
                }
            }
        }

        [ContextMenu("Switch to Level 1")]
        public void TestLevel1() => ApplyLevel(GameLevel.Level1);

        [ContextMenu("Switch to Level 2")]
        public void TestLevel2() => ApplyLevel(GameLevel.Level2);

        [ContextMenu("Switch to Level 3")]
        public void TestLevel3() => ApplyLevel(GameLevel.Level3);

        [ContextMenu("Give +20 Coins")]
        public void TestGive20Coins() => GiveCoins(20);

        [ContextMenu("Trigger AI Seed Visit")]
        public void TestAISeedVisit() => TriggerAISeedVisit();

        private void ApplyLevel(GameLevel level)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetLevel(level);
            }
            else
            {
                MatchSession.SetLevel(level);
            }
        }

        private void GiveCoins(int amount)
        {
            if (GameManager.Instance == null) return;
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            int boardIndex = local != null ? local.boardIndex : 0;
            GameManager.Instance.AddPlayerPoints(boardIndex, amount);
        }

        private void FinishLocalCard()
        {
            if (GameManager.Instance == null) return;
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            int boardIndex = local != null ? local.boardIndex : 0;
            GameManager.Instance.FinishActiveCardForPlayer(boardIndex);
        }

        private void ExitShelter()
        {
            if (GameManager.Instance == null) return;
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            int boardIndex = local != null ? local.boardIndex : 0;
            GameManager.Instance.ForceExitShelterForTest(boardIndex);
        }

        private void ExitAIShelter()
        {
            if (GameManager.Instance == null) return;
            var players = MatchSession.Players;
            if (players == null) return;

            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].isAI)
                {
                    GameManager.Instance.ForceExitShelterForTest(players[i].boardIndex);
                }
            }
        }

        private void TriggerAISeedVisit()
        {
            var stuck = FindFirstObjectByType<StuckHelpController>(FindObjectsInactive.Include);
            if (stuck != null)
            {
                stuck.TestSeedVisitOffer();
            }
        }
    }
}
