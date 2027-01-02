using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>You were hit: who did it, and from which side.</summary>
    sealed class Wound
    {
        public const double Lasts = 0.4; // seconds you reel

        readonly HashSet<Item> cut = new HashSet<Item>(); // those you cut down yourself
        Foe striker; // whoever was at you in the last frame, because by the time a blow has landed the next one is at it

        /// <summary>-1 from the left, 1 from the right, 0 from ahead.</summary>
        public double From { get; private set; }

        /// <summary>What did it on the run, or nothing.</summary>
        public Item Culprit { get; private set; }

        /// <summary>Seconds since.</summary>
        public double Age { get; private set; } = Lasts;

        public bool Fresh => Age < Lasts;

        public void Clear()
        {
            cut.Clear();
            striker = null;
            Culprit = null;
            Age = Lasts;
        }

        public void Strike(Run s)
        {
            Culprit = s.Fight == null ? Nearest(s) : null;
            double x = striker?.X ?? Culprit?.X ?? s.You.X;
            From = Clamp((x - s.You.X) / 1.2, -1, 1);
            Age = 0;
        }

        public void Pass(Run s, double dt)
        {
            striker = s.Fight?.Attack?.Foe;
            Age += dt;
        }

        /// <summary>This one did you no harm.</summary>
        public void Spare(Mob mob) => cut.Add(mob);

        // What you ran into, or what ran into you
        Item Nearest(Run s)
        {
            Item nearest = null;
            double least = 3;
            for (int n = s.Course.First; n < s.Course.Items.Count; n++)
            {
                var i = s.Course.Items[n];
                if (i.D - s.You.D > least)
                    break;
                double away = Math.Abs(i.D - s.You.D) + Math.Abs(i.X - s.You.X) * 0.3;
                if (i is PowerGate || cut.Contains(i) || away >= least)
                    continue;
                least = away;
                nearest = i;
            }
            return nearest;
        }
    }
}
