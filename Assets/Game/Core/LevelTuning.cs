using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>Extra seeds for levels whose first layout was too hard, too easy or unfair in the play tests.</summary>
    public static class LevelTuning
    {
        public static readonly Dictionary<int, uint> Seeds = new Dictionary<int, uint>
        {
            { 7, 2 }, { 10, 1 }, { 16, 4 }, { 17, 1 }, { 20, 1 }, { 21, 4 }, { 22, 1 }, { 25, 1 }, { 27, 3 },
            { 28, 4 }, { 30, 1 }, { 38, 3 }, { 40, 3 }, { 41, 4 }, { 45, 1 }, { 50, 2 }, { 51, 1 },
            { 54, 2 }, { 56, 3 }, { 57, 2 }, { 58, 6 }, { 60, 4 }, { 63, 1 }, { 66, 4 }, { 67, 2 },
            { 68, 4 }, { 70, 3 }, { 72, 3 }, { 74, 5 }, { 75, 3 }, { 78, 2 }, { 81, 1 }, { 83, 1 },
            { 86, 1 }, { 87, 2 }, { 88, 6 }, { 90, 4 }, { 93, 3 }, { 94, 4 }, { 95, 4 }, { 97, 2 }, { 98, 3 },
            { 100, 3 },
        };
        /// <summary>A little harder (above 0) or easier than the level's place in the game asks for. Found with "bot tune".</summary>
        public static readonly Dictionary<int, float> Extra = new Dictionary<int, float>
        {
            { 7, -0.08f }, { 10, -0.08f }, { 16, 0.08f }, { 17, 0.16f }, { 20, 0.24f }, { 21, -0.08f }, { 23, 0.16f },
            { 24, 0.08f }, { 25, -0.08f }, { 30, -0.08f }, { 37, 0.08f }, { 40, 0.16f }, { 41, -0.08f },
            { 42, 0.08f }, { 45, 0.08f }, { 47, 0.24f }, { 50, 0.08f }, { 51, 0.08f }, { 52, -0.16f }, { 54, 0.08f }, { 56, 0.08f },
            { 57, 0.16f }, { 58, 0.08f }, { 60, 0.08f }, { 62, -0.08f }, { 63, -0.08f }, { 65, -0.08f }, { 66, 0.08f }, { 67, -0.08f },
            { 68, 0.08f }, { 70, 0.16f }, { 75, 0.08f }, { 78, 0.08f }, { 80, 0.08f }, { 81, -0.08f },
            { 83, 0.08f }, { 84, 0.08f }, { 85, -0.08f }, { 86, -0.16f }, { 87, 0.08f }, { 88, -0.08f }, { 90, 0.08f }, { 93, -0.08f },
            { 94, 0.08f }, { 95, 0.08f }, { 96, 0.08f }, { 97, -0.08f }, { 98, 0.08f }, { 100, 0.08f },
        };
    }
}
