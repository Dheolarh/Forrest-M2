using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Forest.AISystem;
using Forest.GameSystem;

namespace Forest.UI.Menu
{
    /// <summary>
    /// Coordinates Main Menu panels and modal navigation:
    /// 1. First-time player onboarding (requires name >= 3 characters).
    /// 2. Soft blur/fade backdrop blocker for overlay modals.
    /// 3. Settings panel open & close.
    /// 4. Matchmaking panel open & close.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Backdrop & Blur")]
        [Tooltip("Full-screen backdrop overlay (CanvasGroup) that dims/blurs background and blocks raycasts to UIPanel.")]
        [SerializeField] private CanvasGroup backdropGroup;

        [Header("Settings Panel")]
        [SerializeField] private CanvasGroup settingsGroup;
        [SerializeField] private RectTransform settingsTransform;
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private Button closeSettingsButton;

        [Header("Matchmaking Panel")]
        [SerializeField] private CanvasGroup matchmakingGroup;
        [SerializeField] private RectTransform matchmakingTransform;
        [SerializeField] private Button playOnlineButton;
        [SerializeField] private Button closeMatchmakingButton;

        [Header("Matchmaking Navigation")]
        [Tooltip("Seconds to wait after the matchmaking panel is shown before loading the game scene.")]
        [SerializeField] private float matchmakingDuration = 3f;

        [Tooltip("Name of the scene to load (must be included in Build Settings > Scenes In Build).")]
        [SerializeField] private string gameSceneName = "Game";

        [Header("Prototype AI Matchmaking")]
        [SerializeField] private GameMode selectedGameMode = GameMode.Standard;
        [SerializeField] private GameLevel startingLevel = GameLevel.Level1;
        [SerializeField] [Range(1, 3)] private int aiOpponentCount = 1;
        [SerializeField] private AIAvatarCatalog aiAvatarCatalog;

        [Header("Animation Tuning")]
        [SerializeField] private float modalTransitionDuration = 0.35f;

        private CanvasGroup activeModal;
        private Coroutine matchmakingRoutine;
        private bool isLoadingScene;

        private void Awake()
        {
            // Initial setup: ensure all overlay modals start hidden
            InitializePanel(settingsGroup, settingsTransform);
            InitializePanel(matchmakingGroup, matchmakingTransform);

            if (backdropGroup != null)
            {
                backdropGroup.alpha = 0f;
                backdropGroup.blocksRaycasts = false;
                backdropGroup.interactable = false;
            }

            // Hook button listeners
            if (openSettingsButton != null)
            {
                openSettingsButton.onClick.AddListener(OpenSettings);
            }

            if (closeSettingsButton != null)
            {
                closeSettingsButton.onClick.AddListener(CloseSettings);
            }

            if (playOnlineButton != null)
            {
                playOnlineButton.onClick.AddListener(OpenMatchmaking);
            }

            if (closeMatchmakingButton != null)
            {
                closeMatchmakingButton.onClick.AddListener(CloseMatchmaking);
            }
        }

        private void OnDestroy()
        {
            CancelMatchmakingRoutine();

            if (openSettingsButton != null) openSettingsButton.onClick.RemoveListener(OpenSettings);
            if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(CloseSettings);
            if (playOnlineButton != null) playOnlineButton.onClick.RemoveListener(OpenMatchmaking);
            if (closeMatchmakingButton != null) closeMatchmakingButton.onClick.RemoveListener(CloseMatchmaking);

            DOTween.Kill(this);
            if (backdropGroup != null) DOTween.Kill(backdropGroup);
            if (settingsGroup != null) DOTween.Kill(settingsGroup);
            if (matchmakingGroup != null) DOTween.Kill(matchmakingGroup);
        }

        #region Settings Flow

        public void OpenSettings()
        {
            OpenModal(settingsGroup, settingsTransform);
        }

        public void CloseSettings()
        {
            CloseModal(settingsGroup, settingsTransform);
        }

        #endregion

        #region Matchmaking Flow

        public void SetGameMode(GameMode mode)
        {
            selectedGameMode = mode;
        }

        public void OpenMatchmaking()
        {
            OpenModal(matchmakingGroup, matchmakingTransform);

            CancelMatchmakingRoutine();
            matchmakingRoutine = StartCoroutine(MatchmakingCountdown());
        }

        public void CloseMatchmaking()
        {
            CancelMatchmakingRoutine();
            CloseModal(matchmakingGroup, matchmakingTransform);
        }

        private IEnumerator MatchmakingCountdown()
        {
            float wait = matchmakingDuration > 0f ? matchmakingDuration : 0f;
            if (wait > 0f)
            {
                yield return new WaitForSeconds(wait);
            }

            // Guard against double-loading (e.g. repeated Play Online presses).
            if (isLoadingScene || string.IsNullOrEmpty(gameSceneName)) yield break;

            isLoadingScene = true;
            matchmakingRoutine = null;
            AIMatchmaker.CreatePrototypeMatch(selectedGameMode, startingLevel, aiOpponentCount, aiAvatarCatalog);
            SceneManager.LoadSceneAsync(gameSceneName);
        }

        private void CancelMatchmakingRoutine()
        {
            if (matchmakingRoutine != null)
            {
                StopCoroutine(matchmakingRoutine);
                matchmakingRoutine = null;
            }
        }

        #endregion

        #region Modal Transitions (Soft Blur & Fade)

        private void OpenModal(CanvasGroup group, RectTransform rect)
        {
            if (group == null) return;

            activeModal = group;
            group.gameObject.SetActive(true);

            // 1. Soft Backdrop Blur / Fade In
            if (backdropGroup != null)
            {
                backdropGroup.blocksRaycasts = true;
                backdropGroup.interactable = true;
                backdropGroup.DOFade(1f, modalTransitionDuration).SetEase(Ease.OutQuad).SetTarget(this);
            }

            // 2. Soft Modal Pop & Fade In
            group.blocksRaycasts = true;
            group.interactable = true;
            group.DOFade(1f, modalTransitionDuration).SetEase(Ease.OutCubic).SetTarget(this);

            if (rect != null)
            {
                rect.localScale = Vector3.one * 0.94f;
                rect.DOScale(Vector3.one, modalTransitionDuration).SetEase(Ease.OutCubic).SetTarget(this);
            }
        }

        private void CloseModal(CanvasGroup group, RectTransform rect)
        {
            if (group == null) return;

            group.blocksRaycasts = false;
            group.interactable = false;

            // 1. Soft Modal Pop & Fade Out
            group.DOFade(0f, modalTransitionDuration).SetEase(Ease.InQuad).SetTarget(this)
                .OnComplete(() => group.gameObject.SetActive(false));

            if (rect != null)
            {
                rect.DOScale(Vector3.one * 0.94f, modalTransitionDuration).SetEase(Ease.InQuad).SetTarget(this);
            }

            // 2. Fade Out Backdrop if no other modal is active
            if (activeModal == group)
            {
                activeModal = null;

                if (backdropGroup != null)
                {
                    backdropGroup.blocksRaycasts = false;
                    backdropGroup.interactable = false;
                    backdropGroup.DOFade(0f, modalTransitionDuration).SetEase(Ease.InQuad).SetTarget(this);
                }
            }
        }

        private void InitializePanel(CanvasGroup group, RectTransform rect)
        {
            if (group == null) return;

            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            if (rect != null)
            {
                rect.localScale = Vector3.one * 0.94f;
            }

            group.gameObject.SetActive(false);
        }

        private void HideInstant(CanvasGroup group)
        {
            if (group == null) return;

            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            group.gameObject.SetActive(false);
        }

        #endregion
    }
}
