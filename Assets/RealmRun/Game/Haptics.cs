using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Short buzzes: the Android app calls the phone's vibrator, the web build asks the browser (Web.jslib). The iPhone app stays quiet,
    /// since Unity only has a long buzz there that would be wrong here.</summary>
    public static class Haptics
    {
        /// <summary>The shortest buzz sent. A phone's motor barely moves in less, so 8 and 12 ms buzzes were not felt at all.</summary>
        public const int Least = 20;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator, asGame; static bool tried; static int sdk; static string trouble = "";

        static void Find()
        {
            tried = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity")) vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator != null && !vibrator.Call<bool>("hasVibrator")) { vibrator = null; trouble = "this phone has no vibrator"; }
                // Marked as a game's, so the phone treats it the way it treats a game's sound, and not as an unknown one it may drop
                using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder")) using (b.Call<AndroidJavaObject>("setUsage", 14)) asGame = b.Call<AndroidJavaObject>("build"); // 14: USAGE_GAME
            }
            catch (Exception e) { vibrator = null; trouble = e.Message; }
            if (Application.isEditor) Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
        }

        public static void Buzz(int ms)
        {
            if (!tried) Find(); if (vibrator == null) return; ms = Math.Max(ms, Least);
            try
            {
                if (sdk < 26) { vibrator.Call("vibrate", (long)ms); return; }
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect")) using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, 255)) // full strength: short buzzes are faint enough
                    if (asGame != null) vibrator.Call("vibrate", effect, asGame); else vibrator.Call("vibrate", effect);
            }
            catch (Exception e) { vibrator = null; trouble = e.Message; Debug.LogWarning("No buzzes on this phone: " + e.Message); }
        }

        /// <summary>What stands in the way of a buzz, for the dev menu.</summary>
        public static string Status()
        {
            if (!tried) Find(); if (vibrator == null) return "Android app. No buzzes: " + trouble;
            string s = "Android app, API " + sdk + ". Vibrator found";
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    using (var power = activity.Call<AndroidJavaObject>("getSystemService", "power")) if (power.Call<bool>("isPowerSaveMode")) s += ". Battery Saver is on, and it stops every buzz";
                    using (var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio")) { int ring = audio.Call<int>("getRingerMode"); s += ring == 0 ? ". Phone on Silent" : ring == 1 ? ". Phone on Vibrate" : ". Phone on Ring"; }
                }
            }
            catch (Exception e) { s += ". " + e.Message; }
            return s;
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RealmRunBuzz(int ms);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string RealmRunBuzzStatus();
        public static void Buzz(int ms) => RealmRunBuzz(Math.Max(ms, Least));
        public static string Status() => RealmRunBuzzStatus();
#else
        public static void Buzz(int ms) { }
        public static string Status() => "No buzzes here: only on a phone";
#endif
    }
}
