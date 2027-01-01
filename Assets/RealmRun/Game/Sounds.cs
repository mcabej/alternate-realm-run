using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Plays what Ears asks for. All the deciding is in Core/Sound, this only keeps the files and the voices.</summary>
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
        readonly Ears ears;
        readonly Transform home;
        readonly Voice[] voices = new Voice[Voices];
        readonly Dictionary<Cue, AudioClip[]> takes = new Dictionary<Cue, AudioClip[]>();
        readonly AudioSource[] loops = new AudioSource[5];
        readonly Dictionary<Song, AudioSource[,]> songs = new Dictionary<Song, AudioSource[,]>();
        readonly Func<Song, bool> ready;
        Realm realm; // the one whose sounds are ready
        string around;
        static readonly Song[] allSongs = (Song[])Enum.GetValues(typeof(Song));

        public Sounds(Session session, Transform parent)
        {
            this.session = session;
            ears = new Ears(session, Environment.TickCount);
            ready = Ready;
            home = new GameObject("Sounds", typeof(AudioListener)).transform;
            home.SetParent(parent, false);
            for (int i = 0; i < Voices; i++)
                voices[i] = new Voice { Source = Source("Voice") };
            foreach (var c in Cues.All)
                TakesOf(c);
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

        AudioClip[] TakesOf(Cue c)
        {
            if (takes.TryGetValue(c, out var t))
                return t;
            t = takes[c] = new AudioClip[c.Takes];
            for (int i = 0; i < t.Length; i++)
                t[i] = Load("Sounds/" + c.File(i));
            return t;
        }

        // The sounds of the realm he runs through, got ready before they are needed
        void Enter(Realm into)
        {
            if (into == null || into == realm)
                return;
            realm = into;
            TakesOf(realm.Sound.Step);
            foreach (var c in realm.Sound.Own)
                TakesOf(c);
        }

        void Surround()
        {
            if (ears.Around == around)
                return;
            around = ears.Around;
            var s = loops[(int)Loop.Around];
            s.Stop();
            s.clip = Load("Sounds/" + around);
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

        public void Tapped() => ears.Tapped();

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
            Enter(session.Run?.Realm);
            if (!Audible())
            {
                ears.Plays.Clear();
                Songs(now);
                return;
            }
            ears.Frame(dt, going, now, ready);
            if (ears.Hush)
            {
                foreach (var v in voices)
                    if (v.Bus == Bus.Threats)
                        v.Hushed = true;
                ears.Hush = false;
            }
            foreach (var p in ears.Plays)
                Play(p, now);
            ears.Plays.Clear();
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
                    v.Source.volume = v.Volume * v.Fade * (float)ears.Buses[(int)v.Bus];
                }
            Surround();
            for (int l = 0; l < loops.Length; l++)
            {
                var s = loops[l];
                float to = (float)ears.Loops[l];
                if (s.clip == null)
                    continue;
                s.volume = to;
                if (to > 0.003f && !s.isPlaying)
                    s.Play();
                else if (to <= 0.003f && s.isPlaying)
                    s.Pause();
                if (l == (int)Loop.Saw)
                    s.panStereo = (float)ears.SawPan;
            }
            Songs(now);
        }

        void Play(Ears.Play p, double now)
        {
            var clip = TakesOf(p.Cue)[p.Take];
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
            s.volume = best.Volume * (float)ears.Buses[(int)best.Bus];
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
        void Songs(double now)
        {
            foreach (var song in allSongs)
                if (song != Song.None)
                {
                    bool need = ears.Needs(song),
                        have = songs.TryGetValue(song, out var set);
                    if (need && !have)
                    {
                        var parts = Band.Of(song).Parts;
                        set = songs[song] = new AudioSource[parts.Length, 2];
                        for (int p = 0; p < parts.Length; p++)
                        {
                            var clip = Load("Music/" + parts[p]);
                            if (clip != null)
                                clip.LoadAudioData();
                            for (int c = 0; c < 2; c++)
                            {
                                var s = set[p, c] = Source(parts[p]);
                                s.clip = clip;
                                s.volume = 0;
                                s.priority = 0;
                            }
                        }
                    }
                    else if (!need && have)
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
                        songs.Remove(song);
                    }
                }
            foreach (var s in ears.Band.Starts)
                if (songs.TryGetValue(s.Song, out var set))
                {
                    var a = set[s.Part, s.Copy];
                    a.Stop();
                    a.time = (float)s.From;
                    a.volume = Level(s.Song, s.Part);
                    a.PlayScheduled(s.At);
                }
            ears.Band.Starts.Clear();
            foreach (var pair in songs)
                for (int p = 0; p < pair.Value.GetLength(0); p++)
                for (int c = 0; c < 2; c++)
                {
                    var a = pair.Value[p, c];
                    a.volume = Level(pair.Key, p);
                    if (!ears.Band.IsOn(pair.Key) && a.isPlaying)
                        a.Stop();
                }
        }

        float Level(Song s, int part) => (float)(ears.Band.Level(s, part) * ears.Music);
    }
}
