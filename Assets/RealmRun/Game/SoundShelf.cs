using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// The sound files that are loaded: the shared ones always, and those of one realm at a time. A browser keeps a loaded sound unpacked,
    /// so a few realms at once would fill its memory.
    /// </summary>
    sealed class SoundShelf
    {
        readonly Dictionary<Cue, AudioClip[]> takes = new Dictionary<Cue, AudioClip[]>();
        readonly Dictionary<string, AudioClip> airs = new Dictionary<string, AudioClip>();
        readonly List<AudioClip> leaving = new List<AudioClip>();
        Realm realm;

        public SoundShelf()
        {
            Hold(Cues.All);
            Hold(Surroundings.Menu);
        }

        /// <summary>Gets the sounds of a realm ready, and lets go of those of the one before.</summary>
        public void Enter(Realm into)
        {
            if (into == realm)
                return;
            realm = into;
            var sound = realm.Sound;
            var cues = new HashSet<Cue>(Cues.All);
            cues.UnionWith(realm.AllCues);
            foreach (var old in new List<Cue>(takes.Keys))
                if (!cues.Contains(old))
                {
                    leaving.AddRange(takes[old]);
                    takes.Remove(old);
                }
            foreach (string old in new List<string>(airs.Keys))
                if (old != sound.Around && old != Surroundings.Menu)
                {
                    leaving.Add(airs[old]);
                    airs.Remove(old);
                }
            Hold(cues);
            Hold(sound.Around);
        }

        /// <summary>Unloads what the last realm left behind, as soon as it has died away.</summary>
        public void Tidy(Predicate<AudioClip> heard)
        {
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var clip = leaving[i];
                if (clip != null && !Held(clip))
                {
                    if (heard(clip))
                        continue;
                    clip.UnloadAudioData();
                }
                leaving.RemoveAt(i);
            }
        }

        public AudioClip Take(Cue cue, int take)
        {
            if (!takes.ContainsKey(cue))
                Hold(new[] { cue });
            return takes[cue][take];
        }

        /// <summary>What goes on all round him.</summary>
        public AudioClip Air(string file) => Hold(file);

        void Hold(IEnumerable<Cue> cues)
        {
            foreach (var cue in cues)
            {
                if (takes.ContainsKey(cue))
                    continue;
                var all = takes[cue] = new AudioClip[cue.Takes];
                for (int i = 0; i < all.Length; i++)
                    all[i] = Fetch(cue.File(i));
            }
        }

        AudioClip Hold(string air)
        {
            if (!airs.TryGetValue(air, out var clip))
                airs[air] = clip = Fetch(air);
            return clip;
        }

        // Two cues may play the same file, and a realm may have been entered again
        bool Held(AudioClip clip)
        {
            if (airs.ContainsValue(clip))
                return true;
            foreach (var all in takes.Values)
                if (Array.IndexOf(all, clip) >= 0)
                    return true;
            return false;
        }

        AudioClip Fetch(string file)
        {
            var clip = Resources.Load<AudioClip>("Sounds/" + file);
            if (clip == null)
            {
                Debug.LogWarning("No sound called " + file);
                return null;
            }
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
            return clip;
        }
    }
}
