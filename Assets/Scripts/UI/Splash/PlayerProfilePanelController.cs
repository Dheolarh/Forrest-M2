using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace Forest.UI.Splash
{
    /// <summary>
    /// Coordinates the Player Profile / Onboarding panel on the Splash screen:
    /// - Collects player Name (TMP_InputField with min length validation).
    /// - Collects player Age (Slider clamped 1 to 100, whole numbers, dynamic TMP display).
    /// - Saves verified profile to PlayerPrefs.
    /// - Invokes OnProfileCompleted(name, age) for downstream routing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerProfilePanelController : MonoBehaviour
    {
        public const string PlayerNameKey = "PlayerName";
        public const string PlayerAgeKey = "PlayerAge";

        [Header("UI Groups")]
        [Tooltip("CanvasGroup for fading the profile panel.")]
        [SerializeField] private CanvasGroup panelGroup;

        [Tooltip("RectTransform for the pop-up punch/scale animation.")]
        [SerializeField] private RectTransform panelTransform;

        [Header("Inputs & Controls")]
        [Tooltip("Text input for the player's name.")]
        [SerializeField] private TMP_InputField nameInputField;

        [Tooltip("Slider for selecting player age (1 to 100).")]
        [SerializeField] private Slider ageSlider;

        [Tooltip("TextMeshPro text displaying current slider age.")]
        [SerializeField] private TextMeshProUGUI ageDisplay;

        [Tooltip("Confirmation button to proceed.")]
        [SerializeField] private Button acceptButton;

        [Header("Configuration")]
        [SerializeField] private int minNameLength = 3;
        [SerializeField] private int minAge = 1;
        [SerializeField] private int maxAge = 100;
        [SerializeField] private int defaultAge = 1;
        [SerializeField] private float popDuration = 0.35f;
        [Tooltip("Delay in seconds after clicking Accept before proceeding.")]
        [SerializeField] private float acceptDelay = 0.1f;

        public event Action<string, int> OnProfileCompleted;

        private void Awake()
        {
            // Configure age slider bounds & default
            if (ageSlider != null)
            {
                ageSlider.minValue = minAge;
                ageSlider.maxValue = maxAge;
                ageSlider.wholeNumbers = true;
                ageSlider.value = defaultAge;
                ageSlider.onValueChanged.AddListener(OnAgeSliderChanged);
            }

            UpdateAgeDisplay(defaultAge);

            // Hook accept button
            if (acceptButton != null)
            {
                acceptButton.onClick.AddListener(OnAcceptClicked);
            }

            if (nameInputField != null)
            {
                nameInputField.onSubmit.AddListener(_ => OnAcceptClicked());
            }

            // Start completely hidden
            HideInstant();
        }

        private void OnDestroy()
        {
            if (ageSlider != null) ageSlider.onValueChanged.RemoveListener(OnAgeSliderChanged);
            if (acceptButton != null) acceptButton.onClick.RemoveListener(OnAcceptClicked);

            DOTween.Kill(this);
            if (panelGroup != null) DOTween.Kill(panelGroup);
            if (panelTransform != null) DOTween.Kill(panelTransform);
        }

        public void ShowPanel()
        {
            gameObject.SetActive(true);

            if (panelGroup != null)
            {
                panelGroup.blocksRaycasts = true;
                panelGroup.interactable = true;
                panelGroup.DOFade(1f, popDuration).SetEase(Ease.OutCubic);
            }

            if (panelTransform != null)
            {
                panelTransform.localScale = Vector3.one * 0.8f;
                panelTransform.DOScale(Vector3.one, popDuration).SetEase(Ease.OutBack, 1.15f);
            }

            if (nameInputField != null)
            {
                nameInputField.Select();
                nameInputField.ActivateInputField();
            }
        }

        public void HidePanel(Action onComplete = null)
        {
            if (panelGroup != null)
            {
                panelGroup.blocksRaycasts = false;
                panelGroup.interactable = false;
                panelGroup.DOFade(0f, popDuration * 0.8f).SetEase(Ease.InCubic);
            }

            if (panelTransform != null)
            {
                panelTransform.DOScale(Vector3.one * 0.85f, popDuration * 0.8f)
                    .SetEase(Ease.InBack)
                    .OnComplete(() =>
                    {
                        gameObject.SetActive(false);
                        onComplete?.Invoke();
                    });
            }
            else
            {
                gameObject.SetActive(false);
                onComplete?.Invoke();
            }
        }

        private void HideInstant()
        {
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.blocksRaycasts = false;
                panelGroup.interactable = false;
            }

            if (panelTransform != null)
            {
                panelTransform.localScale = Vector3.one * 0.8f;
            }

            gameObject.SetActive(false);
        }

        private void OnAgeSliderChanged(float value)
        {
            int age = Mathf.RoundToInt(value);
            UpdateAgeDisplay(age);
        }

        private void UpdateAgeDisplay(int age)
        {
            if (ageDisplay != null)
            {
                ageDisplay.text = age.ToString();
            }
        }

        private void OnAcceptClicked()
        {
            string enteredName = nameInputField != null ? nameInputField.text.Trim() : string.Empty;

            if (enteredName.Length >= minNameLength)
            {
                int enteredAge = ageSlider != null ? Mathf.RoundToInt(ageSlider.value) : defaultAge;

                // Save to PlayerPrefs
                PlayerPrefs.SetString(PlayerNameKey, enteredName);
                PlayerPrefs.SetInt(PlayerAgeKey, enteredAge);
                PlayerPrefs.Save();

                Debug.Log($"[PlayerProfilePanelController] Profile saved: Name='{enteredName}', Age={enteredAge}");

                // Prevent duplicate clicks
                if (acceptButton != null)
                {
                    acceptButton.interactable = false;
                    acceptButton.transform.DOPunchScale(new Vector3(-0.08f, -0.08f, 0f), Mathf.Min(acceptDelay, 0.1f), 8, 1f);
                }

                if (panelGroup != null)
                {
                    panelGroup.interactable = false;
                    panelGroup.blocksRaycasts = false;
                }

                StartCoroutine(CompleteProfileRoutine(enteredName, enteredAge));
            }
            else
            {
                // Invalid: Shake panel feedback
                if (panelTransform != null)
                {
                    panelTransform.DOComplete();
                    panelTransform.DOShakePosition(0.35f, new Vector3(14f, 0f, 0f), 10, 90f, false, true);
                }

                if (nameInputField != null)
                {
                    nameInputField.Select();
                    nameInputField.ActivateInputField();
                }
            }
        }

        private System.Collections.IEnumerator CompleteProfileRoutine(string enteredName, int enteredAge)
        {
            if (acceptDelay > 0f)
            {
                yield return new WaitForSeconds(acceptDelay);
            }

            OnProfileCompleted?.Invoke(enteredName, enteredAge);
        }

#if UNITY_EDITOR
        [ContextMenu("Clear Saved Profile (Test First Launch)")]
        private void ClearSavedProfile()
        {
            PlayerPrefs.DeleteKey(PlayerNameKey);
            PlayerPrefs.DeleteKey(PlayerAgeKey);
            PlayerPrefs.Save();
            Debug.Log("[PlayerProfilePanelController] Cleared PlayerPrefs profile keys for testing first launch.");
        }
#endif
    }
}

