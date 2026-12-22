using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BallGame.EditorTools
{
    /// <summary>Fills in an AdMob app ID so that the game can start. Does nothing while the ads package is not there, and never replaces an ID that is already set.</summary>
    public static class AdSetup
    {
        /// <summary>Google's public sample app ID. The real one goes into the AdMob settings before the store release.</summary>
        public const string SampleAppId = "ca-app-pub-3940256099942544~3347511713";

        [MenuItem("Ball Game/Set up test ads")]
        public static void Run()
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")).FirstOrDefault(x => x != null); if (t == null) return;
            var s = (ScriptableObject)t.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, null); var id = t.GetProperty("GoogleMobileAdsAndroidAppId");
            if (!string.IsNullOrEmpty((string)id.GetValue(s))) return; id.SetValue(s, SampleAppId); EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); Debug.Log("[Ads] Google's sample app ID is set");
        }
    }
}
