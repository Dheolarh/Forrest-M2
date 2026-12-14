using System;
using UnityEngine;

namespace Forest.GameSystem
{
    public enum GameMode
    {
        Standard = 0,
        Family = 1
    }

    public enum GameLevel
    {
        Level1 = 1,
        Level2 = 2,
        Level3 = 3
    }

    [Serializable]
    public sealed class MatchPlayerInfo
    {
        public string playerId;
        public string playerName;
        public int age;
        public Sprite avatar;
        public bool isAI;
        public int boardIndex;
        public int points;

        public MatchPlayerInfo(string playerId, string playerName, int age, Sprite avatar, bool isAI, int boardIndex, int points = 0)
        {
            this.playerId = playerId;
            this.playerName = playerName;
            this.age = age;
            this.avatar = avatar;
            this.isAI = isAI;
            this.boardIndex = boardIndex;
            this.points = points;
        }
    }
}
