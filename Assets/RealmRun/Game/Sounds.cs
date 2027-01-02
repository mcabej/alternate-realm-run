using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Plays what Hearing asks for. All the deciding is in Core/Sound, this only keeps the files and the voices.</summary>
    sealed class Sounds
    {
        const int Voices = 28;

        sealed class Voice
        {
            public AudioSource Source;
            public Bus Bus;
            public float Volume,
                Fade = 1;
            public double Ends;
            public bool Hushed;
        }

        readonly Session session;
        readonly Hearing hearing;
        readonly Transform home;
        readonly Voice[] voices = new Voice[Voices];
        readonly SoundShelf shelf = new SoundShelf();
        readonly AudioSource[] loops = new AudioSource[Enum.GetValues(typeof(Loop)).Length];
        readonly Dictionary<Song, AudioSource[,]> songs = new Dictionary<Song, AudioSource[,]>();
        readonly Func<Song, bool> ready;
        readonly Predicate<AudioClip> heard;
        string around;
        readonly HashSet<Song> wanted = new HashSet<Song>();
        readonly List<Song> gone = new List<Song>();

        public Sounds(Session session, Transform parent)
        {
            this.session = session;
            hearing = new Hearing(session, Environment.TickCount);
            ready = Ready;
            heard = Heard;
            home = new GameObject("Sounds", typeof(AudioListener)).transform;
            home.SetParent(parent, false);
            for (int i = 0; i < Voices; i++)
                voices[i] = new Voice { Source = Source("Voice") };
            for (int l = 0; l < loops.Length; l++)
            {
                var s = loops[l] = Source("Loop");
                if ((Loop)l != Loop.Around)
                    s.clip = Load("Sounds/loop_" + ((Loop)l).ToString().ToLowerInvariant());
                s.loop = true;
                s.volume = 0;
            }
            Surround();
        }

        void Surround()
        {
            if (hearing.Surroundings.Around == around)
                return;
            around = hearing.Surroundings.Around;
            var s = loops[(int)Loop.Around];
            s.Stop();
            s.clip = shelf.Air(around);
        }

        bool Heard(AudioClip clip)
        {
            foreach (var v in voices)
                if (v.Source.clip == clip)
                    return true;
            foreach (var l in loops)
                if (l.clip == clip)
                    return true;
            return false;
        }

        static AudioClip Load(string path)
        {
            var c = Resources.Load<AudioClip>(path);
            if (c == null)
                Debug.LogWarning("No sound called " + path);
            return c;
        }

        AudioSource Source(string name)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(home, false);
            s.playOnAwake = false;
            s.spatialBlend = 0;
            s.dopplerLevel = 0;
            return s;
        }

        public void Tapped() => hearing.Tapped();

        // A browser holds all sound back until the first touch, and Unity then skips whatever was started before ahead by the time since the page opened: after a minute, past the end of the music. So start nothing until then
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int RealmRunAudible();

        /// <summary>Whether the browser lets sound out yet. Until then the switches look off, since nothing can be heard.</summary>
        public static bool Audible() => RealmRunAudible() != 0;
#else
        public static bool Audible() => true;
#endif

        /// <summary>Once a frame, after the session. Going: 0 to 1 while he runs into the gate.</summary>
        public void Frame(double dt, double going)
        {
            double now = AudioSettings.dspTime;
            if (session.Run != null)
                shelf.Enter(session.Run.Realm);
            shelf.Tidy(heard);
            if (!Audible())
            {
                hearing.Ears.Plays.Clear();
                Music();
                return;
            }
            hearing.Frame(dt, going, now, ready);
            if (hearing.Ears.Hush)
            {
                foreach (var v in voices)
                    if (v.Bus == Bus.Threats)
                        v.Hushed = true;
                hearing.Ears.Hush = false;
            }
            foreach (var p in hearing.Ears.Plays)
                Play(p, now);
            hearing.Ears.Plays.Clear();
            foreach (var v in voices)
                if (v.Source.clip != null)
                {
                    if (now > v.Ends)
                    {
                        v.Source.Stop();
                        v.Source.clip = null;
                        continue;
                    }
                    if (v.Hushed && (v.Fade -= (float)dt / 0.06f) <= 0)
                    {
                        v.Source.Stop();
                        v.Source.clip = null;
                        continue;
                    }
                    v.Source.volume = v.Volume * v.Fade * (float)hearing.Levels.Buses[(int)v.Bus];
                }
            Surround();
            for (int l = 0; l < loops.Length; l++)
            {
                var s = loops[l];
                float to = (float)hearing.Levels.Loops[l];
                if (s.clip == null)
                    continue;
                s.volume = to;
                if (to > 0.003f && !s.isPlaying && s.clip.loadState == AudioDataLoadState.Loaded)
                    s.Play();
                else if (to <= 0.003f && s.isPlaying)
                    s.Pause();
                s.panStereo = (float)hearing.Surroundings.Pan((Loop)l);
            }
            Music();
        }

        void Play(Ears.Play p, double now)
        {
            var clip = shelf.Take(p.Cue, p.Take);
            if (clip == null || p.Skip >= clip.length - 0.02)
                return;
            Voice best = null;
            // all busy: the one nearest its end makes room
            foreach (var v in voices)
            {
                if (v.Source.clip == null)
                {
                    best = v;
                    break;
                }
                if (best == null || v.Ends < best.Ends)
                    best = v;
            }
            var s = best.Source;
            s.Stop();
            s.clip = clip;
            best.Bus = p.Cue.Bus;
            best.Volume = (float)p.Volume;
            best.Fade = 1;
            best.Hushed = false;
            best.Ends = now + p.Delay + (clip.length - p.Skip) / p.Pitch + 0.1;
            s.pitch = (float)p.Pitch;
            s.panStereo = (float)p.Pan;
            s.volume = best.Volume * (float)hearing.Levels.Buses[(int)best.Bus];
            s.time = (float)p.Skip;
            if (p.Delay > 0.002)
                s.PlayScheduled(now + p.Delay);
            else
                s.Play();
        }

        // ---------- Music ----------
        bool Ready(Song s)
        {
            if (!songs.TryGetValue(s, out var set))
                return false;
            for (int p = 0; p < set.GetLength(0); p++)
                if (set[p, 0].clip == null || set[p, 0].clip.loadState != AudioDataLoadState.Loaded)
                    return false;
            return true;
        }

        // Only what is playing or comes next is kept loaded: in a browser a minute of music takes 20 MB
        void Music()
        {
            wanted.Clear();
            hearing.Conductor.Coming(wanted);
            foreach (var song in wanted)
                if (!songs.ContainsKey(song))
                    songs[song] = Take(song);
            gone.Clear();
            foreach (var song in songs.Keys)
                if (!wanted.Contains(song) && !hearing.Conductor.Band.IsOn(song))
                    gone.Add(song);
            foreach (var song in gone)
            {
                Drop(songs[song]);
                songs.Remove(song);
            }
            foreach (var s in hearing.Conductor.Band.Starts)
                if (songs.TryGetValue(s.Song, out var set))
                {
                    var a = set[s.Part, s.Copy];
                    a.Stop();
                    a.time = (float)s.From;
                    a.volume = Level(s.Song, s.Part);
                    a.PlayScheduled(s.At);
                }
            hearing.Conductor.Band.Starts.Clear();
            foreach (var pair in songs)
                for (int p = 0; p < pair.Value.GetLength(0); p++)
                for (int c = 0; c < 2; c++)
                {
                    var a = pair.Value[p, c];
                    a.volume = Level(pair.Key, p);
                    if (!hearing.Conductor.Band.IsOn(pair.Key) && a.isPlaying)
                        a.Stop();
                }
        }

        // Every part twice, so that one copy can start under the end of the other
        AudioSource[,] Take(Song song)
        {
            var set = new AudioSource[song.Parts.Count, 2];
            for (int p = 0; p < song.Parts.Count; p++)
            {
                var clip = Load("Music/" + song.Parts[p]);
                if (clip != null)
                    clip.LoadAudioData();
                for (int c = 0; c < 2; c++)
                {
                    var s = set[p, c] = Source(song.Parts[p]);
                    s.clip = clip;
                    s.volume = 0;
                    s.priority = 0;
                }
            }
            return set;
        }

        static void Drop(AudioSource[,] set)
        {
            for (int p = 0; p < set.GetLength(0); p++)
            {
                var clip = set[p, 0].clip;
                for (int c = 0; c < 2; c++)
                {
                    set[p, c].Stop();
                    set[p, c].clip = null;
                    UnityEngine.Object.Destroy(set[p, c].gameObject);
                }
                if (clip != null)
                    clip.UnloadAudioData();
            }
        }

        float Level(Song s, int part) => (float)(hearing.Conductor.Band.Level(s, part) * hearing.Levels.Music);
    }
}
