using System;
using UnityEngine;

namespace Forest.Core
{
    public static class PlayerProfile
    {
        public const string NameKey = "player_name";
        public const string AgeKey = "player_age";
        public const string PointsKey = "player_points";

        private const string LegacyNameKey = "PlayerName";
        private const string LegacyAgeKey = "PlayerAge";
        private const int DefaultMinNameLength = 3;

        private static bool isLoaded;
        private static string cachedName = string.Empty;
        private static int cachedAge;
        private static int cachedPoints;

        public static event Action<string, int> OnProfileChanged;
        public static event Action<int> OnPointsChanged;

        public static string PlayerName
        {
            get
            {
                EnsureLoaded();
                return cachedName;
            }
        }

        public static int PlayerAge
        {
            get
            {
                EnsureLoaded();
                return cachedAge;
            }
        }

        public static int PlayerPoints
        {
            get
            {
                EnsureLoaded();
                return cachedPoints;
            }
        }

        public static bool HasValidProfile(int minNameLength = DefaultMinNameLength)
        {
            EnsureLoaded();
            return cachedName.Trim().Length >= minNameLength && cachedAge > 0;
        }

        public static void SetProfile(string playerName, int playerAge)
        {
            EnsureLoaded();
            string cleanName = string.IsNullOrWhiteSpace(playerName) ? string.Empty : playerName.Trim();
            int cleanAge = Mathf.Max(0, playerAge);

            cachedName = cleanName;
            cachedAge = cleanAge;

            PlayerPrefs.SetString(NameKey, cachedName);
            PlayerPrefs.SetInt(AgeKey, cachedAge);
            PlayerPrefs.Save();

            OnProfileChanged?.Invoke(cachedName, cachedAge);
        }

        public static void SetPoints(int points)
        {
            EnsureLoaded();
            int clamped = Mathf.Max(0, points);
            if (clamped == cachedPoints)
            {
                return;
            }

            cachedPoints = clamped;
            PlayerPrefs.SetInt(PointsKey, cachedPoints);
            PlayerPrefs.Save();

            OnPointsChanged?.Invoke(cachedPoints);
        }

        public static void AddPoints(int amount)
        {
            if (amount == 0)
            {
                return;
            }

            EnsureLoaded();
            SetPoints(cachedPoints + amount);
        }

        public static bool TrySpendPoints(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            EnsureLoaded();
            if (cachedPoints < amount)
            {
                return false;
            }

            SetPoints(cachedPoints - amount);
            return true;
        }

        public static void Clear()
        {
            cachedName = string.Empty;
            cachedAge = 0;
            cachedPoints = 0;
            isLoaded = true;

            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.DeleteKey(AgeKey);
            PlayerPrefs.DeleteKey(PointsKey);
            PlayerPrefs.DeleteKey(LegacyNameKey);
            PlayerPrefs.DeleteKey(LegacyAgeKey);
            PlayerPrefs.Save();

            OnProfileChanged?.Invoke(cachedName, cachedAge);
            OnPointsChanged?.Invoke(cachedPoints);
        }

        private static void EnsureLoaded()
        {
            if (isLoaded)
            {
                return;
            }

            // Migrate legacy Splash keys once if present so existing test profiles stay valid.
            if (!PlayerPrefs.HasKey(NameKey) && PlayerPrefs.HasKey(LegacyNameKey))
            {
                PlayerPrefs.SetString(NameKey, PlayerPrefs.GetString(LegacyNameKey, string.Empty));
            }

            if (!PlayerPrefs.HasKey(AgeKey) && PlayerPrefs.HasKey(LegacyAgeKey))
            {
                PlayerPrefs.SetInt(AgeKey, PlayerPrefs.GetInt(LegacyAgeKey, 0));
            }

            cachedName = PlayerPrefs.GetString(NameKey, string.Empty);
            cachedAge = PlayerPrefs.GetInt(AgeKey, 0);
            cachedPoints = Mathf.Max(0, PlayerPrefs.GetInt(PointsKey, 0));
            isLoaded = true;
        }
    }
}
