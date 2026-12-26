using System;

namespace BallGame
{
    /// <summary>The ads and shop add-ons put themselves in here when they are part of the app. Without them the game simply has none.</summary>
    public static class Services
    {
        public static Func<IAds> MakeAds;
        public static Func<ICounts> MakeCounts;
        /// <summary>The one that is in use. The ads part tells it the answer to the privacy question.</summary>
        public static ICounts Counts = new NoCounts();
        /// <summary>Gets a function that hands out a product for an order number and saves the game. It returns true once that is done.</summary>
        public static Func<Func<string, string, bool>, IStore> MakeStore;
    }
    /// <summary>Counts which levels people start, finish and skip. Off until Allow(true).</summary>
    public interface ICounts
    {
        /// <summary>lawAsks is true where the privacy form was needed.</summary>
        void Allow(bool yes, bool lawAsks);
        void LevelStart(int level); void LevelEnd(int level, bool won, int stars, int percent); void LevelSkip(int level);
    }
    public sealed class NoCounts : ICounts { public void Allow(bool y, bool l) { } public void LevelStart(int l) { } public void LevelEnd(int l, bool w, int s, int p) { } public void LevelSkip(int l) { } }
    /// <summary>Ads.</summary>
    public interface IAds
    {
        bool RewardReady { get; }
        /// <summary>Calls done(true) only if the player earned the reward.</summary>
        void ShowReward(Action<bool> done);
        /// <summary>Calls done(true) if an ad was really shown.</summary>
        void ShowBetweenLevels(Action<bool> done);
        /// <summary>True where the law wants a button to change the privacy choice.</summary>
        bool PrivacyChoice { get; }
        void ShowPrivacy();
    }
    public sealed class NoAds : IAds
    {
        public bool RewardReady => false;
        public void ShowReward(Action<bool> done) => done(false);
        public void ShowBetweenLevels(Action<bool> done) => done(false); public bool PrivacyChoice => false; public void ShowPrivacy() { }
    }
    /// <summary>Gives the reward at once so that the buttons can be tested without a network. Used in test builds only.</summary>
    public sealed class PretendAds : IAds
    {
        public bool RewardReady => true;
        public void ShowReward(Action<bool> done) { UnityEngine.Debug.Log("[Pretend ad] reward"); done(true); }
        public void ShowBetweenLevels(Action<bool> done) { UnityEngine.Debug.Log("[Pretend ad] between levels"); done(true); }
        public bool PrivacyChoice => false; public void ShowPrivacy() { }
    }
    /// <summary>Purchases. Prices come from Google Play, so Price returns null until the store is connected.</summary>
    public interface IStore { bool Ready { get; } string Price(string product); void Buy(string product, Action<bool> done); void Restore(Action<bool> done); }
    public sealed class NoStore : IStore { public bool Ready => false; public string Price(string p) => null; public void Buy(string p, Action<bool> d) => d(false); public void Restore(Action<bool> d) => d(false); }
}
