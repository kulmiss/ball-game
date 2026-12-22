using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>Extra seeds for levels whose first layout was too hard, too easy or unfair in the play tests.</summary>
    public static class LevelTuning
    {
        public static readonly Dictionary<int, uint> Seeds = new Dictionary<int, uint>
        {
            { 22, 1 }, { 28, 4 }, { 38, 3 }, { 58, 5 }, { 70, 2 }, { 72, 3 }, { 74, 5 }, { 88, 4 },
        };
    }
}
