using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// Plays the music. Each song has one or two parts that always run together, and only their loudness changes: that is how the drums
    /// come in as your chain grows without the tune starting again. It works from the sound card's clock and says what to start when, a
    /// little ahead, so it is in time whatever the frame rate does.
    /// </summary>
    public sealed class Band
    {
        /// <summary>Start this part at this moment, this far into the file. Copy is 0 or 1 in turn, so the two can overlap.</summary>
        public struct Start
        {
            public Song Song;
            public int Part,
                Copy;
            public double At,
                From;
        }

        sealed class Playing
        {
            public bool On;
            public double Level,
                Began,
                Next,
                EndAt;
            public int Copy;
            public readonly double[] Parts = { 0, 0 };
        }

        readonly Dictionary<Song, Playing> songs = new Dictionary<Song, Playing>();

        public readonly List<Start> Starts = new List<Start>(); // take these every frame

        /// <summary>What is on now, or null.</summary>
        public Song Now { get; private set; }

        /// <summary>How loud a part is, from 0 to 1. At 0 it can be stopped.</summary>
        public double Level(Song s, int part) => IsOn(s) ? songs[s].Level * songs[s].Parts[part] : 0;

        public bool IsOn(Song s) => songs.TryGetValue(s, out var playing) && playing.On;

        /// <summary>
        /// Once a frame. Now: the sound card's clock. Want: what should be on, or null. Fade: seconds to change over. First, second: how loud its parts should
        /// be. Ready: whether a song is loaded. Until it is, the old one goes on fading and the new one waits.
        /// </summary>
        public void Frame(double now, double dt, Song want, double fade, double first, double second, Func<Song, bool> ready)
        {
            if (want != Now && (want == null || ready(want)))
            {
                double at = now + 0.06;
                if (Now != null)
                {
                    var old = songs[Now];
                    if (want?.After == Now && old.On)
                        at = old.Began + Math.Ceiling((at - old.Began) / Now.Bar) * Now.Bar;
                    old.EndAt = at;
                }
                Now = want;
                if (want != null)
                {
                    if (!songs.TryGetValue(want, out var s))
                        songs[want] = s = new Playing();
                    s.On = true;
                    s.EndAt = 0;
                    s.Began = at;
                    s.Copy = 0;
                    s.Level = fade < 0.1 || want.After != null ? 1 : 0;
                    s.Parts[0] = first;
                    s.Parts[1] = second;
                    Add(want, at, want.Lead);
                    s.Next = at + want.Length - 2 * want.Lead;
                }
            }
            foreach (var pair in songs)
            {
                var song = pair.Key;
                var s = pair.Value;
                if (!s.On)
                    continue;
                bool mine = song == Now;
                if (mine)
                {
                    s.Level = Math.Min(1, s.Level + dt / Math.Max(0.02, fade));
                    double k = 1 - Math.Exp(-dt / 0.35);
                    s.Parts[0] += (first - s.Parts[0]) * k;
                    s.Parts[1] += (second - s.Parts[1]) * k;
                }
                else if (now >= s.EndAt)
                {
                    double over = Now?.After == song ? 0.08 : Math.Max(0.02, fade);
                    s.Level -= dt / over;
                    if (s.Level <= 0)
                    {
                        s.Level = 0;
                        s.On = false;
                    }
                }
                if (!s.On || !song.Loops || now < s.Next - 1)
                    continue;
                double step = song.Length - song.Lead;
                s.Copy = 1 - s.Copy;
                if (now > s.Next - 0.02)
                {
                    double late = now + 0.06 - s.Next;
                    double past = late % step;
                    Add(song, now + 0.06, past);
                    s.Next = now + 0.06 - past + step;
                } // the game was away. Pick it up where it would have been
                else
                {
                    Add(song, s.Next, 0);
                    s.Next += step;
                }
            }
        }

        void Add(Song song, double at, double from)
        {
            for (int p = 0; p < song.Parts.Count; p++)
                Starts.Add(
                    new Start
                    {
                        Song = song,
                        Part = p,
                        Copy = songs[song].Copy,
                        At = at,
                        From = from,
                    }
                );
        }
    }
}
