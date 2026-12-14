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
            int startingBoardIndex = 1)
        {
            int clampedCount = Mathf.Clamp(count, 1, 3);
            var results = new List<MatchPlayerInfo>(clampedCount);

            IReadOnlyList<string> namePool = (catalog != null && catalog.ShortNames != null && catalog.ShortNames.Count > 0)
                ? catalog.ShortNames
                : DefaultShortNames;

            IReadOnlyList<Sprite> avatarPool = catalog != null ? catalog.Avatars : null;

            List<int> nameIndices = BuildShuffledIndices(namePool.Count);
            List<int> avatarIndices = avatarPool != null && avatarPool.Count > 0
                ? BuildShuffledIndices(avatarPool.Count)
                : null;

            GetAgeRange(mode, out int minAge, out int maxAge);

            for (int i = 0; i < clampedCount; i++)
            {
                string aiName = namePool[nameIndices[i % nameIndices.Count]];
                int aiAge = Random.Range(minAge, maxAge + 1);
                Sprite aiAvatar = avatarIndices != null
                    ? avatarPool[avatarIndices[i % avatarIndices.Count]]
                    : null;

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
