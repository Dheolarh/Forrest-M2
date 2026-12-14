using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using LeTai.TrueShadow;
using Forest.Core;

namespace Forest.UI.Splash
{
    [Serializable]
    public struct AgeButtonOption
    {
        public Button button;
        public int ageValue;
        public TrueShadow trueShadow;
    }

    /// <summary>
    /// Coordinates the Player Profile / Onboarding panel on the Splash screen:
    /// - Collects player Name (TMP_InputField with min length validation).
    /// - Collects player Age (Selection buttons 8, 9, 10, 11, + or slider).
    /// - Saves verified profile to PlayerPrefs.
    /// - Invokes OnProfileCompleted(name, age) for downstream routing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerProfilePanelController : MonoBehaviour
    {
        public const string PlayerNameKey = PlayerProfile.NameKey;
        public const string PlayerAgeKey = PlayerProfile.AgeKey;

        [Header("UI Groups")]
        [Tooltip("CanvasGroup for fading the profile panel.")]
        [SerializeField] private CanvasGroup panelGroup;

        [Tooltip("RectTransform for the pop-up punch/scale animation.")]
        [SerializeField] private RectTransform panelTransform;

        [Header("Inputs & Controls")]
        [Tooltip("Text input for the player's name.")]
        [SerializeField] private TMP_InputField nameInputField;

        [Tooltip("Slider for selecting player age (1 to 100). Optional if using buttons.")]
        [SerializeField] private Slider ageSlider;

        [Tooltip("TextMeshPro text displaying current selected age.")]
        [SerializeField] private TextMeshProUGUI ageDisplay;

        [Tooltip("Confirmation button to proceed.")]
        [SerializeField] private Button acceptButton;

        [Header("Age Selection Buttons")]
        [Tooltip("Button for age 8.")]
        [SerializeField] private Button age8Button;

        [Tooltip("Button for age 9.")]
        [SerializeField] private Button age9Button;

        [Tooltip("Button for age 10.")]
        [SerializeField] private Button age10Button;

        [Tooltip("Button for age 11.")]
        [SerializeField] private Button age11Button;

        [Tooltip("Button for age 12+ (+).")]
        [SerializeField] private Button agePlusButton;

        [Tooltip("Numeric age value for the '+' button (defaults to 12). Must be 12 or greater.")]
        [SerializeField] private int plusAgeValue = 12;

        public int PlusAgeValue => Mathf.Max(plusAgeValue, 12);

        [Tooltip("Scale increase for the selected button (0.2 means +0.2 scale).")]
        [SerializeField] private float selectedScaleOffset = 0.2f;

        [Tooltip("Duration of the button scale transition.")]
        [SerializeField] private float buttonScaleDuration = 0.2f;

        [Tooltip("If true, requires the player to explicitly choose an age button before accepting.")]
        [SerializeField] private bool requireAgeSelection = true;

        [Tooltip("Optional custom or additional age buttons.")]
        [SerializeField] private AgeButtonOption[] customAgeButtons;

        [Header("Configuration")]
        [SerializeField] private int minNameLength = 3;
        [SerializeField] private int minAge = 1;
        [SerializeField] private int maxAge = 100;
        [SerializeField] private int defaultAge = 8;
        [SerializeField] private float popDuration = 0.35f;
        [Tooltip("Delay in seconds after clicking Accept before proceeding.")]
        [SerializeField] private float acceptDelay = 0.1f;

        public event Action<string, int> OnProfileCompleted;

        private sealed class AgeButtonState
        {
            public Button button;
            public int ageValue;
            public TrueShadow shadow;
            public Vector3 baseScale;
        }

        private readonly List<AgeButtonState> ageButtonStates = new List<AgeButtonState>();
        private int selectedAge = -1;
        private bool hasSelectedAge = false;

        private void Awake()
        {
            InitAgeButtons();

            if (!requireAgeSelection)
            {
                selectedAge = defaultAge;
                hasSelectedAge = true;
                if (ageButtonStates.Count > 0)
                {
                    SelectAge(selectedAge, animate: false);
                }
            }

            // Configure age slider bounds & default if assigned
            if (ageSlider != null)
            {
                ageSlider.minValue = minAge;
                ageSlider.maxValue = maxAge;
                ageSlider.wholeNumbers = true;
                if (hasSelectedAge)
                {
                    ageSlider.value = selectedAge;
                }
                ageSlider.onValueChanged.AddListener(OnAgeSliderChanged);
            }

            if (hasSelectedAge)
            {
                UpdateAgeDisplay(selectedAge);
            }
            else if (ageDisplay != null)
            {
                ageDisplay.text = string.Empty;
            }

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

            for (int i = 0; i < ageButtonStates.Count; i++)
            {
                if (ageButtonStates[i].button != null)
                {
                    ageButtonStates[i].button.onClick.RemoveAllListeners();
                    ageButtonStates[i].button.transform.DOKill();
                }
            }

            DOTween.Kill(this);
            if (panelGroup != null) DOTween.Kill(panelGroup);
            if (panelTransform != null) DOTween.Kill(panelTransform);
        }

        private void InitAgeButtons()
        {
            ageButtonStates.Clear();

            RegisterAgeButton(age8Button, 8);
            RegisterAgeButton(age9Button, 9);
            RegisterAgeButton(age10Button, 10);
            RegisterAgeButton(age11Button, 11);
            RegisterAgeButton(agePlusButton, PlusAgeValue);

            if (customAgeButtons != null)
            {
                for (int i = 0; i < customAgeButtons.Length; i++)
                {
                    var opt = customAgeButtons[i];
                    if (opt.button != null)
                        RegisterAgeButton(opt.button, opt.ageValue, opt.trueShadow);
                }
            }

            for (int i = 0; i < ageButtonStates.Count; i++)
            {
                var state = ageButtonStates[i];
                if (state.button != null)
                {
                    state.button.transform.localScale = state.baseScale;
                }
                if (state.shadow != null)
                {
                    state.shadow.enabled = false;
                }
            }
        }

        private void RegisterAgeButton(Button btn, int age, TrueShadow customShadow = null)
        {
            if (btn == null) return;

            TrueShadow shadow = customShadow != null ? customShadow : btn.GetComponent<TrueShadow>();
            if (shadow == null)
            {
                shadow = btn.GetComponentInChildren<TrueShadow>(true);
            }

            var state = new AgeButtonState
            {
                button = btn,
                ageValue = age,
                shadow = shadow,
                baseScale = btn.transform.localScale
            };

            ageButtonStates.Add(state);
            btn.onClick.AddListener(() => SelectAge(state.ageValue, animate: true));
        }

        /// <summary>
        /// Selects an age, animating the selected button (+0.2 scale) and toggling its TrueShadow.
        /// </summary>
        public void SelectAge(int age, bool animate = true)
        {
            selectedAge = age;
            hasSelectedAge = true;

            for (int i = 0; i < ageButtonStates.Count; i++)
            {
                var state = ageButtonStates[i];
                if (state.button == null) continue;

                bool isSelected = state.ageValue == age;
                Vector3 targetScale = isSelected
                    ? state.baseScale + new Vector3(selectedScaleOffset, selectedScaleOffset, 0f)
                    : state.baseScale;

                state.button.transform.DOKill();
                if (animate)
                {
                    state.button.transform.DOScale(targetScale, buttonScaleDuration)
                        .SetEase(isSelected ? Ease.OutBack : Ease.OutCubic);
                }
                else
                {
                    state.button.transform.localScale = targetScale;
                }

                if (state.shadow != null)
                {
                    state.shadow.enabled = isSelected;
                }
            }

            UpdateAgeDisplay(selectedAge);

            if (ageSlider != null)
            {
                ageSlider.SetValueWithoutNotify(selectedAge);
            }
        }

        public void ShowPanel()
        {
            var canvas = GetComponentInParent<Canvas>(true);
            if (canvas != null && !canvas.gameObject.activeSelf)
            {
                canvas.gameObject.SetActive(true);
            }

            gameObject.SetActive(true);

            if (panelGroup != null)
            {
                panelGroup.gameObject.SetActive(true);
                panelGroup.alpha = 0f;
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
                        onComplete?.Invoke();
                    });
            }
            else
            {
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
        }

        private void OnAgeSliderChanged(float value)
        {
            int age = Mathf.RoundToInt(value);
            SelectAge(age, animate: true);
        }

        private void UpdateAgeDisplay(int age)
        {
            if (ageDisplay != null)
            {
                ageDisplay.text = (agePlusButton != null && age >= plusAgeValue) ? $"{age}+" : age.ToString();
            }
        }

        private void OnAcceptClicked()
        {
            string enteredName = nameInputField != null ? nameInputField.text.Trim() : string.Empty;

            // 1. Validate name
            if (enteredName.Length < minNameLength)
            {
                if (nameInputField != null)
                {
                    nameInputField.transform.DOComplete();
                    nameInputField.transform.DOShakePosition(0.35f, new Vector3(14f, 0f, 0f), 10, 90f, false, true);
                    nameInputField.Select();
                    nameInputField.ActivateInputField();
                }
                else if (panelTransform != null)
                {
                    panelTransform.DOComplete();
                    panelTransform.DOShakePosition(0.35f, new Vector3(14f, 0f, 0f), 10, 90f, false, true);
                }
                return;
            }

            // 2. Validate mandatory age selection
            if (requireAgeSelection && ageButtonStates.Count > 0 && !hasSelectedAge)
            {
                for (int i = 0; i < ageButtonStates.Count; i++)
                {
                    if (ageButtonStates[i].button != null)
                    {
                        ageButtonStates[i].button.transform.DOComplete();
                        ageButtonStates[i].button.transform.DOShakePosition(0.35f, new Vector3(10f, 0f, 0f), 10, 90f, false, true);
                    }
                }
                return;
            }

            int enteredAge = hasSelectedAge
                ? selectedAge
                : (ageSlider != null ? Mathf.RoundToInt(ageSlider.value) : defaultAge);

            PlayerProfile.SetProfile(enteredName, enteredAge);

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
            PlayerProfile.Clear();
            Debug.Log("[PlayerProfilePanelController] Cleared PlayerProfile data for testing first launch.");
        }
#endif
    }
}

