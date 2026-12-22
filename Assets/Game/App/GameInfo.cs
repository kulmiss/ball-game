namespace BallGame
{
    /// <summary>Names and links in one place. The game's name is not final yet.</summary>
    public static class GameInfo
    {
        public const string Title = "Savanna to Summit";
        public const string PackageId = "com.myapk.ballgame";
        public const string StoreUrl = "https://play.google.com/store/apps/details?id=" + PackageId;
        /// <summary>Set to true for the first store release. Only then the game asks for a rating.</summary>
        public static readonly bool InStore = false;
        /// <summary>The ad places from the AdMob account. While they are empty, the store version shows no ads. Test builds use Google's test ads.</summary>
        public static readonly string RewardAdId = "", BetweenAdId = "";
        /// <summary>Filled in before the store release. The settings button is hidden while it is empty.</summary>
        public static readonly string PrivacyUrl = "";
    }
}
