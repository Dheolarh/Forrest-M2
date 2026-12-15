using System.Collections.Generic;
using UnityEngine;
using Forest.GameSystem;

namespace Forest.AISystem
{
    public static class AIProfileGenerator
    {
        public const int StandardMinAge = 8;
        public const int StandardMaxAge = 11;
        public const int FamilyMinAge = 12;
        public const int FamilyMaxAge = 25;

        private static readonly string[] DefaultShortNames =
        {
            "Lucy", "John", "Maya", "Liam",
            "Zoe", "Noah", "Emma", "Leo",
            "Aria", "Eli", "Nora", "Sam",
            "Lily", "Max", "Ruby", "Owen"
        };

        public static List<MatchPlayerInfo> GenerateOpponents(
            GameMode mode,
            int count,
            AIAvatarCatalog catalog = null,
            int startingBoardIndex = 1,
            Sprite excludeAvatar = null)
        {
            int clampedCount = Mathf.Clamp(count, 1, 3);
            var results = new List<MatchPlayerInfo>(clampedCount);
            GetAgeRange(mode, out int minAge, out int maxAge);

            if (catalog != null && catalog.Entries != null && catalog.Entries.Count > 0)
            {
                List<AvatarEntry> validEntries = new List<AvatarEntry>(catalog.Entries.Count);
                for (int i = 0; i < catalog.Entries.Count; i++)
                {
                    if (catalog.Entries[i].avatar != null && catalog.Entries[i].avatar != excludeAvatar)
                    {
                        validEntries.Add(catalog.Entries[i]);
                    }
                }

                if (validEntries.Count > 0)
                {
                    List<int> entryIndices = BuildShuffledIndices(validEntries.Count);
                    for (int i = 0; i < clampedCount; i++)
                    {
                        AvatarEntry picked = validEntries[entryIndices[i % entryIndices.Count]];
                        string aiName = string.IsNullOrWhiteSpace(picked.name) ? picked.avatar.name : picked.name;
                        int aiAge = Random.Range(minAge, maxAge + 1);
                        string id = $"ai_{i + 1}_{aiName.ToLowerInvariant()}";
                        results.Add(new MatchPlayerInfo(id, aiName, aiAge, picked.avatar, isAI: true, boardIndex: startingBoardIndex + i, points: 0));
                    }
                    return results;
                }
            }

            IReadOnlyList<string> namePool = (catalog != null && catalog.ShortNames != null && catalog.ShortNames.Count > 0)
                ? catalog.ShortNames
                : DefaultShortNames;

            List<Sprite> filteredAvatars = null;
            if (catalog != null && catalog.Avatars != null && catalog.Avatars.Count > 0)
            {
                filteredAvatars = new List<Sprite>(catalog.Avatars.Count);
                for (int i = 0; i < catalog.Avatars.Count; i++)
                {
                    if (catalog.Avatars[i] != null && catalog.Avatars[i] != excludeAvatar)
                    {
                        filteredAvatars.Add(catalog.Avatars[i]);
                    }
                }
            }

            List<int> nameIndices = BuildShuffledIndices(namePool.Count);
            List<int> avatarIndices = filteredAvatars != null && filteredAvatars.Count > 0
                ? BuildShuffledIndices(filteredAvatars.Count)
                : null;

            for (int i = 0; i < clampedCount; i++)
            {
                Sprite aiAvatar = avatarIndices != null
                    ? filteredAvatars[avatarIndices[i % avatarIndices.Count]]
                    : null;

                string aiName = (aiAvatar != null && !string.IsNullOrWhiteSpace(aiAvatar.name))
                    ? aiAvatar.name
                    : namePool[nameIndices[i % nameIndices.Count]];

                int aiAge = Random.Range(minAge, maxAge + 1);
                string id = $"ai_{i + 1}_{aiName.ToLowerInvariant()}";
                int boardIndex = startingBoardIndex + i;

                results.Add(new MatchPlayerInfo(id, aiName, aiAge, aiAvatar, isAI: true, boardIndex: boardIndex, points: 0));
            }

            return results;
        }

        public static void GetAgeRange(GameMode mode, out int minAge, out int maxAge)
        {
            if (mode == GameMode.Family)
            {
                minAge = FamilyMinAge;
                maxAge = FamilyMaxAge;
                return;
            }

            minAge = StandardMinAge;
            maxAge = StandardMaxAge;
        }

        private static List<int> BuildShuffledIndices(int length)
        {
            var indices = new List<int>(length);
            for (int i = 0; i < length; i++)
            {
                indices.Add(i);
            }

            for (int i = length - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                (indices[i], indices[swapIndex]) = (indices[swapIndex], indices[i]);
            }

            return indices;
        }
    }
}
