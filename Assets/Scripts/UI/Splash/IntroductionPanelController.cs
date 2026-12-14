using System;
using System.Collections;
using UnityEngine;
using TMPro;
using DG.Tweening;

namespace Forest.UI.Splash
{
    /// <summary>
    /// Displays the Introduction panel after player profile onboarding:
    /// - Formats the player's name to show only the first word.
    /// - Holds for a configurable duration in seconds.
    /// - Coordinates transition to the next scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroductionPanelController : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("CanvasGroup for fading the introduction panel.")]
        [SerializeField] private CanvasGroup panelGroup;

        [Tooltip("Optional RectTransform for pop/punch scaling.")]
        [SerializeField] private RectTransform panelTransform;

        [Tooltip("Text slot where only the first word of the player's name is displayed.")]
        [SerializeField] private TextMeshProUGUI firstNameText;

        [Header("Timing")]
        [Tooltip("How many seconds the introduction panel stays visible before proceeding to the next scene.")]
        [Min(0.5f)] [SerializeField] private float displayDuration = 3.0f;

        [Tooltip("Fade in duration in seconds.")]
        [SerializeField] private float fadeInDuration = 0.4f;

        [Tooltip("Fade out duration in seconds.")]
        [SerializeField] private float fadeOutDuration = 0.4f;

        [Header("Transition")]
        [Tooltip("If true, keeps the panel and curtain fully visible and blocking the screen while the next scene loads asynchronously, preventing background flash/cut.")]
        [SerializeField] private bool keepCurtainActiveOnTransition = true;

        [Tooltip("Optional reference to the Curtain GameObject. If null, automatically looks for a child named 'Curtain'.")]
        [SerializeField] private GameObject curtainObject;

        public float DisplayDuration => displayDuration;

        private void Awake()
        {
            if (panelGroup == null)
            {
                panelGroup = GetComponent<CanvasGroup>();
            }

            if (panelTransform == null)
            {
                panelTransform = GetComponent<RectTransform>();
            }

            if (curtainObject == null)
            {
                Transform curtainTransform = transform.Find("Curtain");
                if (curtainTransform != null)
                {
                    curtainObject = curtainTransform.gameObject;
                }
            }

            HideInstant();
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
            if (panelGroup != null) DOTween.Kill(panelGroup);
            if (panelTransform != null) DOTween.Kill(panelTransform);
        }

        /// <summary>
        /// Extracts only the first word from a full name (e.g. 'John Doe' -> 'John').
        /// </summary>
        public static string GetFirstWord(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return string.Empty;

            string[] parts = fullName.Trim().Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts[0] : string.Empty;
        }

        /// <summary>
        /// Sets the first name text in the designated text slot.
        /// </summary>
        public void SetPlayerName(string fullName)
        {
            string firstWord = GetFirstWord(fullName);
            if (firstNameText != null)
            {
                firstNameText.text = firstWord;
            }
        }

        /// <summary>
        /// Coroutine to display the introduction panel, hold for displayDuration, and fade out.
        /// </summary>
        public IEnumerator ShowIntroductionRoutine(string fullName)
        {
            SetPlayerName(fullName);

            var parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
            {
                parentCanvas.gameObject.SetActive(true);
            }

            gameObject.SetActive(true);

            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.blocksRaycasts = true;
                panelGroup.interactable = true;
                panelGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutCubic);
            }

            if (panelTransform != null)
            {
                panelTransform.localScale = Vector3.one * 0.9f;
                panelTransform.DOScale(Vector3.one, fadeInDuration).SetEase(Ease.OutBack, 1.1f);
            }

            // Hold for the configured time
            yield return new WaitForSeconds(displayDuration);

            if (!keepCurtainActiveOnTransition)
            {
                // Fade out
                if (panelGroup != null)
                {
                    panelGroup.blocksRaycasts = false;
                    panelGroup.interactable = false;
                    yield return panelGroup.DOFade(0f, fadeOutDuration)
                        .SetEase(Ease.InCubic)
                        .WaitForCompletion();
                }

                gameObject.SetActive(false);
            }
            else
            {
                // Keep the curtain active and fully visible to mask the scene transition without cutting
                if (panelGroup != null)
                {
                    panelGroup.alpha = 1f;
                    panelGroup.blocksRaycasts = true;
                    panelGroup.interactable = false;
                }

                if (curtainObject != null)
                {
                    curtainObject.SetActive(true);
                    CanvasGroup curtainGroup = curtainObject.GetComponent<CanvasGroup>();
                    if (curtainGroup != null)
                    {
                        curtainGroup.alpha = 1f;
                    }
                }
            }
        }

        /// <summary>
        /// Callback-based method to show introduction and proceed when complete.
        /// </summary>
        public void ShowIntroduction(string fullName, Action onComplete = null)
        {
            StartCoroutine(ShowAndCompleteRoutine(fullName, onComplete));
        }

        private IEnumerator ShowAndCompleteRoutine(string fullName, Action onComplete)
        {
            yield return ShowIntroductionRoutine(fullName);
            onComplete?.Invoke();
        }

        private void HideInstant()
        {
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.blocksRaycasts = false;
                panelGroup.interactable = false;
            }

            gameObject.SetActive(false);
        }
    }
}
