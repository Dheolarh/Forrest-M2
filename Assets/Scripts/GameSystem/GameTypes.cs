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
        public Color avatarBgColor = Color.white;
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

        public static readonly Color[] AvatarBgPalette =
        {
            new Color32(0xD6, 0xF3, 0xFA, 0xFF), // sky
            new Color32(0xEF, 0xCC, 0xF5, 0xFF), // lavender
            new Color32(0xC8, 0xF2, 0xD3, 0xFF), // mint
            new Color32(0xFF, 0xE5, 0xB4, 0xFF), // peach
            new Color32(0xFF, 0xD6, 0xE0, 0xFF), // rose
            new Color32(0xF9, 0xF3, 0xB8, 0xFF), // lemon
            new Color32(0xD5, 0xE3, 0xFF, 0xFF), // periwinkle
            new Color32(0xFF, 0xDF, 0xC4, 0xFF), // apricot
            new Color32(0xD2, 0xF5, 0xE3, 0xFF), // seafoam
            new Color32(0xE8, 0xDA, 0xEF, 0xFF), // lilac
            new Color32(0xFA, 0xD7, 0xA0, 0xFF), // honey
            new Color32(0xD0, 0xEC, 0xE8, 0xFF), // aqua
            new Color32(0xF5, 0xCB, 0xA7, 0xFF), // sand
            new Color32(0xE2, 0xF0, 0xCB, 0xFF), // sage
            new Color32(0xFF, 0xDA, 0xC1, 0xFF), // coral
            new Color32(0xD4, 0xE6, 0xF1, 0xFF), // powder blue
            new Color32(0xFD, 0xED, 0xEC, 0xFF), // blush
            new Color32(0xE8, 0xF8, 0xF5, 0xFF), // ice
            new Color32(0xFE, 0xF9, 0xE7, 0xFF), // cream
            new Color32(0xEB, 0xDE, 0xF0, 0xFF), // orchid
            new Color32(0xD5, 0xF5, 0xE3, 0xFF), // pistachio
            new Color32(0xFC, 0xF3, 0xCF, 0xFF), // butter
            new Color32(0xD6, 0xEA, 0xF8, 0xFF), // baby blue
            new Color32(0xF6, 0xDD, 0xCC, 0xFF), // melon
            new Color32(0xE5, 0xE7, 0xE9, 0xFF)  // pearl
        };
    }
}
