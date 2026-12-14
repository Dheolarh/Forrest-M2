using System;
using System.Collections.Generic;
using Forest.Core;

namespace Forest.GameSystem
{
    public static class MatchSession
    {
        private static readonly List<MatchPlayerInfo> players = new List<MatchPlayerInfo>(4);

        public static bool HasActiveMatch { get; private set; }
        public static GameMode CurrentMode { get; private set; } = GameMode.Standard;
        public static GameLevel CurrentLevel { get; private set; } = GameLevel.Level1;
        public static IReadOnlyList<MatchPlayerInfo> Players => players;

        public static event Action<GameLevel> OnLevelChanged;
        public static event Action OnMatchStarted;

        public static void StartMatch(GameMode mode, GameLevel startingLevel, IReadOnlyList<MatchPlayerInfo> roster)
        {
            players.Clear();
            if (roster != null)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    if (roster[i] != null)
                    {
                        players.Add(roster[i]);
                    }
                }
            }

            CurrentMode = mode;
            CurrentLevel = startingLevel;
            HasActiveMatch = players.Count > 0;

            OnMatchStarted?.Invoke();
            OnLevelChanged?.Invoke(CurrentLevel);
        }

        public static bool CanAdvanceLevel()
        {
            return CurrentLevel < GameLevel.Level3;
        }

        public static bool TryAdvanceLevel()
        {
            if (!CanAdvanceLevel())
            {
                return false;
            }

            SetLevel(CurrentLevel + 1);
            return true;
        }

        public static void SetLevel(GameLevel newLevel)
        {
            if (CurrentLevel == newLevel)
            {
                return;
            }

            CurrentLevel = newLevel;
            OnLevelChanged?.Invoke(CurrentLevel);
        }

        public static MatchPlayerInfo GetLocalPlayer()
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (!players[i].isAI)
                {
                    return players[i];
                }
            }

            return null;
        }

        public static void AddLocalPlayerPoints(int delta)
        {
            MatchPlayerInfo local = GetLocalPlayer();
            if (local != null)
            {
                local.points = Math.Max(0, local.points + delta);
            }

            PlayerProfile.AddPoints(delta);
        }

        public static void Clear()
        {
            players.Clear();
            HasActiveMatch = false;
            CurrentMode = GameMode.Standard;
            CurrentLevel = GameLevel.Level1;
        }
    }
}
