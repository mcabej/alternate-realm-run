using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// Listens to the game and decides what you hear. It hears every event, and looks ahead at the blows on their way, so the loudest
    /// moment of a swing is the moment it lands. That is what you parry by. It knows nothing of Unity: whoever plays the sounds takes Plays and
    /// the levels once a frame.
    /// </summary>
    public sealed partial class Ears
    {
        /// <summary>Play this take now, or after Delay seconds. Skip: start this far into it. Volume is a factor and Pitch a speed, both 1 as recorded. Pan: -1 to 1.</summary>
        public struct Play
        {
            public Cue Cue;
            public int Take;
            public double Volume,
                Pitch,
                Pan,
                Delay,
                Skip;
        }

        public readonly List<Play> Plays = new List<Play>();
        public bool Hush; // set when a blow is called off, so its swing should be cut short
        public readonly double[] Buses = new double[Cues.Mix.Length],
            Loops = new double[5]; // how loud each is, as a factor
        public double SawPan { get; private set; }

        // the same for all the music
        public double Music { get; private set; } = 1;
        public readonly Band Band = new Band();

        readonly Session session;
        readonly Random dice;
        readonly double[] last = new double[Cues.All.Length];
        readonly int[][] order = new int[Cues.All.Length][];
        readonly int[] turn = new int[Cues.All.Length];
        readonly double[] loops = new double[5];
        double clock,
            duck,
            duckTime = 1,
            hush; // duck: decibels, back to 0 in duckTime

        public Ears(Session session, int seed = 1)
        {
            this.session = session;
            dice = new Random(seed);
            session.Happened += Heard;
            for (int i = 0; i < last.Length; i++)
                last[i] = -99;
            Remember();
        }

        // ---------- Playing one ----------
        /// <summary>Plays a cue, a different take from last time. Louder is in decibels, higher in semitones. Gives back whether it did: a cue that was only just heard stays quiet.</summary>
        public bool Say(Cue cue, double louder = 0, double x = 0, double higher = 0, double delay = 0, double skip = 0)
        {
            var t = Cues.Of(cue);
            int n = (int)cue;
            if (clock + delay - last[n] < t.Gap)
                return false;
            last[n] = clock + delay;
            Plays.Add(
                new Play
                {
                    Cue = cue,
                    Take = Next(n, t.Takes),
                    Volume = Cues.Gain(t.Volume + louder - dice.NextDouble() * t.Vary),
                    Pitch = Math.Pow(2, (higher + (dice.NextDouble() * 2 - 1) * t.Bend) / 12),
                    Pan = Clamp(x / HalfWidth, -1, 1) * 0.45,
                    Delay = delay,
                    Skip = skip,
                }
            );
            if (t.Duck < duck)
            {
                duck = t.Duck;
                duckTime = t.DuckTime;
            }
            return true;
        }

        // Goes through all the takes in a shuffled order before any comes round again, and never the same one twice running
        int Next(int cue, int takes)
        {
            var o = order[cue];
            if (o == null)
            {
                o = order[cue] = new int[takes];
                for (int i = 0; i < takes; i++)
                    o[i] = i;
                turn[cue] = takes;
            }
            if (turn[cue] >= takes)
            {
                int was = o[takes - 1];
                for (int i = takes - 1; i > 0; i--)
                {
                    int k = dice.Next(i + 1);
                    (o[i], o[k]) = (o[k], o[i]);
                }
                if (takes > 1 && o[0] == was)
                    (o[0], o[takes - 1]) = (o[takes - 1], o[0]);
                turn[cue] = 0;
            }
            return o[turn[cue]++];
        }

        /// <summary>You heard this less than so many seconds ago.</summary>
        internal bool Lately(Cue cue, double seconds) => clock - last[(int)cue] < seconds;

        bool Together(Cue other) => Lately(other, 0.05); // two big ones at once are louder than either was meant to be

        internal bool Chance(double p) => dice.NextDouble() < p;

        // ---------- Once a frame ----------
        double walked,
            wasX,
            wasZ;
        Run was;
        int foot;

        /// <summary>Once a frame, after the session's. Now: the sound card's clock. Going: 0 to 1 while he runs into the gate on the menu. Ready: whether a song is loaded.</summary>
        public void Frame(double dt, double going, double now, Func<Song, bool> ready)
        {
            clock += dt;
            var run = session.Run;
            var f = run?.Fight;
            bool live = session.Page == Page.Playing && !session.Paused,
                moving = live && run.Active;
            if (run != was)
            {
                was = run;
                seen = null;
                threat = null;
                threats.Clear();
                foot = (int)Math.Floor(session.Look.Steps * 2);
            }
            if (moving)
            {
                int feet = (int)Math.Floor(session.Look.Steps * 2);
                if (feet != foot)
                {
                    foot = feet;
                    Say(Cue.Step, Clamp((run.You.Speed - 16) * 0.25, -3, 1.5), feet % 2 == 0 ? 0.5 : -0.5);
                }
                if (f == null)
                {
                    seen = null;
                    threat = null;
                    Watch(run, dt);
                }
                else
                {
                    sawNear = 0;
                    if (f.Done == 0)
                    {
                        Watch(f, dt);
                        Move(f);
                    }
                }
            }
            else
                sawNear = 0;
            Screens(going);
            Levels(run, f, live, going, dt);
            Conduct(run, f, going, now, dt, ready);
        }

        void Move(Fight f)
        {
            var foe = f.Front;
            if (foe == null || foe.Dead)
                return;
            if (foe.Voice.Treads)
                Tread(foe);
            if (f.Attack == null || f.Attack.Left > 1.2)
                foe.Voice.Breathes(this, foe.X);
        }

        void Tread(Foe foe)
        {
            if (foe.Y < 0.05 && foe.Thrown <= 0)
                walked += Math.Min(0.5, Math.Abs(foe.X - wasX) + Math.Abs(foe.Z - wasZ));
            wasX = foe.X;
            wasZ = foe.Z;
            if (walked > 1.25)
            {
                walked = 0;
                foe.Voice.Steps(this, foe.X);
            }
        }
    }
}
