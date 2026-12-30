using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace BallGame
{
    /// <summary>
    /// Google AdMob. Asks for consent first where the law needs it, and only then loads ads.
    /// Test builds always use Google's test ads, so that nobody taps on a real ad by mistake.
    /// </summary>
    public sealed class GoogleAds : MonoBehaviour, IAds
    {
        const string TestReward = "ca-app-pub-3940256099942544/5224354917", TestBetween = "ca-app-pub-3940256099942544/1033173712";
        RewardedAd _reward; InterstitialAd _between; bool _started, _asking; int _rewardFails, _betweenFails; float _rewardAt, _betweenAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Services.MakeAds = () =>
        {
            if (!Debug.isDebugBuild && GameInfo.RewardAdId == "" && GameInfo.BetweenAdId == "") return null; // no ad account yet
            var g = new GameObject("Ads"); DontDestroyOnLoad(g); return g.AddComponent<GoogleAds>();
        };
        static string RewardId => Debug.isDebugBuild ? TestReward : GameInfo.RewardAdId;
        static string BetweenId => Debug.isDebugBuild ? TestBetween : GameInfo.BetweenAdId;

        void Start() { MobileAds.RaiseAdEventsOnUnityMainThread = true; Ask(); }
        /// <summary>Consent. Without internet this fails quietly and is tried again when the game comes back to the front.</summary>
        void Ask()
        {
            if (_started || _asking || Application.internetReachability == NetworkReachability.NotReachable) return; _asking = true;
            ConsentInformation.Update(new ConsentRequestParameters(), error =>
            {
                if (error != null) { _asking = false; Debug.Log("[Ads] consent: " + error.Message); Begin(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(problem => { _asking = false; if (problem != null) Debug.Log("[Ads] consent form: " + problem.Message); TellCounts(); Begin(); });
            });
        }
        /// <summary>Counting levels is fine where the law asks nothing. Elsewhere it needs a yes to the first purpose, keeping data on the phone.</summary>
        static void TellCounts()
        {
            bool free = ConsentInformation.ConsentStatus == ConsentStatus.NotRequired, yes = free || (ConsentInformation.ConsentStatus == ConsentStatus.Obtained && (ApplicationPreferences.GetString("IABTCF_PurposeConsents") ?? "").StartsWith("1", StringComparison.Ordinal)); Services.Counts.Allow(yes, !free);
        }
        void Begin()
        {
            if (_started || !ConsentInformation.CanRequestAds()) return; _started = true;
            MobileAds.Initialize(status => { if (status == null) { _started = false; return; } LoadReward(); LoadBetween(); });
        }
        void OnApplicationPause(bool away) { if (!away) Ask(); }

        // ---------- loading ----------
        /// <summary>Waits longer after every failure: 10 seconds, 20, 40 ... at most 5 minutes.</summary>
        static float Wait(int fails) => Mathf.Min(300, 5 * Mathf.Pow(2, Mathf.Min(fails, 7)));
        void LoadReward()
        {
            _reward?.Destroy(); _reward = null; if (RewardId == "") return;
            RewardedAd.Load(RewardId, new AdRequest(), (ad, error) => { if (error != null || ad == null) { _rewardFails++; Invoke(nameof(LoadReward), Wait(_rewardFails)); return; } _rewardFails = 0; _reward = ad; _rewardAt = Time.realtimeSinceStartup; });
        }
        void LoadBetween()
        {
            _between?.Destroy(); _between = null; if (BetweenId == "") return;
            InterstitialAd.Load(BetweenId, new AdRequest(), (ad, error) => { if (error != null || ad == null) { _betweenFails++; Invoke(nameof(LoadBetween), Wait(_betweenFails)); return; } _betweenFails = 0; _between = ad; _betweenAt = Time.realtimeSinceStartup; });
        }

        // ---------- showing ----------
        static void Quiet(bool on) { AudioListener.pause = on; }
        /// <summary>Google takes back an ad that was loaded more than an hour ago. Then a fresh one is loaded, so that the button never leads to nothing.</summary>
        static bool Old(float at) => Time.realtimeSinceStartup - at > 55 * 60;
        public bool RewardReady { get { if (_reward != null && Old(_rewardAt)) LoadReward(); return _reward != null && _reward.CanShowAd(); } }
        public void ShowReward(Action<bool> done)
        {
            if (!RewardReady) { done(false); return; } bool earned = false, over = false; var ad = _reward;
            void End() { if (over) return; over = true; Quiet(false); LoadReward(); done(earned); }
            // The two messages may arrive in the wrong order, so a missing reward gets a moment to come after the ad has closed.
            System.Collections.IEnumerator Closed() { for (float t = 0; t < .7f && !earned; t += Time.unscaledDeltaTime) yield return null; End(); }
            ad.OnAdFullScreenContentClosed += () => StartCoroutine(Closed()); ad.OnAdFullScreenContentFailed += e => End(); Quiet(true); ad.Show(r => earned = true);
        }
        public void ShowBetweenLevels(Action<bool> done)
        {
            if (_between != null && Old(_betweenAt)) LoadBetween(); if (_between == null || !_between.CanShowAd()) { done(false); return; } bool over = false; var ad = _between;
            void End(bool shown) { if (over) return; over = true; Quiet(false); LoadBetween(); done(shown); }
            ad.OnAdFullScreenContentClosed += () => End(true); ad.OnAdFullScreenContentFailed += e => End(false); Quiet(true); ad.Show();
        }

        // ---------- privacy ----------
        public bool PrivacyChoice => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public void ShowPrivacy() => ConsentForm.ShowPrivacyOptionsForm(e => { if (e != null) Debug.Log("[Ads] privacy form: " + e.Message); TellCounts(); });
    }
}
