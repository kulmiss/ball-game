using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace BallGame
{
    /// <summary>
    /// Google Firebase. It tells us which levels people start, finish and skip, and nothing else about their play.
    /// The app's manifest keeps it off. It starts only after the privacy question is settled with a yes, or where the law asks for none.
    /// </summary>
    public sealed class FirebaseCounts : ICounts
    {
        bool _on, _starting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Services.MakeCounts = () => new FirebaseCounts();

        public void Allow(bool yes, bool lawAsks)
        {
            if (!yes) { if (_on) { _on = false; FirebaseAnalytics.SetAnalyticsCollectionEnabled(false); } return; }
            if (_on || _starting) return; _starting = true;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t =>
            {
                _starting = false; if (t.IsFaulted || t.IsCanceled || t.Result != DependencyStatus.Available) { Debug.Log("[Counts] not available"); return; }
                // Where the law asks, Google's own consent form passes the answer on. Elsewhere we say it here. Never for ads.
                if (!lawAsks) FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus> { { ConsentType.AnalyticsStorage, ConsentStatus.Granted } });
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true); _on = true;
            });
        }
        public void LevelStart(int level) { if (_on) FirebaseAnalytics.LogEvent("level_start", new Parameter("level", (long)level)); }
        public void LevelEnd(int level, bool won, int stars, int percent) { if (_on) FirebaseAnalytics.LogEvent("level_end", new Parameter("level", (long)level), new Parameter("success", won ? 1L : 0L), new Parameter("stars", (long)stars), new Parameter("percent", (long)percent)); }
        public void LevelSkip(int level) { if (_on) FirebaseAnalytics.LogEvent("level_skip", new Parameter("level", (long)level)); }
    }
}
