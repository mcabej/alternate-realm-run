using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>What the pits leave of the floor, and the weak floors, which are drawn slab by slab.</summary>
    sealed class Ground
    {
        readonly Course course;
        readonly List<double> ends = new List<double>();
        readonly List<(double From, double To)> open = new List<(double, double)>(),
            cut = new List<(double, double)>();

        readonly (double D, double Len, double From, double To)[] weak;
        readonly List<(double D, double Len, double From, double To)> holes = new List<(double, double, double, double)>();
        int pits = -1;

        public Ground(Course course)
        {
            this.course = course;
            weak = course.Items.OfType<WeakFloor>().Select(w => (w.D, w.Len, w.From, w.To)).ToArray();
        }

        // Asked many times a frame, so they are only gathered again when a floor has given way
        List<(double D, double Len, double From, double To)> Holes()
        {
            if (pits != course.Pits.Count)
            {
                pits = course.Pits.Count;
                holes.Clear();
                holes.AddRange(course.Pits.Select(p => (p.D, p.Len, p.From, p.To)).Concat(weak));
            }
            return holes;
        }

        /// <summary>Where the floor changes between a and b, with both of those. Good until the next call.</summary>
        public List<double> Ends(double a, double b)
        {
            ends.Clear();
            ends.Add(a);
            ends.Add(b);
            foreach (var p in Holes())
            {
                if (p.D > a && p.D < b)
                    ends.Add(p.D);
                if (p.D + p.Len > a && p.D + p.Len < b)
                    ends.Add(p.D + p.Len);
            }
            ends.Sort();
            return ends;
        }

        /// <summary>The parts there are from left to right, d metres down. Good until the next call.</summary>
        public List<(double From, double To)> Across(double d)
        {
            open.Clear();
            open.Add((-Edges.Room, Edges.Room));
            foreach (var p in Holes())
                if (d > p.D && d < p.D + p.Len)
                {
                    double from = Edges.ToSide(p.From),
                        to = Edges.ToSide(p.To);
                    cut.Clear();
                    foreach (var (a, b) in open)
                    {
                        if (to <= a || from >= b)
                        {
                            cut.Add((a, b));
                            continue;
                        }
                        if (from - a > 0.02)
                            cut.Add((a, from));
                        if (b - to > 0.02)
                            cut.Add((to, b));
                    }
                    open.Clear();
                    open.AddRange(cut);
                }
            return open;
        }
    }
}
