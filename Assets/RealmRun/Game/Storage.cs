using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Where the save lives on this device. Only the session's save goes in here, always as a whole.</summary>
    public static class Storage
    {
#if UNITY_EDITOR || REALMRUN_STAGING
        const string Key = "realm-run-dev-2",
            OldKey = "realm-run-dev",
            DamagedKey = "realm-run-dev-damaged"; // whoever tests can cheat, so it is kept apart from real progress
#else
        const string Key = "realm-run-2",
            OldKey = "realm-run-1",
            DamagedKey = "realm-run-damaged";
#endif

        /// <summary>The save, or one from before it kept names, or a new one. The old one is left where it was, in case something goes wrong.</summary>
        public static SaveData Load()
        {
            string text = PlayerPrefs.GetString(Key, "");
            if (text != "" && Read(text, out SaveData save))
                return save;
            string old = PlayerPrefs.GetString(OldKey, "");
            return old != "" && Read(old, out OldSave before) ? before.Bring() : new SaveData();
        }

        static bool Read<T>(string text, out T save)
            where T : class
        {
            try
            {
                save = JsonUtility.FromJson<T>(text);
                return save != null;
            }
            catch (ArgumentException)
            {
                PlayerPrefs.SetString(DamagedKey, text);
                save = null;
                return false;
            } // the next one written would go over it, so put it aside
        }

        public static void Keep(SaveData save) => PlayerPrefs.SetString(Key, JsonUtility.ToJson(save)); // reaches the disk at the next page change or pause
    }
}
