using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Short buzzes: the Android app calls the phone's vibrator, the web build asks the browser (Web.jslib). The iPhone app stays quiet,
    /// since Unity only has a long buzz there that would be wrong here.</summary>
    public static class Haptics
    {
        /// <summary>The shortest buzz sent. A phone's motor barely moves in less, so tiny buzzes were not felt at all.</summary>
        public const int Least = 25;

#if UNITY_ANDROID && !UNITY_EDITOR
        const int UsageTouch = 18, UsageMedia = 19, UsageHardware = 50; // android.os.VibrationAttributes constants (API 33+)
        static AndroidJavaObject vibrator, asGame; static bool tried, hasAmplitude; static int sdk; static string trouble = "", last = "none yet", route = "";

        static AndroidJavaObject Activity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity") ?? player.GetStatic<AndroidJavaObject>("currentContext");
        }

        static int Setting(AndroidJavaObject activity, string key)
        {
            try
            {
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var settings = new AndroidJavaClass("android.provider.Settings$System"))
                    return settings.CallStatic<int>("getInt", resolver, key, -1);
            }
            catch { return -1; }
        }

        static void Find()
        {
            tried = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                using (var activity = Activity())
                {
                    if (activity == null) { trouble = "no Android activity"; return; }
                    if (sdk >= 31)
                    {
                        using (var mgr = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                            if (mgr != null) vibrator = mgr.Call<AndroidJavaObject>("getDefaultVibrator");
                    }
                    if (vibrator == null) vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null) { trouble = "no vibrator service"; return; }
                    if (!vibrator.Call<bool>("hasVibrator")) { vibrator = null; trouble = "this phone has no vibrator"; return; }
                    if (sdk >= 26) hasAmplitude = vibrator.Call<bool>("hasAmplitudeControl");

                    if (sdk >= 33)
                    {
                        // Android 13+ separates Touch feedback (USAGE_TOUCH) from Media vibration (USAGE_MEDIA).
                        // Prefer Touch feedback when enabled (on by default on Pixel, works even in Silent mode), else Media, else Hardware.
                        int touch = Setting(activity, "haptic_feedback_intensity");
                        int media = Setting(activity, "media_vibration_intensity");
                        int usage = touch != 0 ? UsageTouch : media != 0 ? UsageMedia : UsageHardware;
                        route = usage == UsageTouch ? "touch" : usage == UsageMedia ? "media" : "hardware";
                        using (var attrs = new AndroidJavaClass("android.os.VibrationAttributes"))
                            asGame = attrs.CallStatic<AndroidJavaObject>("createForUsage", usage);
                    }
                    else if (sdk >= 26)
                    {
                        route = "audio-game";
                        using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder"))
                        using (b.Call<AndroidJavaObject>("setUsage", 14)) // AudioAttributes.USAGE_GAME
                            asGame = b.Call<AndroidJavaObject>("build");
                    }
                }
            }
            catch (Exception e) { vibrator = null; trouble = e.Message; }
            if (Application.isEditor) Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
        }

        static void Play(AndroidJavaObject effect, string label)
        {
            if (asGame != null)
            {
                try { vibrator.Call("vibrate", effect, asGame); last = "sent " + label; return; }
                catch { asGame = null; route = "plain"; }
            }
            vibrator.Call("vibrate", effect);
            last = "sent " + label;
        }

        public static void Buzz(int ms)
        {
            if (!tried) Find(); if (vibrator == null) return; ms = Math.Max(ms, Least);
            try
            {
                if (sdk < 26) { vibrator.Call("vibrate", (long)ms); last = "sent " + ms + "ms"; return; }
                int amp = hasAmplitude ? 255 : -1;
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amp))
                    Play(effect, ms + "ms");
            }
            catch (Exception e) { trouble = e.Message; last = "failed: " + e.Message; Debug.LogWarning("No buzzes on this phone: " + e.Message); }
        }

        public static void Buzz(int first, int gap, int second)
        {
            if (!tried) Find(); if (vibrator == null) return;
            first = Math.Max(first, Least); second = Math.Max(second, Least); gap = Math.Max(gap, 15);
            try
            {
                long[] timings = { 0, first, gap, second };
                if (sdk < 26) { vibrator.Call("vibrate", timings, -1); last = $"sent {first}+{second}ms"; return; }
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = hasAmplitude
                    ? effects.CallStatic<AndroidJavaObject>("createWaveform", timings, new[] { 0, 255, 0, 255 }, -1)
                    : effects.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                    Play(effect, $"{first}+{second}ms");
            }
            catch (Exception e) { trouble = e.Message; last = "failed: " + e.Message; Debug.LogWarning("No buzzes on this phone: " + e.Message); }
        }

        /// <summary>What stands in the way of a buzz, for the dev menu.</summary>
        public static string Status()
        {
            if (!tried) Find(); if (vibrator == null) return "Android app. No buzzes: " + trouble;
            string s = $"Android API {sdk}, {route}, amp={(hasAmplitude ? "255" : "def")}. Last: {last}";
            try
            {
                using (var activity = Activity())
                {
                    if (activity == null) return s;
                    using (var power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
                        if (power.Call<bool>("isPowerSaveMode")) s += ". Battery Saver is ON (blocks buzzes)";
                    using (var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
                    {
                        int ring = audio.Call<int>("getRingerMode");
                        s += ring == 0 ? ". Silent" : ring == 1 ? ". Vibrate" : ". Ring";
                    }
                    int master = Setting(activity, "vibrate_on");
                    int touch = Setting(activity, "haptic_feedback_intensity");
                    int media = Setting(activity, "media_vibration_intensity");
                    if (master == 0) s += ". Master Vibration is OFF";
                    if (touch == 0) s += ". Touch feedback is OFF";
                    if (media == 0) s += ". Media vibration is OFF";
                }
            }
            catch (Exception e) { s += ". " + e.Message; }
            return s;
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RealmRunBuzz(int ms);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RealmRunBuzzTwice(int first, int gap, int second);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string RealmRunBuzzStatus();
        public static void Buzz(int ms) => RealmRunBuzz(Math.Max(ms, Least));
        public static void Buzz(int first, int gap, int second) => RealmRunBuzzTwice(Math.Max(first, Least), Math.Max(gap, 15), Math.Max(second, Least));
        public static string Status() => RealmRunBuzzStatus();
#else
        public static void Buzz(int ms) { }
        public static void Buzz(int first, int gap, int second) { }
        public static string Status() => "No buzzes here: only on a phone";
#endif
    }
}
