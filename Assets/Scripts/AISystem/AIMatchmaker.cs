using System.Collections.Generic;
using UnityEngine;
using Forest.Core;
using Forest.GameSystem;

namespace Forest.AISystem
{
    public static class AIMatchmaker
    {
        public static void CreatePrototypeMatch(
            GameMode mode,
            GameLevel startingLevel = GameLevel.Level1,
            int aiOpponentCount = 3,
            AIAvatarCatalog catalog = null,
            Sprite localPlayerAvatar = null)
        {
            var roster = new List<MatchPlayerInfo>(4);

            string humanName = string.IsNullOrWhiteSpace(PlayerProfile.PlayerName) ? "Player" : PlayerProfile.PlayerName;
            int humanAge = PlayerProfile.PlayerAge > 0 ? PlayerProfile.PlayerAge : AIProfileGenerator.StandardMinAge;

            roster.Add(new MatchPlayerInfo(
                playerId: "local_player",
                playerName: humanName,
                age: humanAge,
                avatar: localPlayerAvatar,
                isAI: false,
                boardIndex: 0,
                points: 0));

            List<MatchPlayerInfo> aiOpponents = AIProfileGenerator.GenerateOpponents(mode, aiOpponentCount, catalog, startingBoardIndex: 1, excludeAvatar: localPlayerAvatar);
            for (int i = 0; i < aiOpponents.Count; i++)
            {
                roster.Add(aiOpponents[i]);
            }

            MatchSession.StartMatch(mode, startingLevel, roster);
        }
    }
}
