using System;
using System.Collections.Generic;

namespace RealmRun
{
    public enum Song
    {
        None,
        Menu,
        Run,
        King,
        Last,
        Win,
        Lose,
    }

    /// <summary>A piece of music. It is cut to whole bars, with a little of what comes before the loop left on the front, so one copy can start under the end of the last.</summary>
    public sealed class Score
    {
        public string[] Parts;
        public double Length,
            Lead,
            Bar;
        public bool Loops = true;
    }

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

        const double Bar = 60 / 140.0 * 4;
        static readonly Score[] scores =
        {
            null,
            new Score
            {
                Parts = new[] { "menu" },
                Length = 2 + 16 * 2 * Bar,
                Lead = 2,
                Bar = 2 * Bar,
            },
            new Score
            {
                Parts = new[] { "run_body", "run_drums" },
                Length = 32.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
            },
            new Score
            {
                Parts = new[] { "king_body", "king_drums" },
                Length = 32.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
            },
            new Score
            {
                Parts = new[] { "king_last" },
                Length = 16.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
            },
            new Score { Parts = new[] { "win" }, Loops = false },
            new Score { Parts = new[] { "lose" }, Loops = false },
        };

        public static Score Of(Song s) => scores[(int)s];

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

        readonly Playing[] songs = new Playing[scores.Length];

        public readonly List<Start> Starts = new List<Start>(); // take these every frame
        public Song Now { get; private set; }

        public Band()
        {
            for (int i = 0; i < songs.Length; i++)
                songs[i] = new Playing();
        }

        /// <summary>How loud a part is, from 0 to 1. At 0 it can be stopped.</summary>
        public double Level(Song s, int part) => songs[(int)s].On ? songs[(int)s].Level * songs[(int)s].Parts[part] : 0;

        public bool IsOn(Song s) => songs[(int)s].On;

        /// <summary>
        /// Once a frame. Now: the sound card's clock. Want: what should be on. Fade: seconds to change over. First, second: how loud its parts should
        /// be. Ready: whether a song is loaded. Until it is, the old one goes on fading and the new one waits.
        /// </summary>
        public void Frame(double now, double dt, Song want, double fade, double first, double second, Func<Song, bool> ready)
        {
            if (want != Now && (want == Song.None || ready(want)))
            {
                var old = songs[(int)Now];
                double at = now + 0.06;
                // the last stage comes in on the bar
                if (want == Song.Last && Now == Song.King && old.On)
                {
                    double bars = Math.Ceiling((at - old.Began) / Bar);
                    at = old.Began + bars * Bar;
                }
                old.EndAt = at;
                Now = want;
                if (want != Song.None)
                {
                    var s = songs[(int)want];
                    var t = Of(want);
                    s.On = true;
                    s.EndAt = 0;
                    s.Began = at;
                    s.Copy = 0;
                    s.Level = fade < 0.1 || want == Song.Last ? 1 : 0;
                    s.Parts[0] = first;
                    s.Parts[1] = second;
                    Add(want, at, t.Lead);
                    s.Next = at + t.Length - 2 * t.Lead;
                }
            }
            for (int i = 1; i < songs.Length; i++)
            {
                var s = songs[i];
                if (!s.On)
                    continue;
                var song = (Song)i;
                var t = Of(song);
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
                    double over = Now == Song.Last && song == Song.King ? 0.08 : Math.Max(0.02, fade);
                    s.Level -= dt / over;
                    if (s.Level <= 0)
                    {
                        s.Level = 0;
                        s.On = false;
                    }
                }
                if (!s.On || !t.Loops || now < s.Next - 1)
                    continue;
                double step = t.Length - t.Lead;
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
            for (int p = 0; p < Of(song).Parts.Length; p++)
                Starts.Add(
                    new Start
                    {
                        Song = song,
                        Part = p,
                        Copy = songs[(int)song].Copy,
                        At = at,
                        From = from,
                    }
                );
        }
    }
}
