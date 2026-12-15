using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Forest.GameSystem;

namespace Forest.UI.Game
{
    [Serializable]
    public struct PlayerHudSlot
    {
        public Image avatarImage;
        public Image avatarBackgroundImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI pointsText;
    }

    [DisallowMultipleComponent]
    public sealed class GameHudController : MonoBehaviour
    {
        [Header("Player Slots")]
        [SerializeField] private PlayerHudSlot localPlayerSlot;
        [SerializeField] private PlayerHudSlot[] opponentSlots;

        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private float standardTimerSeconds = 90f;
        [SerializeField] private bool startTimerOnStart = false;
        [SerializeField] private bool hideTimerInFamilyMode = false;
        [SerializeField] private string familyModeTimeLabel = "--:--";

        private float remainingSeconds;
        private float elapsedSeconds;
        private int lastDisplayedSeconds = -1;
        private bool isTimerRunning;
        private bool isCountUpMode;

        public bool IsTimerRunning => isTimerRunning;
        public float RemainingSeconds => remainingSeconds;

        public event Action OnTimerExpired;

        private void OnEnable()
        {
            MatchSession.OnMatchStarted += RefreshAllSlots;
            MatchSession.OnLevelChanged += HandleLevelChanged;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerPointsChanged += HandlePlayerPointsChanged;
                GameManager.Instance.OnMatchEnded += HandleMatchEnded;
            }
        }

        private void OnDisable()
        {
            MatchSession.OnMatchStarted -= RefreshAllSlots;
            MatchSession.OnLevelChanged -= HandleLevelChanged;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerPointsChanged -= HandlePlayerPointsChanged;
                GameManager.Instance.OnMatchEnded -= HandleMatchEnded;
            }
        }

        private void HandleLevelChanged(GameLevel level)
        {
            InitializeTimer();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerPointsChanged -= HandlePlayerPointsChanged;
                GameManager.Instance.OnPlayerPointsChanged += HandlePlayerPointsChanged;
                GameManager.Instance.OnMatchEnded -= HandleMatchEnded;
                GameManager.Instance.OnMatchEnded += HandleMatchEnded;
            }

            RefreshAllSlots();
            InitializeTimer();
        }

        private void Update()
        {
            if (!isTimerRunning)
            {
                return;
            }

            if (isCountUpMode)
            {
                elapsedSeconds += Time.deltaTime;
                int wholeElapsed = Mathf.FloorToInt(elapsedSeconds);
                if (wholeElapsed != lastDisplayedSeconds)
                {
                    UpdateTimerText(wholeElapsed);
                }
                return;
            }

            remainingSeconds -= Time.deltaTime;
            if (remainingSeconds <= 0f)
            {
                remainingSeconds = 0f;
                isTimerRunning = false;
                UpdateTimerText(0);
                OnTimerExpired?.Invoke();
                return;
            }

            int wholeSeconds = Mathf.CeilToInt(remainingSeconds);
            if (wholeSeconds != lastDisplayedSeconds)
            {
                UpdateTimerText(wholeSeconds);
            }
        }

        public void RefreshAllSlots()
        {
            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            BindSlot(localPlayerSlot, local);

            if (opponentSlots == null || opponentSlots.Length == 0)
            {
                return;
            }

            IReadOnlyList<MatchPlayerInfo> roster = MatchSession.Players;
            int opponentIndex = 0;
            for (int i = 0; i < roster.Count && opponentIndex < opponentSlots.Length; i++)
            {
                if (!roster[i].isAI)
                {
                    continue;
                }

                BindSlot(opponentSlots[opponentIndex], roster[i]);
                opponentIndex++;
            }
        }

        public void StartTimer(float durationSeconds = -1f)
        {
            if (MatchSession.CurrentMode == GameMode.Family)
            {
                return;
            }

            isCountUpMode = false;
            remainingSeconds = durationSeconds > 0f ? durationSeconds : standardTimerSeconds;
            isTimerRunning = true;
            lastDisplayedSeconds = -1;
            UpdateTimerText(Mathf.CeilToInt(remainingSeconds));
        }

        public void StopTimer()
        {
            isTimerRunning = false;
        }

        private void InitializeTimer()
        {
            if (timeText == null)
            {
                return;
            }

            if (MatchSession.CurrentLevel == GameLevel.Level1
                || MatchSession.CurrentLevel == GameLevel.Level2
                || MatchSession.CurrentLevel == GameLevel.Level3)
            {
                timeText.gameObject.SetActive(true);
                isCountUpMode = true;
                elapsedSeconds = 0f;
                lastDisplayedSeconds = -1;
                UpdateTimerText(0);
                isTimerRunning = true;
                return;
            }

            isCountUpMode = false;
            if (MatchSession.CurrentMode == GameMode.Family)
            {
                isTimerRunning = false;
                if (hideTimerInFamilyMode)
                {
                    timeText.gameObject.SetActive(false);
                }
                else
                {
                    timeText.gameObject.SetActive(true);
                    timeText.text = familyModeTimeLabel;
                }
                return;
            }

            timeText.gameObject.SetActive(true);
            remainingSeconds = standardTimerSeconds;
            lastDisplayedSeconds = -1;
            UpdateTimerText(Mathf.CeilToInt(remainingSeconds));
            isTimerRunning = startTimerOnStart;
        }

        private void HandleMatchEnded(MatchPlayerInfo winner)
        {
            StopTimer();
        }

        private void HandlePlayerPointsChanged(MatchPlayerInfo player)
        {
            if (player == null)
            {
                return;
            }

            if (!player.isAI)
            {
                UpdatePointsText(localPlayerSlot, player.points);
                return;
            }

            RefreshAllSlots();
        }

        private static void BindSlot(PlayerHudSlot slot, MatchPlayerInfo info)
        {
            if (info == null)
            {
                return;
            }

            if (slot.avatarImage != null && info.avatar != null)
            {
                slot.avatarImage.sprite = info.avatar;
            }

            Image bgImage = slot.avatarBackgroundImage;
            if (bgImage == null && slot.avatarImage != null && slot.avatarImage.transform.parent != null)
            {
                slot.avatarImage.transform.parent.TryGetComponent(out bgImage);
            }
            if (bgImage != null)
            {
                bgImage.color = info.avatarBgColor;
            }

            if (slot.nameText != null)
            {
                slot.nameText.text = info.playerName;
            }

            UpdatePointsText(slot, info.points);
        }

        private static void UpdatePointsText(PlayerHudSlot slot, int points)
        {
            if (slot.pointsText != null)
            {
                slot.pointsText.text = points.ToString();
            }
        }

        private void UpdateTimerText(int totalSeconds)
        {
            lastDisplayedSeconds = totalSeconds;
            if (timeText == null)
            {
                return;
            }

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timeText.SetText("{0:00}:{1:00}", minutes, seconds);
        }
    }
}
