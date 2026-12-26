using System;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BallGame.EditorTools
{
    /// <summary>Makes the phone app. Test app: an APK to install directly. Store app: an AAB for Google Play.</summary>
    public static class BuildGame
    {
        [MenuItem("Ball Game/Build test app (APK)")]
        public static void TestApk() => Build("Builds/ball-game-test.apk", BuildOptions.Development | BuildOptions.CompressWithLz4, false);
        [MenuItem("Ball Game/Build speed test app (APK)")]
        public static void SpeedApk() => Build("Builds/ball-game-speed.apk", BuildOptions.CompressWithLz4HC, false);
        [MenuItem("Ball Game/Build store app (AAB)")]
        public static void StoreBundle()
        {
            // The signing key stays outside the project. Its place and passwords come from the computer, never from the code.
            var open = ReleaseProblems(); foreach (var p in open) Debug.LogWarning("[Release] " + p);
            if (open.Count > 0 && Environment.GetEnvironmentVariable("BALLGAME_REHEARSAL") != "1") throw new BuildFailedException("Not ready for the store: " + string.Join("; ", open) + ". For a rehearsal build set BALLGAME_REHEARSAL=1");
            string key = Environment.GetEnvironmentVariable("BALLGAME_KEYSTORE"); if (string.IsNullOrEmpty(key) || !File.Exists(key)) throw new BuildFailedException("Set BALLGAME_KEYSTORE, BALLGAME_KEYSTORE_PASS, BALLGAME_KEY and BALLGAME_KEY_PASS first");
            PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("BALLGAME_KEYSTORE_PASS"); PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("BALLGAME_KEY"); PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("BALLGAME_KEY_PASS");
            try { Build("Builds/safari-roll-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode + ".aab", BuildOptions.CompressWithLz4HC, true); } finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; }
        }
        /// <summary>What still has to be filled in before the app may go to Google Play. Empty when all is ready.</summary>
        public static System.Collections.Generic.List<string> ReleaseProblems()
        {
            var l = new System.Collections.Generic.List<string>();
            if (!GameInfo.InStore) l.Add("GameInfo.InStore is false");
            if (!GameInfo.PrivacyUrl.StartsWith("https://")) l.Add("GameInfo.PrivacyUrl has no https address");
            if (GameInfo.RewardAdId == "" || GameInfo.BetweenAdId == "") l.Add("the AdMob ad unit IDs in GameInfo are empty, so the app would show no ads");
            const string ads = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"; if (File.Exists(ads) && File.ReadAllText(ads).Contains("ca-app-pub-3940256099942544")) l.Add("the AdMob app ID is still Google's sample");
            if (PlayerSettings.Android.bundleVersionCode < 1 || PlayerSettings.bundleVersion.Split('.').Length != 3) l.Add("the version is not like 1.0.0 with a version code");
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != GameInfo.PackageId) l.Add("the package ID is not " + GameInfo.PackageId);
            return l;
        }
        [MenuItem("Ball Game/Check release")]
        public static void CheckRelease() { var l = ReleaseProblems(); if (l.Count == 0) Debug.Log("[Release] Everything is filled in"); foreach (var p in l) Debug.LogWarning("[Release] Open: " + p); }
        static void Build(string path, BuildOptions o, bool bundle)
        {
            ProjectSetup.Run(); Directory.CreateDirectory("Builds"); EditorUserBuildSettings.buildAppBundle = bundle;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ProjectSetup.Scene }, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = o }).summary;
            if (r.result != BuildResult.Succeeded) throw new BuildFailedException("Build " + r.result + ", " + r.totalErrors + " errors"); Debug.Log("[Build] " + path + " " + new FileInfo(path).Length / 1048576 + " MB in " + r.totalTime);
        }
    }

    /// <summary>Adds what the phone features need to the app: three permissions, the reminder and its small icon.</summary>
    public sealed class AndroidExtras : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android";
        public int callbackOrder => 10;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string f = Path.Combine(path, "src/main/AndroidManifest.xml"); var d = new XmlDocument(); d.Load(f); var root = d.DocumentElement;
            Add(d, root, "uses-permission", "android.permission.VIBRATE"); Add(d, root, "uses-permission", "android.permission.POST_NOTIFICATIONS"); Add(d, root, "uses-permission", "android.permission.RECEIVE_BOOT_COMPLETED");
            var app = root["application"]; if (app == null) { app = d.CreateElement("application"); root.AppendChild(app); }
            var bell = Add(d, app, "receiver", "com.kulmis.safariroll.DailyReminder"); if (bell != null) { bell.SetAttribute("exported", Ns, "false"); var when = d.CreateElement("intent-filter"); bell.AppendChild(when); Add(d, when, "action", "android.intent.action.BOOT_COMPLETED"); }
            // Counting levels stays off until the privacy question is settled, never uses the advertising ID and never serves ads.
            foreach (var k in new[] { "firebase_analytics_collection_enabled", "google_analytics_adid_collection_enabled", "google_analytics_default_allow_analytics_storage", "google_analytics_default_allow_ad_storage", "google_analytics_default_allow_ad_user_data", "google_analytics_default_allow_ad_personalization_signals" }) Add(d, app, "meta-data", k)?.SetAttribute("value", Ns, "false");
            Theme(app, path); d.Save(f);
            string icons = Path.Combine(path, "src/main/res/drawable"); Directory.CreateDirectory(icons);
            File.WriteAllText(Path.Combine(icons, "ic_reminder.xml"), "<vector xmlns:android=\"" + Ns + "\" android:width=\"24dp\" android:height=\"24dp\" android:viewportWidth=\"24\" android:viewportHeight=\"24\"><path android:fillColor=\"#FFFFFFFF\" android:strokeColor=\"#FFFFFFFF\" android:strokeWidth=\"3\" android:strokeLineJoin=\"round\" android:pathData=\"M12,4 L14.2,9.2 L20,9.8 L15.7,13.6 L17,19.2 L12,16.3 L7,19.2 L8.3,13.6 L4,9.8 L9.8,9.2 Z\"/></vector>\n");
        }
        /// <summary>The very first picture has the colour of our splash screen instead of black. Phones from Android 12 on put the app's icon on it.</summary>
        static void Theme(XmlElement app, string path)
        {
            const string head = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n"; int n = 0; string res = Path.Combine(path, "src/main/res"); Directory.CreateDirectory(res + "/values"); Directory.CreateDirectory(res + "/values-v31"); string now = head, late = head;
            foreach (XmlNode a in app.ChildNodes)
            {
                if (!(a is XmlElement e) || e.Name != "activity" || !e.GetAttribute("theme", Ns).StartsWith("@style/")) continue; string from = e.GetAttribute("theme", Ns), name = "SafariStart" + n++; e.SetAttribute("theme", Ns, "@style/" + name);
                string body = "  <style name=\"" + name + "\" parent=\"" + from + "\">\n    <item name=\"android:windowBackground\">@color/safari_start</item>\n"; now += body + "  </style>\n"; late += body + "    <item name=\"android:windowSplashScreenBackground\">@color/safari_start</item>\n  </style>\n";
            }
            if (n == 0) { UnityEngine.Debug.LogWarning("[Build] No activity theme found: the first picture stays as Unity makes it"); return; }
            File.WriteAllText(res + "/values/safari_start.xml", now + "  <color name=\"safari_start\">#F3703A</color>\n</resources>\n"); File.WriteAllText(res + "/values-v31/safari_start.xml", late + "</resources>\n");
        }
        /// <summary>Adds an entry with this name, or returns null if it is already there.</summary>
        static XmlElement Add(XmlDocument d, XmlElement parent, string tag, string name)
        {
            foreach (XmlNode n in parent.ChildNodes) if (n is XmlElement e && e.Name == tag && e.GetAttribute("name", Ns) == name) return null;
            var p = d.CreateElement(tag); p.SetAttribute("name", Ns, name); parent.AppendChild(p); return p;
        }
    }
}
