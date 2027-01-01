using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What you run through at one gate: the floor, and everything on it.</summary>
    public sealed class Course
    {
        public const double Bottomless = -99;

        public readonly List<Item> Items = new List<Item>();
        public readonly List<Pit> Pits = new List<Pit>();
        public readonly List<Deck> Decks = new List<Deck>();
        public double End;

        /// <summary>Items before this one are behind you.</summary>
        public int First { get; private set; }

        /// <summary>The crowd only stands there.</summary>
        public bool Asleep;

        /// <summary>How many of the crowd there are to cut, dead or alive.</summary>
        public int Crowd => Items.Count(i => i is Mob);

        /// <summary>Puts everything in the order you meet it.</summary>
        internal void Sort()
        {
            var met = Items.OrderBy(i => i.D).ToList();
            Items.Clear();
            Items.AddRange(met);
        }

        /// <summary>You have come as far as d.</summary>
        internal void Pass(double d)
        {
            while (First < Items.Count && Items[First].D + Items[First].Len < d - 6)
                First++;
        }

        /// <summary>How high the floor is at a spot, or Bottomless over a pit.</summary>
        public double FloorAt(double x, double d)
        {
            double f = 0;
            foreach (var p in Pits)
                if (d > p.D && d < p.D + p.Len && x > p.From && x < p.To)
                {
                    f = Bottomless;
                    break;
                }
            foreach (var k in Decks)
                if (d > k.D && d < k.D + k.Len && x > k.From - 0.15 && x < k.To + 0.15)
                    f = Math.Max(f, k.Ramp > 0 ? k.Height * Clamp((d - k.D) / k.Ramp, 0, 1) : k.Height);
            return f;
        }

        /// <summary>The same, but the very sides of the road are as what is next to them. FloorAt has no pits there.</summary>
        public double FloorWithin(double x, double d)
        {
            const double side = Tuning.HalfWidth - 0.01;
            return FloorAt(Clamp(x, -side, side), d);
        }

        /// <summary>The most metres in a row without any floor from side to side.</summary>
        internal double WidestGap()
        {
            const double step = 0.25;
            double widest = 0,
                gap = 0,
                end = Pits.Count > 0 ? Pits.Max(p => p.D + p.Len) : 0;
            for (double d = 0; d < end; d += step)
            {
                gap = HasFloor(d) ? 0 : gap + step;
                widest = Math.Max(widest, gap);
            }
            return widest;
        }

        bool HasFloor(double d)
        {
            for (double x = -Tuning.HalfWidth + 0.1; x < Tuning.HalfWidth; x += 0.4)
                if (FloorAt(x, d) > Bottomless)
                    return true;
            return false;
        }

        /// <summary>There is a wall at this spot that nobody can steer into.</summary>
        public bool Solid(double x, double d)
        {
            foreach (var i in Items)
                if (i.Solid(x, d))
                    return true;
            return false;
        }
    }
}
