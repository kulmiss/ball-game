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
            string key = Environment.GetEnvironmentVariable("BALLGAME_KEYSTORE"); if (string.IsNullOrEmpty(key) || !File.Exists(key)) throw new BuildFailedException("Set BALLGAME_KEYSTORE, BALLGAME_KEYSTORE_PASS, BALLGAME_KEY and BALLGAME_KEY_PASS first");
            PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("BALLGAME_KEYSTORE_PASS"); PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("BALLGAME_KEY"); PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("BALLGAME_KEY_PASS");
            try { Build("Builds/ball-game.aab", BuildOptions.CompressWithLz4HC, true); } finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; }
        }
        static void Build(string path, BuildOptions o, bool bundle)
        {
            ProjectSetup.Run(); Directory.CreateDirectory("Builds"); EditorUserBuildSettings.buildAppBundle = bundle;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ProjectSetup.Scene }, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = o }).summary;
            if (r.result != BuildResult.Succeeded) throw new BuildFailedException("Build " + r.result + ", " + r.totalErrors + " errors"); Debug.Log("[Build] " + path + " " + new FileInfo(path).Length / 1048576 + " MB in " + r.totalTime);
        }
    }

    /// <summary>Adds the permission for short vibrations.</summary>
    public sealed class AndroidPermissions : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string ns = "http://schemas.android.com/apk/res/android"; string f = Path.Combine(path, "src/main/AndroidManifest.xml"); var d = new XmlDocument(); d.Load(f); const string want = "android.permission.VIBRATE";
            foreach (XmlElement e in d.GetElementsByTagName("uses-permission")) if (e.GetAttribute("name", ns) == want) return;
            var p = d.CreateElement("uses-permission"); p.SetAttribute("name", ns, want); d.DocumentElement.AppendChild(p); d.Save(f);
        }
    }
}
