using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The floor of a course, with its pits and its platforms, in whatever a realm makes them of.</summary>
    sealed class Paving
    {
        const double Quarter = Math.PI / 2;

        readonly Course course;
        readonly Part floor,
            below,
            dressed,
            lip;

        public readonly Ground Ground;

        /// <summary>floor: what you run on. below: what is down in a pit. dressed: the platforms. lip: a metre of the edge of either, in front of it.</summary>
        public Paving(Course course, Part floor, Part below, Part dressed, Part lip)
        {
            this.course = course;
            this.floor = floor;
            this.below = below;
            this.dressed = dressed;
            this.lip = lip;
            Ground = new Ground(course);
        }

        /// <summary>What you run on between a and b.</summary>
        public void Floor(Pen pen, double a, double b)
        {
            double middle = -(a + b) / 2,
                all = b - a;
            var ends = Ground.Ends(a, b);
            pen.Home();
            for (int i = 1; i < ends.Count; i++)
            {
                double p = ends[i - 1],
                    q = ends[i];
                if (q - p < 0.01)
                    continue;
                foreach (var (m, n) in Ground.Across((p + q) / 2))
                    pen.Put(floor, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p);
            }
            pen.Put(below, 0, -5.5, middle, 26, 0.2, all);
        }

        /// <summary>The edges of the pits, and the platforms.</summary>
        public void Steps(Pen pen, double a, double b)
        {
            Brinks(pen, a, b);
            Trims(pen, a, b);
            Platforms(pen, a, b);
        }

        /// <summary>The broken edges of a pit.</summary>
        void Brinks(Pen pen, double a, double b)
        {
            foreach (var p in course.Pits)
                if (p.D < b && p.D + p.Len > a)
                {
                    double from = Edges.ToSide(p.From),
                        to = Edges.ToSide(p.To),
                        w = to - from;
                    int n = Math.Max(1, (int)Math.Round(w));
                    double one = w / n;
                    for (int i = 0; i < n; i++)
                    {
                        double x = from + (i + 0.5) * one;
                        pen.Put(lip, x, 0.02, -(p.D + p.Len), one);
                        pen.Put(lip, x, 0.02, -p.D, one, 1, 1, 0, Math.PI);
                    }
                }
        }

        /// <summary>Along the sides of a platform.</summary>
        void Trims(Pen pen, double a, double b)
        {
            foreach (var k in course.Decks)
                if (k.D < b && k.D + k.Len > a)
                {
                    double from = k.D + k.Ramp,
                        len = k.Len - k.Ramp;
                    int n = Math.Max(1, (int)Math.Round(len));
                    double one = len / n;
                    for (int q = -1; q < 2; q += 2)
                    {
                        double edge = q < 0 ? k.From : k.To;
                        if (Edges.AtSide(edge))
                            continue;
                        for (int i = 0; i < n; i++)
                            pen.Put(lip, edge + q * 0.05, k.Height + 0.03, -(from + (i + 0.5) * one), one, 1, 1, 0, q * Quarter);
                    }
                }
        }

        /// <summary>Along both sides of a road without walls, but not up a ramp.</summary>
        public void Rims(Pen pen, double a, double b)
        {
            var ends = Ends(a, b);
            for (int side = -1; side < 2; side += 2)
            for (int i = 1; i < ends.Count; i++)
            {
                double from = ends[i - 1],
                    len = ends[i] - from,
                    floor = course.FloorWithin(side * Edges.Room, from + len / 2);
                if (len < 0.01 || floor == Course.Bottomless || floor != course.FloorWithin(side * Edges.Room, from + len / 3))
                    continue;
                int n = Math.Max(1, (int)Math.Round(len));
                double one = len / n;
                for (int k = Math.Max(0, (int)((a - from) / one)); k < n && from + k * one < b; k++)
                    pen.Put(lip, side * (Edges.Room + 0.05), floor + 0.03, -(from + (k + 0.5) * one), one, 1, 1, 0, side * Quarter);
            }
        }

        // Wherever the floor may change, in order, and as far beyond the first and the last as a and b are. That goes in whole metres, so nothing shifts as a and b move along
        List<double> Ends(double a, double b)
        {
            var ends = course
                .Pits.SelectMany(p => new[] { p.D, p.D + p.Len })
                .Concat(course.Decks.SelectMany(k => new[] { k.D, k.D + k.Ramp, k.D + k.Len }))
                .DefaultIfEmpty()
                .OrderBy(d => d)
                .ToList();
            ends.Insert(0, ends[0] - Math.Ceiling(Math.Max(0, ends[0] - a)));
            ends.Add(ends[ends.Count - 1] + Math.Ceiling(Math.Max(0, b - ends[ends.Count - 1])));
            return ends;
        }

        void Platforms(Pen pen, double a, double b)
        {
            foreach (var k in course.Decks)
                if (k.D < b && k.D + k.Len > a)
                {
                    Edges.Sides(k.From, k.To, out double w, out double x);
                    double len = k.Len - k.Ramp;
                    if (k.Ramp > 0)
                    {
                        double r = Math.Atan2(k.Height, k.Ramp),
                            n = Hypot(k.Height, k.Ramp);
                        pen.Put(dressed, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r, 0, 0, Palette.White);
                        pen.Put(dressed, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r, 0, 0, Palette.Shaded);
                    }
                    pen.Put(dressed, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len, 0, 0, 0, Palette.Shaded);
                    pen.Put(dressed, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len, 0, 0, 0, Palette.White);
                }
        }
    }
}
