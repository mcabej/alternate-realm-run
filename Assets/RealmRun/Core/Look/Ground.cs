using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the pits leave of the floor.</summary>
    sealed class Ground
    {
        readonly Course course;
        readonly List<double> ends = new List<double>();
        readonly List<(double From, double To)> open = new List<(double, double)>(),
            cut = new List<(double, double)>();

        public Ground(Course course)
        {
            this.course = course;
        }

        /// <summary>Where the floor changes between a and b, with both of those. Good until the next call.</summary>
        public List<double> Ends(double a, double b)
        {
            ends.Clear();
            ends.Add(a);
            ends.Add(b);
            foreach (var p in course.Pits)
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
            foreach (var p in course.Pits)
                if (d > p.D && d < p.D + p.Len)
                {
                    double from = Edges.ToWall(p.From),
                        to = Edges.ToWall(p.To);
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
