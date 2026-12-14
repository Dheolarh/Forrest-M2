using Forest.GameSystem;

namespace Forest.AISystem
{
    public sealed class AIPlayerController
    {
        public MatchPlayerInfo Profile { get; }
        public GameLevel CurrentLevel { get; private set; }

        public AIPlayerController(MatchPlayerInfo profile, GameLevel initialLevel)
        {
            Profile = profile;
            CurrentLevel = initialLevel;
        }

        public void SetLevel(GameLevel level)
        {
            CurrentLevel = level;
        }

        public void AddPoints(int delta)
        {
            if (Profile == null || delta == 0)
            {
                return;
            }

            Profile.points = System.Math.Max(0, Profile.points + delta);
        }
    }
}
