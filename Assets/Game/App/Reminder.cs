using System;
using UnityEngine;

namespace BallGame
{
    /// <summary>The daily reward message on the phone. The Android half is in Phone/DailyReminder.java.</summary>
    public static class Reminder
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Permit = "android.permission.POST_NOTIFICATIONS";
        public static bool Possible => true;
        static bool NeedsPermit { get { using (var v = new AndroidJavaClass("android.os.Build$VERSION")) return v.GetStatic<int>("SDK_INT") >= 33; } }
        /// <summary>Shows the phone's own question where there is one. Calls done(false) if the player says no.</summary>
        public static void Ask(Action<bool> done)
        {
            if (!NeedsPermit || UnityEngine.Android.Permission.HasUserAuthorizedPermission(Permit)) { done(true); return; }
            // The answer may come on another thread, and saving works only on the main one.
            var main = System.Threading.SynchronizationContext.Current; void Say(bool yes) { if (main != null) main.Post(_ => done(yes), null); else done(yes); }
            var c = new UnityEngine.Android.PermissionCallbacks(); c.PermissionGranted += _ => Say(true); c.PermissionDenied += _ => Say(false); UnityEngine.Android.Permission.RequestUserPermission(Permit, c);
        }
        public static void Plan(DateTime at, string title, string text) => Call(c => c.CallStatic("plan", UnityEngine.Android.AndroidApplication.currentActivity, new DateTimeOffset(at).ToUnixTimeMilliseconds(), title, text, "Daily reward"));
        public static void Cancel() => Call(c => c.CallStatic("cancel", UnityEngine.Android.AndroidApplication.currentActivity));
        static void Call(Action<AndroidJavaClass> use) { try { using (var c = new AndroidJavaClass("com.kulmis.safariroll.DailyReminder")) use(c); } catch (Exception e) { Debug.LogWarning("Reminder: " + e.Message); } }
#else
        public static bool Possible => Application.isEditor;
        public static void Ask(Action<bool> done) => done(true);
        public static void Plan(DateTime at, string title, string text) => Debug.Log("[Reminder] " + at.ToString("s") + " " + text);
        public static void Cancel() { }
#endif
    }
}
