using System;
using UnityEngine;

namespace Forest.Core
{
    public static class GameSettings
    {
        private const string SfxKey = "Settings_SfxVolume";
        private const string MusicKey = "Settings_MusicVolume";
        private const string VibrationKey = "Settings_VibrationEnabled";

        public static event Action OnSettingsChanged;

        public static float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
        public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        public static bool VibrationEnabled => PlayerPrefs.GetInt(VibrationKey, 1) == 1;

        public static bool IsSfxOn => SfxVolume > 0.01f;
        public static bool IsMusicOn => MusicVolume > 0.01f;

        public static void SetSfxVolume(float volume)
        {
            PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVibrationEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(VibrationKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.SetFloat(SfxKey, 1f);
            PlayerPrefs.SetFloat(MusicKey, 1f);
            PlayerPrefs.SetInt(VibrationKey, 1);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }
}
