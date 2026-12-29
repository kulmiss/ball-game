using System;
using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>Everything that is kept between plays. Plain fields so that Unity can turn it into JSON.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 1;
        public int Coins;
        /// <summary>Highest level that can be played, 1 to 100.</summary>
        public int Unlocked = 1;
        /// <summary>Index = level number. 0 not finished, 1 to 3 stars. Bonus levels use 1 for finished.</summary>
        public int[] Stars = new int[LevelBuilder.LevelCount + 1];
        /// <summary>Falls since the level was last finished, for the skip button.</summary>
        public int[] Fails = new int[LevelBuilder.LevelCount + 1];
        public List<string> Balls = new List<string> { "classic" };
        public List<string> Trails = new List<string> { "none" };
        public string Ball = "classic", Trail = "none";
        public bool[] Lanterns = new bool[5];
        public bool[] WorldBonus = new bool[5];
        public int DailyIndex, DailyClaims, LastDaily;     // LastDaily is a day number, 0 = never
        public int LevelsDone, LevelsSinceAd;
        /// <summary>The three goals of the day: which day, which kind, how much is needed, how far, and what was paid.</summary>
        public int MissionDay; public int[] MissionKind = new int[3], MissionNeed = new int[3], MissionHave = new int[3]; public bool[] MissionPaid = new bool[3]; public bool MissionBonus;
        public bool Ghost = true;
        public bool NoAds, Sound = true, Music = true, Vibration = true, Reminder, AskedReminder, SeenIntro, AskedReview;
        public int SlowStarts;                              // how often the phone could not keep up with a 90 or 120 screen
        public bool AutoQuality = true; public int Detail = -1; public string DetailFor = ""; // the game picks the detail by itself, for this phone
        public int Quality = 1;                             // 0 low, 1 medium, 2 high
        public float Swipe = 1f;
        /// <summary>Purchases already handed out, so that none is paid twice.</summary>
        public List<string> Orders = new List<string>();

        /// <summary>Repairs data from an older version or a damaged file.</summary>
        public SaveData Fix()
        {
            int n = LevelBuilder.LevelCount + 1;
            if (Stars == null || Stars.Length != n) Array.Resize(ref Stars, n); if (Fails == null || Fails.Length != n) Array.Resize(ref Fails, n);
            if (Lanterns == null || Lanterns.Length != 5) Array.Resize(ref Lanterns, 5); if (WorldBonus == null || WorldBonus.Length != 5) Array.Resize(ref WorldBonus, 5);
            if (MissionKind == null || MissionKind.Length != 3 || MissionNeed == null || MissionNeed.Length != 3 || MissionHave == null || MissionHave.Length != 3 || MissionPaid == null || MissionPaid.Length != 3) { MissionDay = 0; MissionKind = new int[3]; MissionNeed = new int[3]; MissionHave = new int[3]; MissionPaid = new bool[3]; }
            for (int i = 0; i < 3; i++) if (MissionDay != 0 && (MissionNeed[i] <= 0 || MissionKind[i] < 0 || MissionKind[i] > 6 || MissionHave[i] < 0)) MissionDay = 0;   // damaged goals are made again
            Balls ??= new List<string>(); Trails ??= new List<string>(); Orders ??= new List<string>();
            if (!Balls.Contains("classic")) Balls.Insert(0, "classic"); if (!Trails.Contains("none")) Trails.Insert(0, "none");
            if (Ball == null || !Balls.Contains(Ball) || Core.Balls.IndexOf(Ball) < 0) Ball = "classic"; if (Trail == null || !Trails.Contains(Trail)) Trail = "none";
            Coins = Math.Min(int.MaxValue / 2, Math.Max(0, Coins)); LevelsDone = Math.Max(0, LevelsDone); LevelsSinceAd = Math.Max(0, LevelsSinceAd); DailyClaims = Math.Max(0, DailyClaims); LastDaily = Math.Max(0, LastDaily); Unlocked = Math.Min(LevelBuilder.LevelCount, Math.Max(1, Unlocked)); Quality = Math.Min(2, Math.Max(0, Quality)); Detail = Math.Min(SpeedGuard.Most, Math.Max(-1, Detail)); DetailFor ??= ""; SlowStarts = Math.Max(0, SlowStarts); Swipe = M.Clamp(!(Swipe > 0) ? 1 : Swipe, 0.5f, 1.6f);
            for (int i = 0; i < n; i++) { Stars[i] = Math.Min(3, Math.Max(0, Stars[i])); Fails[i] = Math.Max(0, Fails[i]); } DailyIndex = ((DailyIndex % 7) + 7) % 7; return this;
        }
    }
}
