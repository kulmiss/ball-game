using BallGame.Core;
using UnityEngine;

namespace BallGame
{
    /// <summary>Phone features: short vibrations and sharing.</summary>
    public static class Device
    {
#if UNITY_2022_2_OR_NEWER
        static float ScreenRate => (float)Screen.currentResolution.refreshRateRatio.value;
#else
        static float ScreenRate => Screen.currentResolution.refreshRate;
#endif
        static float _best;
        /// <summary>The most pictures a second the screen can show. Many phones report only 60 while nothing moves, so the list of the screen's speeds is asked too.</summary>
        public static float BestRate => _best > 0 ? _best : _best = Mathf.Max(ScreenRate, ListedRate());
#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly System.Collections.Generic.List<float> _rates = new System.Collections.Generic.List<float>(); static AndroidJavaObject _vib; static int _sdk;
        static AndroidJavaObject Activity => UnityEngine.Android.AndroidApplication.currentActivity;
        static float ListedRate()
        {
            float best = 0; _rates.Clear(); try
            {
                using (var w = Activity.Call<AndroidJavaObject>("getWindowManager")) using (var d = w.Call<AndroidJavaObject>("getDefaultDisplay")) using (var now = d.Call<AndroidJavaObject>("getMode"))
                {
                    int width = now.Call<int>("getPhysicalWidth"); foreach (var m in d.Call<AndroidJavaObject[]>("getSupportedModes")) using (m) if (m.Call<int>("getPhysicalWidth") == width) { float r = m.Call<float>("getRefreshRate"); _rates.Add(r); best = Mathf.Max(best, r); }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("Screen speeds: " + e.Message); } return best;
        }
        /// <summary>Asks the phone to run its screen at this speed while the game is open.</summary>
        public static void WantRate(int rate)
        {
            float ask = SpeedGuard.RateToAsk(rate, _rates); try
            {
                var a = Activity; a.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try { using (var w = a.Call<AndroidJavaObject>("getWindow")) using (var p = w.Call<AndroidJavaObject>("getAttributes")) { p.Set("preferredRefreshRate", ask); w.Call("setAttributes", p); } }
                    catch (System.Exception e) { Debug.LogWarning("Screen speed: " + e.Message); }
                }));
            }
            catch (System.Exception e) { Debug.LogWarning("Screen speed: " + e.Message); }
        }
        /// <summary>While a ball rolls, a swipe that starts at the left or right edge belongs to the game. Otherwise Android takes it for its "back" and the game pauses.</summary>
        public static void KeepEdges(bool on)
        {
            try
            {
                using (var v = new AndroidJavaClass("android.os.Build$VERSION")) if (v.GetStatic<int>("SDK_INT") < 29) return; var a = Activity;
                a.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using (var w = a.Call<AndroidJavaObject>("getWindow")) using (var view = w.Call<AndroidJavaObject>("getDecorView")) using (var list = new AndroidJavaObject("java.util.ArrayList"))
                        {
                            if (on) using (var all = new AndroidJavaObject("android.graphics.Rect", 0, 0, view.Call<int>("getWidth"), view.Call<int>("getHeight"))) list.Call<bool>("add", all);
                            w.Call("setSystemGestureExclusionRects", list);
                        }
                    }
                    catch (System.Exception e) { Debug.LogWarning("Screen edges: " + e.Message); }
                }));
            }
            catch (System.Exception e) { Debug.LogWarning("Screen edges: " + e.Message); }
        }
        public static void Buzz(int ms)
        {
            try
            {
                if (_vib == null) { using (var v = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = v.GetStatic<int>("SDK_INT"); _vib = Activity.Call<AndroidJavaObject>("getSystemService", "vibrator"); }
                if (_sdk >= 26) using (var c = new AndroidJavaClass("android.os.VibrationEffect")) using (var e = c.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, -1)) _vib.Call("vibrate", e);
                else _vib.Call("vibrate", (long)ms);
            }
            catch (System.Exception e) { Debug.LogWarning("Vibration: " + e.Message); }
        }
        public static void Share(string text)
        {
            try
            {
                using (var i = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND")) using (var c = new AndroidJavaClass("android.content.Intent"))
                { i.Call<AndroidJavaObject>("setType", "text/plain").Dispose(); i.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose(); using (var ch = c.CallStatic<AndroidJavaObject>("createChooser", i, "Share")) Activity.Call("startActivity", ch); }
            }
            catch (System.Exception e) { Debug.LogWarning("Share: " + e.Message); }
        }
#else
        static float ListedRate() => 0;
        public static void WantRate(int rate) { }
        public static void KeepEdges(bool on) { }
        public static void Buzz(int ms) { }
        public static void Share(string text) { GUIUtility.systemCopyBuffer = text; Debug.Log("Share: " + text); }
#endif
    }
}
