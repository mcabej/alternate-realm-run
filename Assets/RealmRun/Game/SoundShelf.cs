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
            Hold(Ears.Menu);
        }

        /// <summary>Gets the sounds of a realm ready, and lets go of those of the one before.</summary>
        public void Enter(Realm into)
        {
            if (into == realm)
                return;
            realm = into;
            var sound = realm.Sound;
            var cues = new HashSet<Cue>(Cues.All) { sound.Step };
            cues.UnionWith(sound.Own);
            foreach (var old in new List<Cue>(takes.Keys))
                if (!cues.Contains(old))
                {
                    leaving.AddRange(takes[old]);
                    takes.Remove(old);
                }
            foreach (string old in new List<string>(airs.Keys))
                if (old != sound.Around && old != Ears.Menu)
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
                if (clip != null && heard(clip))
                    continue;
                if (clip != null)
                    clip.UnloadAudioData();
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

        AudioClip Fetch(string file)
        {
            var clip = Resources.Load<AudioClip>("Sounds/" + file);
            if (clip == null)
            {
                Debug.LogWarning("No sound called " + file);
                return null;
            }
            leaving.Remove(clip);
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
            return clip;
        }
    }
}
