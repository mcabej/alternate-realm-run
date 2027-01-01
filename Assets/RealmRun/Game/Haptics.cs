using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Crisp, restrained haptics for key combat moments. On Android 11+/12+ (LRA phones like Pixel), uses hardware Composition primitives
    /// (click, quick-fall, low-tick, thud) instead of muddy notification-style buzzes. Falls back to predefined effects / short pulses on
    /// older Android and tight web patterns in Web.jslib. The iPhone app stays quiet until native Core Haptics is added.
    /// </summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const int UsageMedia = 19; // android.os.VibrationAttributes.USAGE_MEDIA (API 33+; Android's documented usage for games)
        const int EffectClick = 0,
            EffectDoubleClick = 1,
            EffectHeavyClick = 5; // android.os.VibrationEffect (API 29+)
        const int PrimClick = 1,
            PrimThud = 2,
            PrimQuickFall = 6,
            PrimLowTick = 8; // VibrationEffect.Composition (Click/QuickFall API 30+, Thud/LowTick API 31+)

        static AndroidJavaObject vibrator,
            attrs;
        static AndroidJavaObject[] cached;
        static bool tried,
            hasAmplitude;
        static int sdk;
        static string trouble = "",
            last = "none yet",
            route = "",
            mode = "",
            durations = "";

        static AndroidJavaObject Activity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity") ?? player.GetStatic<AndroidJavaObject>("currentContext");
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
            cached = new AndroidJavaObject[Enum.GetValues(typeof(Feel)).Length];
            if (sdk < 26)
            {
                mode = "legacy";
                return;
            }

            if (sdk >= 30)
            {
                try
                {
                    int[] ids = sdk >= 31 ? new[] { PrimClick, PrimQuickFall, PrimLowTick, PrimThud } : new[] { PrimClick, PrimQuickFall };
                    var sup = vibrator.Call<bool[]>("arePrimitivesSupported", new object[] { ids });
                    bool pClick = sup != null && sup.Length > 0 && sup[0];
                    bool pFall = sup != null && sup.Length > 1 && sup[1];
                    bool pLow = sup != null && sup.Length > 2 && sup[2];
                    bool pThud = sup != null && sup.Length > 3 && sup[3];
                    if (pClick)
                    {
                        mode = "LRA primitives";
                        // Every short combat effect opens with Click (~12 ms on Pixel) so impact lands immediately;
                        // delay in addPrimitive is counted after the previous primitive finishes.
                        cached[(int)Feel.Parry] = Compose((PrimClick, 0.85f, 0));
                        cached[(int)Feel.Clash] = pLow
                            ? Compose((PrimClick, 1.0f, 0), (PrimLowTick, 0.8f, 20))
                            : Compose((PrimClick, 1.0f, 0));
                        cached[(int)Feel.PerfectParry] = Compose((PrimClick, 1.0f, 0), (PrimClick, 0.7f, 35));
                        cached[(int)Feel.Break] = pLow
                            ? Compose((PrimClick, 1.0f, 0), (PrimClick, 1.0f, 25), (PrimLowTick, 0.7f, 25))
                            : Compose((PrimClick, 1.0f, 0), (PrimClick, 1.0f, 25));
                        cached[(int)Feel.Hurt] = pFall
                            ? Compose((PrimClick, 1.0f, 0), (PrimQuickFall, 0.9f, 0))
                            : Wave(new long[] { 0, 35, 28, 45 }, new[] { 0, 210, 0, 255 });
                        cached[(int)Feel.Boss] = pThud
                            ? Compose((PrimClick, 0.9f, 0), (PrimThud, 1.0f, 25))
                            : Wave(new long[] { 0, 30, 50, 50 }, new[] { 0, 210, 0, 255 });
#if UNITY_EDITOR || REALMRUN_STAGING
                        if (sdk >= 31)
                        {
                            try
                            {
                                var d = vibrator.Call<int[]>("getPrimitiveDurations", new object[] { ids });
                                if (d != null && d.Length >= 4) durations = $" [click={d[0]} fall={d[1]} low={d[2]} thud={d[3]}ms]";
                            }
                            catch { }
                        }
#endif
                        return;
                    }
                }
                catch { } // fall through to predefined / one-shot
            }

            if (sdk >= 29)
            {
                mode = "predefined";
                cached[(int)Feel.Parry] = Predefined(EffectClick);
                cached[(int)Feel.Clash] = Predefined(EffectHeavyClick);
                cached[(int)Feel.PerfectParry] = Predefined(EffectDoubleClick);
                cached[(int)Feel.Break] = Wave(new long[] { 0, 20, 28, 40 }, new[] { 0, 220, 0, 255 });
                cached[(int)Feel.Hurt] = Wave(new long[] { 0, 35, 28, 45 }, new[] { 0, 210, 0, 255 });
                cached[(int)Feel.Boss] = Wave(new long[] { 0, 30, 50, 50 }, new[] { 0, 210, 0, 255 });
                return;
            }

            mode = "oneshot";
            cached[(int)Feel.Parry] = OneShot(20, 190);
            cached[(int)Feel.Clash] = OneShot(25, 220);
            cached[(int)Feel.PerfectParry] = Wave(new long[] { 0, 20, 35, 30 }, new[] { 0, 210, 0, 255 });
            cached[(int)Feel.Break] = Wave(new long[] { 0, 20, 28, 40 }, new[] { 0, 220, 0, 255 });
            cached[(int)Feel.Hurt] = Wave(new long[] { 0, 35, 28, 45 }, new[] { 0, 220, 0, 255 });
            cached[(int)Feel.Boss] = Wave(new long[] { 0, 30, 50, 50 }, new[] { 0, 220, 0, 255 });
        }

        static void Find()
        {
            tried = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    sdk = version.GetStatic<int>("SDK_INT");
                using (var activity = Activity())
                {
                    if (activity == null)
                    {
                        trouble = "no Android activity";
                        return;
                    }
                    if (sdk >= 31)
                    {
                        using (var mgr = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                            if (mgr != null)
                                vibrator = mgr.Call<AndroidJavaObject>("getDefaultVibrator");
                    }
                    if (vibrator == null)
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null)
                    {
                        trouble = "no vibrator service";
                        return;
                    }
                    if (!vibrator.Call<bool>("hasVibrator"))
                    {
                        vibrator = null;
                        trouble = "this phone has no vibrator";
                        return;
                    }
                    if (sdk >= 26)
                        hasAmplitude = vibrator.Call<bool>("hasAmplitudeControl");

                    if (sdk >= 33)
                    {
                        route = "media";
                        using (var va = new AndroidJavaClass("android.os.VibrationAttributes"))
                            attrs = va.CallStatic<AndroidJavaObject>("createForUsage", UsageMedia);
                    }
                    else if (sdk >= 26)
                    {
                        route = "audio-game";
                        using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder"))
                        using (b.Call<AndroidJavaObject>("setUsage", 14)) // AudioAttributes.USAGE_GAME
                            attrs = b.Call<AndroidJavaObject>("build");
                    }
                    BuildEffects();
                }
            }
            catch (Exception e)
            {
                vibrator = null;
                trouble = e.Message;
            }
            if (Application.isEditor)
                Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
        }

        /// <summary>Warms up the Android vibrator and pre-builds effects at startup so the first parry pays no JNI cost.</summary>
        public static void Warm()
        {
            if (!tried)
                Find();
        }

        public static void Play(Feel feel)
        {
            if (!tried)
                Find();
            if (vibrator == null)
                return;
            try
            {
                if (sdk < 26)
                {
                    vibrator.Call("vibrate", feel == Feel.Parry ? 20L : 30L);
                    last = feel.ToString();
                    return;
                }
                var effect = cached[(int)feel];
                if (effect == null)
                    return;
                if (attrs != null)
                {
                    try
                    {
                        vibrator.Call("vibrate", effect, attrs);
                        last = feel.ToString();
                        return;
                    }
                    catch
                    {
                        attrs = null;
                        route = "plain";
                    }
                }
                vibrator.Call("vibrate", effect);
                last = feel.ToString();
            }
            catch (Exception e)
            {
                vibrator = null;
                trouble = e.Message;
                last = "failed: " + e.Message;
                Debug.LogWarning("No haptics on this phone: " + e.Message);
            }
        }

#if UNITY_EDITOR || REALMRUN_STAGING
        /// <summary>What stands in the way of a buzz, for the dev menu.</summary>
        public static string Status()
        {
            if (!tried) Find(); if (vibrator == null) return "Android app. No haptics: " + trouble;
            string s = $"Android API {sdk}, {mode} ({route}){durations}. Last: {last}";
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
                }
            }
            catch (Exception e) { s += ". " + e.Message; }
            return s;
        }
#endif
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void RealmRunFeel(int feel);

        public static void Warm() { }

        public static void Play(Feel feel) => RealmRunFeel((int)feel);
#if UNITY_EDITOR || REALMRUN_STAGING
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string RealmRunBuzzStatus();
        public static string Status() => RealmRunBuzzStatus();
#endif
#else
        public static void Warm() { }

        public static void Play(Feel feel) { }

#if UNITY_EDITOR || REALMRUN_STAGING
        public static string Status() => "No haptics here: only on a phone";
#endif
#endif
    }
}
