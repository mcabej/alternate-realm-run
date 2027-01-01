using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Short buzzes: the Android app calls the phone's vibrator, the web build asks the browser (Web.jslib). The iPhone app stays quiet,
    /// since Unity only has a long buzz there that would be wrong here.</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator; static bool tried;

        public static void Buzz(int ms)
        {
            if (!tried)
            {
                tried = true;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity")) vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (Application.isEditor) Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
            }
            if (vibrator == null) return;
            try { using (var effects = new AndroidJavaClass("android.os.VibrationEffect")) using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, -1)) vibrator.Call("vibrate", effect); }
            catch (AndroidJavaException e) { vibrator = null; Debug.LogWarning("No buzzes on this phone: " + e.Message); }
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RealmRunBuzz(int ms);
        public static void Buzz(int ms) => RealmRunBuzz(ms);
#else
        public static void Buzz(int ms) { }
#endif
    }
}
