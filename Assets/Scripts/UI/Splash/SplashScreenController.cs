using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;
using Forest.Core;

namespace Forest.UI.Splash
{
    /// <summary>
    /// Splash screen coordinator:
    /// 1. Company logo performs a slow fade-in.
    /// 2. Attached image next to company logo becomes active and slides up to its authored position.
    /// 3. Holds Company Logo & attached image for {companyLogoDuration} seconds.
    /// 4. Crossfades to Game Logo animation using DOTween.
    /// 5. Holds Game Logo for {gameLogoHoldDuration} seconds.
    /// 6. Smoothly transitions to the Menu scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SplashScreenController : MonoBehaviour
    {
        [Header("UI Groups")]
        [Tooltip("CanvasGroup for the company logo / panel.")]
        [SerializeField] private CanvasGroup companyLogoGroup;

        [Tooltip("RectTransform of the image attached next to the company logo that slides up into position.")]
        [SerializeField] private RectTransform companyAttachedImageTransform;

        [SerializeField] private CanvasGroup gameLogoGroup;
        [SerializeField] private RectTransform gameLogoTransform;

        [Tooltip("Optional black image CanvasGroup for smooth transition out. If unassigned, game logo fades out.")]
        [SerializeField] private CanvasGroup transitionOverlayGroup;

        [Header("Company Logo Entrance Animation")]
        [Tooltip("Duration of the slow fade-in for the company logo at scene start.")]
        [SerializeField] private float companyFadeInDuration = 2.8f;

        [Tooltip("Easing curve for the company logo fade-in.")]
        [SerializeField] private Ease companyFadeInEase = Ease.InOutSine;

        [Tooltip("Delay in seconds from scene start before the attached/game image begins its entrance animation.")]
        [SerializeField] private float attachedImageStartDelay = 0.6f;

        [Tooltip("Duration for the attached image to slide up to its resting position.")]
        [SerializeField] private float attachedImageSlideDuration = 0.8f;

        [Tooltip("Vertical pixel offset from which the attached image slides up (negative = below).")]
        [SerializeField] private float attachedImageSlideOffsetY = -80f;

        [Tooltip("Easing curve for the attached image slide.")]
        [SerializeField] private Ease attachedImageSlideEase = Ease.OutCubic;

        [Tooltip("Curve for attached image fade (0 -> 1). Most of the time stays between 0 and 0.3 before ramping to 1.")]
        [SerializeField] private AnimationCurve attachedImageFadeCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.43f),
            new Keyframe(0.7f, 0.3f, 0.43f, 2.33f),
            new Keyframe(1f, 1f, 2.33f, 0f)
        );

        [Header("Frame Sequence Animation")]
        [Tooltip("Optional UIFrameAnimation to play during the splash screen.")]
        [SerializeField] private UIFrameAnimation frameAnimator;

        [Tooltip("Delay in seconds from scene start before starting the frame animation.")]
        [SerializeField] private float frameAnimationStartDelay = 1.0f;

        [Header("Timing (in Seconds)")]
        [Tooltip("How many seconds the company logo stays fully visible before fading out.")]
        [SerializeField] private float companyLogoDuration = 4.0f;

        [Tooltip("Duration for the company logo to fade out completely.")]
        [SerializeField] private float companyFadeOutDuration = 0.6f;

        [Tooltip("Pause in seconds after company logo fades out before game logo begins showing.")]
        [SerializeField] private float delayBeforeGameLogo = 0.5f;

        [Tooltip("Duration for the game logo to fade in.")]
        [SerializeField] private float gameLogoFadeInDuration = 0.6f;

        [Tooltip("How long the game logo stays visible after its reveal animation.")]
        [SerializeField] private float gameLogoHoldDuration = 2.0f;

        [Header("Player Onboarding Profile")]
        [Tooltip("Optional PlayerProfilePanelController on the separate Profile Canvas.")]
        [SerializeField] private PlayerProfilePanelController profilePanel;

        [Tooltip("Optional Introduction panel displayed after profile creation showing the player's first name.")]
        [SerializeField] private IntroductionPanelController introductionPanel;

        [Tooltip("If true, always displays the onboarding profile panel even if a saved profile already exists (useful for testing).")]
        [SerializeField] private bool alwaysShowProfile = false;

        [Header("Next Scenes (Age-Based Routing)")]
        [Tooltip("Menu scene to load for adults / older players (Age > 8) on subsequent launches.")]
        [SerializeField] private string adultMenuSceneName = "Menu";

        [Tooltip("Menu scene to load for young players (Age <= 8) on subsequent launches.")]
        [SerializeField] private string kidMenuSceneName = "KidsMenu";

        [Tooltip("Game scene to load for adults / older players (Age > 8) directly after onboarding.")]
        [SerializeField] private string adultGameSceneName = "Game";

        [Tooltip("Game scene to load for young players (Age <= 8) directly after onboarding.")]
        [SerializeField] private string kidGameSceneName = "KidGame";

        [Tooltip("If true, completing the onboarding profile loads the Game scene directly instead of Menu.")]
        [SerializeField] private bool routeToGameOnProfileComplete = true;

        [Tooltip("Age threshold (inclusive). Ages at or below this (8, 9, 10, 11) route to kids scenes. Only '+' (12+) routes to adult scenes.")]
        [SerializeField] private int kidAgeThreshold = 11;

        private Coroutine sequenceCoroutine;
        private SpriteRenderer companyLogoSpriteRenderer;
        private SpriteRenderer gameLogoSpriteRenderer;
        private Vector3 gameLogoRestScale = Vector3.one;
        private RectTransform slideTransform;
        private CanvasGroup slideGroup;
        private Vector2 slideRestPosition;

        private void Awake()
        {
            if (companyLogoGroup != null)
            {
                companyLogoSpriteRenderer = companyLogoGroup.GetComponentInChildren<SpriteRenderer>(true);
            }

            if (gameLogoTransform != null)
            {
                gameLogoRestScale = gameLogoTransform.localScale;
                gameLogoSpriteRenderer = gameLogoTransform.GetComponent<SpriteRenderer>();
            }

            // Target for slide-up: gameLogoTransform ("Games") has priority over companyAttachedImageTransform
            slideTransform = gameLogoTransform != null ? gameLogoTransform : companyAttachedImageTransform;

            if (slideTransform != null)
            {
                slideRestPosition = slideTransform.anchoredPosition;
                slideTransform.anchoredPosition = slideRestPosition + new Vector2(0f, attachedImageSlideOffsetY);

                // Add or get CanvasGroup to control fade independently
                slideGroup = slideTransform.GetComponent<CanvasGroup>();
                if (slideGroup == null)
                {
                    slideGroup = slideTransform.gameObject.AddComponent<CanvasGroup>();
                }
                slideGroup.alpha = 0f;
                slideTransform.gameObject.SetActive(true);
            }

            // Initial visual states
            if (companyLogoGroup != null)
            {
                companyLogoGroup.alpha = 0f;
            }

            if (companyLogoSpriteRenderer != null)
            {
                Color companyColor = companyLogoSpriteRenderer.color;
                companyColor.a = 0f;
                companyLogoSpriteRenderer.color = companyColor;
            }

            if (gameLogoGroup != null)
            {
                gameLogoGroup.alpha = 0f;
            }

            if (gameLogoSpriteRenderer != null)
            {
                Color gameColor = gameLogoSpriteRenderer.color;
                gameColor.a = 0f;
                gameLogoSpriteRenderer.color = gameColor;
            }

            // Only pre-scale if gameLogoTransform belongs to the GameLogo panel (not the sliding "Games" logo in CompanyLogo)
            if (gameLogoTransform != null && (companyLogoGroup == null || !gameLogoTransform.IsChildOf(companyLogoGroup.transform)))
            {
                gameLogoTransform.localScale = gameLogoRestScale * 0.9f;
            }

            if (transitionOverlayGroup != null)
            {
                transitionOverlayGroup.alpha = 0f;
                transitionOverlayGroup.blocksRaycasts = false;
            }
        }

        private void Start()
        {
            sequenceCoroutine = StartCoroutine(PlaySplashSequence());
        }

        private void OnDestroy()
        {
            if (sequenceCoroutine != null)
            {
                StopCoroutine(sequenceCoroutine);
                sequenceCoroutine = null;
            }

            DOTween.Kill(this);
            if (slideTransform != null) DOTween.Kill(slideTransform);
            if (slideGroup != null) DOTween.Kill(slideGroup);
            if (companyAttachedImageTransform != null) DOTween.Kill(companyAttachedImageTransform);
            if (gameLogoTransform != null) DOTween.Kill(gameLogoTransform);
            if (gameLogoGroup != null) DOTween.Kill(gameLogoGroup);
            if (gameLogoSpriteRenderer != null) DOTween.Kill(gameLogoSpriteRenderer);
            if (companyLogoGroup != null) DOTween.Kill(companyLogoGroup);
            if (companyLogoSpriteRenderer != null) DOTween.Kill(companyLogoSpriteRenderer);
            if (transitionOverlayGroup != null) DOTween.Kill(transitionOverlayGroup);
            if (frameAnimator != null) frameAnimator.Stop();
        }

        private IEnumerator PlaySplashSequence()
        {
            // 1. Entrance sequence: Company Logo, attached/game image, and frame animator animate overlapping
            Sequence entranceSequence = DOTween.Sequence().SetTarget(this);

            float companyFadeTime = Mathf.Max(0.01f, companyFadeInDuration);
            if (companyLogoGroup != null)
            {
                entranceSequence.Join(companyLogoGroup.DOFade(1f, companyFadeTime).SetEase(companyFadeInEase));
            }
            else if (companyLogoSpriteRenderer != null)
            {
                entranceSequence.Join(companyLogoSpriteRenderer.DOFade(1f, companyFadeTime).SetEase(companyFadeInEase));
            }

            // 2. Attached/Game image starts after the configured delay
            if (slideTransform != null)
            {
                float slideDelay = Mathf.Max(0f, attachedImageStartDelay);
                float slideTime = Mathf.Max(0.01f, attachedImageSlideDuration);

                // Slide upward
                entranceSequence.Insert(slideDelay, slideTransform.DOAnchorPos(slideRestPosition, slideTime).SetEase(attachedImageSlideEase));

                // Custom alpha fade from 0 -> 1 (most of the time spent between 0 and 0.3, then ramps to 1)
                if (slideGroup != null)
                {
                    if (attachedImageFadeCurve != null && attachedImageFadeCurve.length > 0)
                    {
                        entranceSequence.Insert(slideDelay, slideGroup.DOFade(1f, slideTime).SetEase(attachedImageFadeCurve));
                    }
                    else
                    {
                        entranceSequence.Insert(slideDelay, slideGroup.DOFade(1f, slideTime).SetEase(Ease.OutCubic));
                    }
                }
            }

            // 3. Optional frame animation sequence starts after its configured delay
            if (frameAnimator != null)
            {
                float frameDelay = Mathf.Max(0f, frameAnimationStartDelay);
                entranceSequence.InsertCallback(frameDelay, () => frameAnimator.Play());
            }

            yield return entranceSequence.WaitForCompletion();

            // 3. Hold Company Logo & attached image
            float waitDuration = companyLogoDuration > 0.05f ? companyLogoDuration : 4.0f;
            yield return new WaitForSeconds(waitDuration);

            // 4. Company Logo panel fades out completely
            float fadeOutTime = Mathf.Max(0.01f, companyFadeOutDuration);
            Sequence companyFadeOut = DOTween.Sequence().SetTarget(this);

            if (companyLogoGroup != null)
            {
                companyFadeOut.Join(companyLogoGroup.DOFade(0f, fadeOutTime).SetEase(Ease.InOutSine));
            }

            if (companyLogoSpriteRenderer != null)
            {
                companyFadeOut.Join(companyLogoSpriteRenderer.DOFade(0f, fadeOutTime).SetEase(Ease.InOutSine));
            }

            // If the slide image is outside the companyLogoGroup, fade it out alongside
            if (slideTransform != null && (companyLogoGroup == null || !slideTransform.IsChildOf(companyLogoGroup.transform)))
            {
                if (slideGroup != null)
                {
                    companyFadeOut.Join(slideGroup.DOFade(0f, fadeOutTime).SetEase(Ease.InOutSine));
                }
            }

            yield return companyFadeOut.WaitForCompletion();

            // 5. Wait X seconds after company logo fades out completely before showing game logo
            if (delayBeforeGameLogo > 0f)
            {
                yield return new WaitForSeconds(delayBeforeGameLogo);
            }

            // 6. Game Logo panel fades in
            float gameFadeInTime = Mathf.Max(0.01f, gameLogoFadeInDuration);
            Sequence gameFadeIn = DOTween.Sequence().SetTarget(this);

            if (gameLogoGroup != null)
            {
                gameFadeIn.Join(gameLogoGroup.DOFade(1f, gameFadeInTime).SetEase(Ease.OutCubic));
            }

            if (gameLogoSpriteRenderer != null)
            {
                gameFadeIn.Join(gameLogoSpriteRenderer.DOFade(1f, gameFadeInTime).SetEase(Ease.OutCubic));
            }

            // Only scale gameLogoTransform if it belongs to the GameLogo panel
            if (gameLogoTransform != null && (companyLogoGroup == null || !gameLogoTransform.IsChildOf(companyLogoGroup.transform)))
            {
                gameFadeIn.Join(gameLogoTransform.DOScale(gameLogoRestScale, gameFadeInTime).SetEase(Ease.OutBack, 1.2f));
            }

            yield return gameFadeIn.WaitForCompletion();

            // 7. Hold Game Logo on screen
            yield return new WaitForSeconds(gameLogoHoldDuration);

            // 8. Game Logo fades out
            if (gameLogoGroup != null)
            {
                yield return gameLogoGroup.DOFade(0f, 0.5f)
                    .SetEase(Ease.InOutSine)
                    .WaitForCompletion();
            }
            else if (gameLogoSpriteRenderer != null)
            {
                yield return gameLogoSpriteRenderer.DOFade(0f, 0.5f)
                    .SetEase(Ease.InOutSine)
                    .WaitForCompletion();
            }

            // 9. Check player profile or pop up Player Profile panel (First launch or forced)
            bool hasProfile = PlayerProfile.HasValidProfile();

            string targetScene = adultMenuSceneName;

            if (hasProfile && !alwaysShowProfile)
            {
                int savedAge = PlayerProfile.PlayerAge;
                bool isKid = IsKid(savedAge);
                targetScene = isKid ? kidMenuSceneName : adultMenuSceneName;
                Debug.Log($"[SplashScreenController] Existing profile found. Age={savedAge}, IsKid={isKid}. Routing to menu: {targetScene}");

                // Smooth transition overlay out to the routed menu scene
                if (transitionOverlayGroup != null)
                {
                    transitionOverlayGroup.blocksRaycasts = true;
                    yield return transitionOverlayGroup.DOFade(1f, 0.5f)
                        .SetEase(Ease.InOutSine)
                        .WaitForCompletion();
                }

                AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
                while (!asyncLoad.isDone)
                {
                    yield return null;
                }
            }
            else if (profilePanel != null)
            {
                // Ensure Info Canvas root is active
                var parentCanvas = profilePanel.GetComponentInParent<Canvas>(true);
                if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
                {
                    parentCanvas.gameObject.SetActive(true);
                }

                bool profileDone = false;
                string completedName = string.Empty;
                profilePanel.OnProfileCompleted += (name, age) =>
                {
                    completedName = name;
                    bool isKid = IsKid(age);
                    targetScene = routeToGameOnProfileComplete
                        ? (isKid ? kidGameSceneName : adultGameSceneName)
                        : (isKid ? kidMenuSceneName : adultMenuSceneName);

                    Debug.Log($"[SplashScreenController] Profile configured. Name='{name}', Age={age}, IsKid={isKid}. Routing to: {targetScene}");
                    profileDone = true;
                };

                profilePanel.ShowPanel();

                yield return new WaitUntil(() => profileDone);

                profilePanel.HidePanel();

                if (introductionPanel != null)
                {
                    yield return introductionPanel.ShowIntroductionRoutine(completedName);
                }

                AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
                while (!asyncLoad.isDone)
                {
                    yield return null;
                }
            }
            else
            {
                // Fallback if no profile panel assigned
                if (transitionOverlayGroup != null)
                {
                    transitionOverlayGroup.blocksRaycasts = true;
                    yield return transitionOverlayGroup.DOFade(1f, 0.5f)
                        .SetEase(Ease.InOutSine)
                        .WaitForCompletion();
                }

                AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
                while (!asyncLoad.isDone)
                {
                    yield return null;
                }
            }
        }

        private bool IsKid(int age)
        {
            // Age 11 and below (8, 9, 10, 11) routes to KidsMenu / KidGame.
            // Only '+' (12+) routes to adult Menu / Game.
            int threshold = kidAgeThreshold > 0 ? kidAgeThreshold : 11;
            return age <= threshold;
        }

#if UNITY_EDITOR
        [ContextMenu("Clear Saved Profile (Test First Launch)")]
        private void ClearSavedProfile()
        {
            PlayerProfile.Clear();
            Debug.Log("[SplashScreenController] Cleared PlayerProfile data.");
        }
#endif
    }
}
