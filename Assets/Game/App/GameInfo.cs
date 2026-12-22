namespace BallGame
{
    /// <summary>Names and links in one place. The package ID must never change after the first upload.</summary>
    public static class GameInfo
    {
        public const string Title = "Safari Roll";
        public const string PackageId = "com.kulmis.safariroll";
        public const string StoreUrl = "https://play.google.com/store/apps/details?id=" + PackageId;
        /// <summary>Set to true for the first store release. Only then the game asks for a rating.</summary>
        public static readonly bool InStore = false;
        /// <summary>The ad places from the AdMob account. While they are empty, the store version shows no ads. Test builds use Google's test ads.</summary>
        public static readonly string RewardAdId = "", BetweenAdId = "";
        /// <summary>Filled in before the store release. The settings button is hidden while it is empty.</summary>
        public static readonly string PrivacyUrl = "";
    }
}
