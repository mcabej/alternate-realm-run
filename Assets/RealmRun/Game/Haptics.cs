using UnityEngine;

namespace RealmRun
{
    /// <summary>Short buzzes on Android. Unity has no short buzz on iPhone, only a long one that would be wrong here, so it stays quiet there for now.</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static bool tried;

        public static void Buzz(int ms)
        {
            if (!tried)
            {
                tried = true;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (Application.isEditor)
                    Handheld.Vibrate(); // never runs, but it makes Unity ask for the vibrate permission
            }
            if (vibrator == null)
                return;
            try
            {
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, -1))
                    vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                vibrator = null;
                Debug.LogWarning("No buzzes on this phone: " + e.Message);
            }
        }
#else
        public static void Buzz(int ms) { }
#endif
    }
}
