using DG.Tweening;
using Forest.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Menu
{
    [DisallowMultipleComponent]
    public sealed class SettingsPanelController : MonoBehaviour
    {
        [Header("Sliders")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider vibrationSlider;

        [Header("Actions")]
        [SerializeField] private Button resetToDefaultButton;
        [SerializeField] private Button aboutButton;
        [SerializeField] private GameObject aboutPanel;

        private void Awake()
        {
            BindListeners();
            SyncSlidersFromSettings(animate: false);
        }

        private void OnEnable()
        {
            SyncSlidersFromSettings(animate: false);
        }

        private void OnDestroy()
        {
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(HandleMusicChanged);
            if (vibrationSlider != null) vibrationSlider.onValueChanged.RemoveListener(HandleVibrationChanged);
            if (resetToDefaultButton != null) resetToDefaultButton.onClick.RemoveListener(HandleResetClicked);
            if (aboutButton != null) aboutButton.onClick.RemoveListener(HandleAboutClicked);
        }

        private void BindListeners()
        {
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
                sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
            }
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.RemoveListener(HandleMusicChanged);
                musicSlider.onValueChanged.AddListener(HandleMusicChanged);
            }
            if (vibrationSlider != null)
            {
                vibrationSlider.onValueChanged.RemoveListener(HandleVibrationChanged);
                vibrationSlider.onValueChanged.AddListener(HandleVibrationChanged);
            }
            if (resetToDefaultButton != null)
            {
                resetToDefaultButton.onClick.RemoveListener(HandleResetClicked);
                resetToDefaultButton.onClick.AddListener(HandleResetClicked);
            }
            if (aboutButton != null)
            {
                aboutButton.onClick.RemoveListener(HandleAboutClicked);
                aboutButton.onClick.AddListener(HandleAboutClicked);
            }
        }

        private void SyncSlidersFromSettings(bool animate)
        {
            ApplySliderValue(sfxSlider, GameSettings.SfxVolume, animate);
            ApplySliderValue(musicSlider, GameSettings.MusicVolume, animate);
            ApplySliderValue(vibrationSlider, GameSettings.VibrationEnabled ? 1f : 0f, animate);
        }

        private static void ApplySliderValue(Slider slider, float normalizedValue, bool animate)
        {
            if (slider == null) return;
            float target = Mathf.Lerp(slider.minValue, slider.maxValue, Mathf.Clamp01(normalizedValue));
            if (slider.wholeNumbers)
            {
                target = Mathf.Round(target);
            }

            if (animate)
            {
                slider.DOValue(target, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
            else
            {
                slider.SetValueWithoutNotify(target);
            }
        }

        private static float NormalizeSlider(Slider slider, float rawValue)
        {
            if (slider == null || Mathf.Approximately(slider.maxValue, slider.minValue)) return rawValue;
            return Mathf.InverseLerp(slider.minValue, slider.maxValue, rawValue);
        }

        private void HandleSfxChanged(float val)
        {
            GameSettings.SetSfxVolume(NormalizeSlider(sfxSlider, val));
        }

        private void HandleMusicChanged(float val)
        {
            GameSettings.SetMusicVolume(NormalizeSlider(musicSlider, val));
        }

        private void HandleVibrationChanged(float val)
        {
            GameSettings.SetVibrationEnabled(NormalizeSlider(vibrationSlider, val) >= 0.5f);
        }

        private void HandleResetClicked()
        {
            GameSettings.ResetToDefaults();
            SyncSlidersFromSettings(animate: true);
        }

        private void HandleAboutClicked()
        {
            if (aboutPanel != null)
            {
                aboutPanel.SetActive(!aboutPanel.activeSelf);
            }
        }
    }
}
