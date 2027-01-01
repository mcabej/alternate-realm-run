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
        public readonly double[] Buses = new double[Mixer.Mix.Length],
            Loops = new double[5]; // how loud each is, as a factor
        public double SawPan { get; private set; }

        public const string Menu = "loop_hall"; // the air where the gate stands

        /// <summary>The file Loop.Around plays.</summary>
        public string Around { get; private set; } = Menu;

        // the same for all the music
        public double Music { get; private set; } = 1;
        public readonly Band Band = new Band();

        readonly Session session;
        readonly Random dice;
        readonly Dictionary<Cue, Takes> heard = new Dictionary<Cue, Takes>();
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
            Remember();
        }

        // ---------- Playing one ----------
        /// <summary>Plays a cue, a different take from last time. Louder is in decibels, higher in semitones. Gives back whether it did: a cue that was only just heard stays quiet.</summary>
        public bool Say(Cue cue, double louder = 0, double x = 0, double higher = 0, double delay = 0, double skip = 0)
        {
            if (!heard.TryGetValue(cue, out var takes))
                heard[cue] = takes = new Takes(cue.Takes);
            if (clock + delay - takes.Last < cue.Gap)
                return false;
            takes.Last = clock + delay;
            Plays.Add(
                new Play
                {
                    Cue = cue,
                    Take = takes.Next(dice),
                    Volume = Mixer.Gain(cue.Volume + louder - dice.NextDouble() * cue.Vary),
                    Pitch = Math.Pow(2, (higher + (dice.NextDouble() * 2 - 1) * cue.Bend) / 12),
                    Pan = Clamp(x / HalfWidth, -1, 1) * 0.45,
                    Delay = delay,
                    Skip = skip,
                }
            );
            if (cue.Duck < duck)
            {
                duck = cue.Duck;
                duckTime = cue.DuckTime;
            }
            return true;
        }

        /// <summary>You heard this less than so many seconds ago.</summary>
        internal bool Lately(Cue cue, double seconds) => heard.TryGetValue(cue, out var takes) && clock - takes.Last < seconds;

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
                    Say(run.Realm.Sound.Step, Clamp((run.You.Speed - 16) * 0.25, -3, 1.5), feet % 2 == 0 ? 0.5 : -0.5);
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
