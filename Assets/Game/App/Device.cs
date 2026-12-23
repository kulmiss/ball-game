using UnityEngine;

namespace BallGame
{
    /// <summary>Phone features: short vibrations and sharing.</summary>
    public static class Device
    {
        /// <summary>How many pictures a second the screen can show.</summary>
#if UNITY_2022_2_OR_NEWER
        public static float ScreenRate => (float)Screen.currentResolution.refreshRateRatio.value;
#else
        public static float ScreenRate => Screen.currentResolution.refreshRate;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib; static int _sdk;
        static AndroidJavaObject Activity => UnityEngine.Android.AndroidApplication.currentActivity;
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
        public static void Buzz(int ms) { }
        public static void Share(string text) { GUIUtility.systemCopyBuffer = text; Debug.Log("Share: " + text); }
#endif
    }
}
