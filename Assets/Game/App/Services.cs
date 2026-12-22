using System;

namespace BallGame
{
    /// <summary>Ads. The real network is added in the ads phase; until then this never shows anything.</summary>
    public interface IAds
    {
        bool RewardReady { get; }
        /// <summary>Calls done(true) only if the player earned the reward.</summary>
        void ShowReward(Action<bool> done);
        void ShowBetweenLevels(Action done);
    }
    public sealed class NoAds : IAds
    {
        public bool RewardReady => false;
        public void ShowReward(Action<bool> done) => done(false);
        public void ShowBetweenLevels(Action done) => done();
    }
    /// <summary>Gives the reward at once so that the buttons can be tested without a network. Used in test builds only.</summary>
    public sealed class PretendAds : IAds
    {
        public bool RewardReady => true;
        public void ShowReward(Action<bool> done) { UnityEngine.Debug.Log("[Pretend ad] reward"); done(true); }
        public void ShowBetweenLevels(Action done) { UnityEngine.Debug.Log("[Pretend ad] between levels"); done(); }
    }
    /// <summary>Purchases. Prices come from Google Play, so Price returns null until the store is connected.</summary>
    public interface IStore { bool Ready { get; } string Price(string product); void Buy(string product, Action<bool> done); void Restore(Action<bool> done); }
    public sealed class NoStore : IStore { public bool Ready => false; public string Price(string p) => null; public void Buy(string p, Action<bool> d) => d(false); public void Restore(Action<bool> d) => d(false); }
}
