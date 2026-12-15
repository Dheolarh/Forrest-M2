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

        [Header("Menu Panel & Buttons")]
        [SerializeField] private CanvasGroup menuGroup;
        [SerializeField] private RectTransform menuTransform;
        [SerializeField] private Button howCanIPlayButton;
        [SerializeField] private Button playWithFriendsButton;
        [SerializeField] private Button rulesBookButton;
        [SerializeField] private Button wordsDictionaryButton;

        [Header("Matchmaking Panel")]
        [SerializeField] private CanvasGroup matchmakingGroup;
        [SerializeField] private RectTransform matchmakingTransform;
        [SerializeField] private MatchmakingPanelController matchmakingPanelController;
        [SerializeField] private Button playOnlineButton;
        [SerializeField] private Button closeMatchmakingButton;

        [Header("Optional Future Panels")]
        [SerializeField] private CanvasGroup rulesGroup;
        [SerializeField] private RectTransform rulesTransform;
        [SerializeField] private Button closeRulesButton;
        [SerializeField] private CanvasGroup dictionaryGroup;
        [SerializeField] private RectTransform dictionaryTransform;
        [SerializeField] private Button closeDictionaryButton;

        [Header("Matchmaking Navigation")]
        [Tooltip("Seconds to wait while searching before finding an opponent.")]
        [SerializeField] private float matchmakingDuration = 2f;
        [SerializeField] private float foundOpponentHoldDuration = 6f;
        [SerializeField] private Sprite localPlayerAvatar;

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
            if (menuGroup == null)
            {
                Transform menuT = FindSceneObjectByName("Menu Panel");
                if (menuT != null)
                {
                    if (!menuT.TryGetComponent(out menuGroup))
                    {
                        menuGroup = menuT.gameObject.AddComponent<CanvasGroup>();
                    }
                    if (menuTransform == null)
                    {
                        menuTransform = menuT as RectTransform;
                    }
                }
            }

            // Initial setup: ensure Menu Panel is active and all other panels start hidden
            if (menuGroup != null)
            {
                menuGroup.gameObject.SetActive(true);
                menuGroup.alpha = 1f;
                menuGroup.blocksRaycasts = true;
                menuGroup.interactable = true;
            }
            if (menuTransform != null) menuTransform.localScale = Vector3.one;

            InitializePanel(settingsGroup, settingsTransform);
            InitializePanel(matchmakingGroup, matchmakingTransform);
            InitializePanel(rulesGroup, rulesTransform);
            InitializePanel(dictionaryGroup, dictionaryTransform);

            if (backdropGroup != null)
            {
                backdropGroup.alpha = 0f;
                backdropGroup.blocksRaycasts = false;
                backdropGroup.interactable = false;
            }

            if (playWithFriendsButton != null)
            {
                playWithFriendsButton.interactable = false;
            }

            // Hook button listeners
            if (openSettingsButton != null) openSettingsButton.onClick.AddListener(OpenSettings);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseSettings);
            if (howCanIPlayButton != null) howCanIPlayButton.onClick.AddListener(OpenMatchmaking);
            if (playOnlineButton != null) playOnlineButton.onClick.AddListener(OpenMatchmaking);
            if (closeMatchmakingButton != null) closeMatchmakingButton.onClick.AddListener(CloseMatchmaking);
            if (rulesBookButton != null) rulesBookButton.onClick.AddListener(OpenRules);
            if (closeRulesButton != null) closeRulesButton.onClick.AddListener(CloseRules);
            if (wordsDictionaryButton != null) wordsDictionaryButton.onClick.AddListener(OpenDictionary);
            if (closeDictionaryButton != null) closeDictionaryButton.onClick.AddListener(CloseDictionary);
        }

        private void OnDestroy()
        {
            CancelMatchmakingRoutine();

            if (openSettingsButton != null) openSettingsButton.onClick.RemoveListener(OpenSettings);
            if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(CloseSettings);
            if (howCanIPlayButton != null) howCanIPlayButton.onClick.RemoveListener(OpenMatchmaking);
            if (playOnlineButton != null) playOnlineButton.onClick.RemoveListener(OpenMatchmaking);
            if (closeMatchmakingButton != null) closeMatchmakingButton.onClick.RemoveListener(CloseMatchmaking);
            if (rulesBookButton != null) rulesBookButton.onClick.RemoveListener(OpenRules);
            if (closeRulesButton != null) closeRulesButton.onClick.RemoveListener(CloseRules);
            if (wordsDictionaryButton != null) wordsDictionaryButton.onClick.RemoveListener(OpenDictionary);
            if (closeDictionaryButton != null) closeDictionaryButton.onClick.RemoveListener(CloseDictionary);

            DOTween.Kill(this);
            if (backdropGroup != null) DOTween.Kill(backdropGroup);
            if (menuGroup != null) DOTween.Kill(menuGroup);
            if (settingsGroup != null) DOTween.Kill(settingsGroup);
            if (matchmakingGroup != null) DOTween.Kill(matchmakingGroup);
            if (rulesGroup != null) DOTween.Kill(rulesGroup);
            if (dictionaryGroup != null) DOTween.Kill(dictionaryGroup);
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

        public void OpenRules()
        {
            OpenModal(rulesGroup, rulesTransform);
        }

        public void CloseRules()
        {
            CloseModal(rulesGroup, rulesTransform);
        }

        public void OpenDictionary()
        {
            OpenModal(dictionaryGroup, dictionaryTransform);
        }

        public void CloseDictionary()
        {
            CloseModal(dictionaryGroup, dictionaryTransform);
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

            if (matchmakingPanelController == null && matchmakingGroup != null)
            {
                matchmakingGroup.TryGetComponent(out matchmakingPanelController);
            }
            if (matchmakingPanelController != null)
            {
                matchmakingPanelController.BeginSearching(localPlayerAvatar);
            }

            CancelMatchmakingRoutine();
            matchmakingRoutine = StartCoroutine(MatchmakingCountdown());
        }

        public void CloseMatchmaking()
        {
            CancelMatchmakingRoutine();
            if (matchmakingPanelController != null)
            {
                matchmakingPanelController.StopSearchingAnimations();
            }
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

            Sprite resolvedPlayerAvatar = localPlayerAvatar != null
                ? localPlayerAvatar
                : (matchmakingPanelController != null ? matchmakingPanelController.PlayerAvatarSprite : null);

            AIMatchmaker.CreatePrototypeMatch(selectedGameMode, startingLevel, aiOpponentCount, aiAvatarCatalog, resolvedPlayerAvatar);

            if (matchmakingPanelController != null)
            {
                MatchPlayerInfo localPlayer = MatchSession.GetLocalPlayer();
                if (localPlayer != null)
                {
                    localPlayer.avatarBgColor = matchmakingPanelController.PlayerBgColor;
                }

                MatchPlayerInfo foundAi = null;
                var players = MatchSession.Players;
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && players[i].isAI)
                    {
                        foundAi = players[i];
                        break;
                    }
                }
                matchmakingPanelController.ShowOpponentFound(localPlayer, foundAi);
                float hold = Mathf.Max(foundOpponentHoldDuration, matchmakingPanelController.FoundRevealDuration);
                if (hold > 0f)
                {
                    yield return new WaitForSeconds(hold);
                }
            }

            isLoadingScene = true;
            matchmakingRoutine = null;
            if (SceneCurtainController.Instance != null)
            {
                SceneCurtainController.Instance.TransitionToScene(gameSceneName);
            }
            else
            {
                SceneManager.LoadSceneAsync(gameSceneName);
            }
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

            HideOtherPanels(group);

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

            // 2. Restore Menu Panel & Fade Out Backdrop if no other modal is active
            if (activeModal == group)
            {
                activeModal = null;

                if (menuGroup != null)
                {
                    menuGroup.gameObject.SetActive(true);
                    menuGroup.blocksRaycasts = true;
                    menuGroup.interactable = true;
                    menuGroup.DOFade(1f, modalTransitionDuration).SetEase(Ease.OutCubic).SetTarget(this);
                    if (menuTransform != null)
                    {
                        menuTransform.localScale = Vector3.one * 0.96f;
                        menuTransform.DOScale(Vector3.one, modalTransitionDuration).SetEase(Ease.OutCubic).SetTarget(this);
                    }
                }

                if (backdropGroup != null)
                {
                    backdropGroup.blocksRaycasts = false;
                    backdropGroup.interactable = false;
                    backdropGroup.DOFade(0f, modalTransitionDuration).SetEase(Ease.InQuad).SetTarget(this);
                }
            }
        }

        private void HideOtherPanels(CanvasGroup except)
        {
            HidePanelImmediate(menuGroup, except);
            HidePanelImmediate(settingsGroup, except);
            HidePanelImmediate(matchmakingGroup, except);
            HidePanelImmediate(rulesGroup, except);
            HidePanelImmediate(dictionaryGroup, except);
        }

        private static void HidePanelImmediate(CanvasGroup panel, CanvasGroup except)
        {
            if (panel == null || panel == except) return;
            DOTween.Kill(panel);
            panel.alpha = 0f;
            panel.blocksRaycasts = false;
            panel.interactable = false;
            panel.gameObject.SetActive(false);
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
