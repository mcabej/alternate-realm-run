using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// Your ears: whoever makes a sound says it to them. They pick the take and remember what they only just heard, so nothing repeats or
    /// piles up.
    /// </summary>
    public sealed class Ears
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

        /// <summary>Whoever plays them clears them.</summary>
        public readonly List<Play> Plays = new List<Play>();

        /// <summary>A blow was called off, so its swing should be cut short. Whoever does that puts it back.</summary>
        public bool Hush;

        readonly Random dice;
        readonly Duck duck;
        readonly Func<Weapon> inHand;
        readonly Dictionary<Cue, Takes> heard = new Dictionary<Cue, Takes>();
        double clock,
            frame;

        internal Ears(Random dice, Duck duck, Func<Weapon> inHand)
        {
            this.dice = dice;
            this.duck = duck;
            this.inHand = inHand;
        }

        /// <summary>A frame begins.</summary>
        internal void Pass(double dt)
        {
            clock += dt;
            frame = dt;
        }

        /// <summary>Plays a cue, a different take from last time. Louder is in decibels, higher in semitones. Gives back whether it did: a cue that was only just heard stays quiet.</summary>
        internal bool Say(Cue cue, double louder = 0, double x = 0, double higher = 0, double delay = 0, double skip = 0)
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
            duck.Under(cue);
            return true;
        }

        /// <summary>
        /// Starts a cue so that its peak falls as a blow lands, in so many seconds. If there is no longer time for all of it, the front is left
        /// off. False if it is too soon: ask again next frame.
        /// </summary>
        internal bool SayAhead(Cue cue, double left, double louder, double x)
        {
            double wait = left - cue.Peak;
            if (wait > frame)
                return false;
            Say(cue, louder, x, delay: Math.Max(0, wait), skip: Math.Max(0, -wait));
            return true;
        }

        /// <summary>You heard this less than so many seconds ago.</summary>
        internal bool Lately(Cue cue, double seconds) => heard.TryGetValue(cue, out var takes) && clock - takes.Last < seconds;

        internal bool Chance(double p) => dice.NextDouble() < p;

        /// <summary>How much higher your weapon hits than a sword, in semitones.</summary>
        internal double Heft => WeaponSound.Of(inHand()).Heft;
    }
}
