using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Crisp, restrained haptics for key combat moments. On Android 11+ (LRA phones like Pixel), uses hardware Composition primitives
    /// (click, thud, quick-fall, low-tick) instead of muddy notification-style buzzes. Falls back to predefined effects / short pulses on
    /// older Android and tight web patterns in Web.jslib. The iPhone app stays quiet until native Core Haptics is added.
    /// </summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const int UsageTouch = 18, UsageMedia = 19, UsageHardware = 50; // android.os.VibrationAttributes (API 33+)
        const int EffectClick = 0, EffectDoubleClick = 1, EffectHeavyClick = 5; // android.os.VibrationEffect (API 29+)
        const int PrimClick = 1, PrimThud = 2, PrimQuickFall = 6, PrimLowTick = 8; // VibrationEffect.Composition (API 30+)

        static AndroidJavaObject vibrator, attrs;
        static AndroidJavaObject[] cached;
        static bool tried, hasAmplitude;
        static int sdk;
        static string trouble = "", last = "none yet", route = "", mode = "";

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

        static AndroidJavaObject Compose(params (int id, float scale, int delay)[] steps)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var comp = ve.CallStatic<AndroidJavaObject>("startComposition"))
            {
                foreach (var (id, scale, delay) in steps)
                    using (comp.Call<AndroidJavaObject>("addPrimitive", id, scale, delay)) { }
                return comp.Call<AndroidJavaObject>("compose");
            }
        }

        static AndroidJavaObject Predefined(int effectId)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
                return ve.CallStatic<AndroidJavaObject>("createPredefined", effectId);
        }

        static AndroidJavaObject OneShot(long ms, int amp)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
                return ve.CallStatic<AndroidJavaObject>("createOneShot", ms, hasAmplitude ? amp : -1);
        }

        static AndroidJavaObject Wave(long[] timings, int[] amps)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
                return hasAmplitude
                    ? ve.CallStatic<AndroidJavaObject>("createWaveform", timings, amps, -1)
                    : ve.CallStatic<AndroidJavaObject>("createWaveform", timings, -1);
        }

        static void BuildEffects()
        {
            cached = new AndroidJavaObject[6];
            if (sdk < 26) { mode = "legacy"; return; }

            bool pClick = false, pThud = false, pFall = false, pLow = false;
            if (sdk >= 30)
            {
                try
                {
                    var sup = vibrator.Call<bool[]>("arePrimitivesSupported", new object[] { new[] { PrimClick, PrimThud, PrimQuickFall, PrimLowTick } });
                    if (sup != null && sup.Length >= 4) { pClick = sup[0]; pThud = sup[1]; pFall = sup[2]; pLow = sup[3]; }
                }
                catch { }
            }

            if (pClick && pThud)
            {
                mode = "LRA primitives";
                cached[(int)Feel.Parry] = Compose((PrimClick, 0.85f, 0));
                cached[(int)Feel.PerfectParry] = Compose((PrimClick, 1.0f, 0), (PrimThud, 0.85f, 32));
                cached[(int)Feel.Clash] = Compose((PrimThud, 0.85f, 0), (PrimClick, 0.75f, 22));
                cached[(int)Feel.Break] = pLow
                    ? Compose((PrimClick, 1.0f, 0), (PrimThud, 1.0f, 24), (PrimLowTick, 0.6f, 42))
                    : Compose((PrimClick, 1.0f, 0), (PrimThud, 1.0f, 24));
                cached[(int)Feel.Hurt] = pFall
                    ? Compose((PrimThud, 1.0f, 0), (PrimQuickFall, 0.9f, 30))
                    : Compose((PrimThud, 1.0f, 0), (PrimThud, 0.7f, 40));
                cached[(int)Feel.Boss] = Compose((PrimThud, 0.9f, 0), (PrimThud, 1.0f, 55));
                return;
            }

            if (sdk >= 29)
            {
                mode = "predefined";
                cached[(int)Feel.Parry] = Predefined(EffectClick);
                cached[(int)Feel.PerfectParry] = Predefined(EffectDoubleClick);
                cached[(int)Feel.Clash] = Predefined(EffectHeavyClick);
                cached[(int)Feel.Break] = Predefined(EffectDoubleClick);
                cached[(int)Feel.Hurt] = Wave(new long[] { 0, 28, 28, 42 }, new[] { 0, 210, 0, 255 });
                cached[(int)Feel.Boss] = Wave(new long[] { 0, 30, 50, 48 }, new[] { 0, 210, 0, 255 });
                return;
            }

            mode = "oneshot";
            cached[(int)Feel.Parry] = OneShot(16, 190);
            cached[(int)Feel.PerfectParry] = Wave(new long[] { 0, 16, 35, 28 }, new[] { 0, 210, 0, 255 });
            cached[(int)Feel.Clash] = OneShot(24, 220);
            cached[(int)Feel.Break] = Wave(new long[] { 0, 18, 28, 38 }, new[] { 0, 220, 0, 255 });
            cached[(int)Feel.Hurt] = Wave(new long[] { 0, 32, 28, 45 }, new[] { 0, 220, 0, 255 });
            cached[(int)Feel.Boss] = Wave(new long[] { 0, 30, 50, 50 }, new[] { 0, 220, 0, 255 });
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
                        int touch = Setting(activity, "haptic_feedback_intensity");
                        int media = Setting(activity, "media_vibration_intensity");
                        int usage = touch != 0 ? UsageTouch : media != 0 ? UsageMedia : UsageHardware;
                        route = usage == UsageTouch ? "touch" : usage == UsageMedia ? "media" : "hardware";
                        using (var va = new AndroidJavaClass("android.os.VibrationAttributes"))
                            attrs = va.CallStatic<AndroidJavaObject>("createForUsage", usage);
                    }
                    else if (sdk >= 26)
                    {
                        route = "audio-game";
                        using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder"))
                        using (b.Call<AndroidJavaObject>("setUsage", 14))
                            attrs = b.Call<AndroidJavaObject>("build");
                    }
                    BuildEffects();
                }
            }
            catch (Exception e) { vibrator = null; trouble = e.Message; }
            if (Application.isEditor) Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
        }

        public static void Play(Feel feel)
        {
            if (!tried) Find(); if (vibrator == null) return;
            try
            {
                if (sdk < 26) { vibrator.Call("vibrate", feel == Feel.Parry ? 16L : 30L); last = feel.ToString(); return; }
                var effect = cached[(int)feel]; if (effect == null) return;
                if (attrs != null)
                {
                    try { vibrator.Call("vibrate", effect, attrs); last = feel.ToString(); return; }
                    catch { attrs = null; route = "plain"; }
                }
                vibrator.Call("vibrate", effect);
                last = feel.ToString();
            }
            catch (Exception e) { trouble = e.Message; last = "failed: " + e.Message; Debug.LogWarning("No buzzes on this phone: " + e.Message); }
        }

        /// <summary>What stands in the way of a buzz, for the dev menu.</summary>
        public static string Status()
        {
            if (!tried) Find(); if (vibrator == null) return "Android app. No haptics: " + trouble;
            string s = $"Android API {sdk}, {mode} ({route}). Last: {last}";
            try
            {
                using (var activity = Activity())
                {
                    if (activity == null) return s;
                    using (var power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
                        if (power.Call<bool>("isPowerSaveMode")) s += ". Battery Saver is ON";
                    using (var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
                    {
                        int ring = audio.Call<int>("getRingerMode");
                        s += ring == 0 ? ". Silent" : ring == 1 ? ". Vibrate" : ". Ring";
                    }
                    if (Setting(activity, "vibrate_on") == 0) s += ". Master Vibration is OFF";
                    if (Setting(activity, "haptic_feedback_intensity") == 0) s += ". Touch feedback is OFF";
                    if (Setting(activity, "media_vibration_intensity") == 0) s += ". Media vibration is OFF";
                }
            }
            catch (Exception e) { s += ". " + e.Message; }
            return s;
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RealmRunFeel(int feel);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string RealmRunBuzzStatus();
        public static void Play(Feel feel) => RealmRunFeel((int)feel);
        public static string Status() => RealmRunBuzzStatus();
#else
        public static void Play(Feel feel) { }
        public static string Status() => "No haptics here: only on a phone";
#endif
    }
}
