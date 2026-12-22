using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>Extra seeds for levels whose first layout was too hard, too easy or unfair in the play tests.</summary>
    public static class LevelTuning
    {
        public static readonly Dictionary<int, uint> Seeds = new Dictionary<int, uint>();
    }
}
