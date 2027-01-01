using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The stone hall: its floor, walls, pillars, platforms and fire.</summary>
    sealed class StoneScenery : Scenery
    {
        const double Quarter = Math.PI / 2,
            FlameOut = 0.318,
            FlameUp = 0.44;

        readonly Ground ground;

        public StoneScenery(Course course)
            : base(course)
        {
            ground = new Ground(course);
        }

        public override void Draw(Pen pen, double a, double b, double time)
        {
            Floor(pen, a, b);
            Walls(pen, a, b, time);
            Brinks(pen, a, b);
            Trims(pen, a, b);
            Seams(pen, a, b);
            Platforms(pen, a, b);
        }

        void Floor(Pen pen, double a, double b)
        {
            double middle = -(a + b) / 2,
                all = b - a;
            var ends = ground.Ends(a, b);
            pen.Home();
            pen.Box(Palette.Abyss, 0, -7.5, middle, 26, 0.2, all);
            for (int i = 1; i < ends.Count; i++)
            {
                double p = ends[i - 1],
                    q = ends[i];
                if (q - p < 0.01)
                    continue;
                foreach (var (m, n) in ground.Across((p + q) / 2))
                {
                    pen.Box(Palette.Floor, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p);
                    pen.Put(Part.Ground, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p);
                }
            }
            pen.Put(Part.Void, 0, -5.5, middle, 26, 0.2, all);
        }

        void Seams(Pen pen, double a, double b)
        {
            double middle = -(a + b) / 2,
                all = b - a;
            for (double d = Every(a, 5); d < b; d += 5)
            {
                foreach (var (m, n) in ground.Across(d))
                    pen.Box(Palette.Line, (m + n) / 2, 0.005, -d, n - m, 0.02, 0.14);
                for (int k = -1; k < 2; k += 2)
                    pen.Box(Palette.Seam, k * (Edges.Room + 0.02), 1.4, -d, 0.06, 8.6, 0.3);
            }
            for (int k = -1; k < 2; k += 2)
            {
                pen.Box(Palette.Wall, k * (Edges.Room + 0.4), 1.4, middle, 0.8, 8.6, all);
                pen.Box(Palette.Seam, k * (Edges.Room + 0.4), 5.75, middle, 0.95, 0.14, all);
            }
        }

        void Platforms(Pen pen, double a, double b)
        {
            foreach (var k in Course.Decks)
                if (k.D < b && k.D + k.Len > a)
                {
                    Edges.Sides(k.From, k.To, out double w, out double x);
                    double len = k.Len - k.Ramp;
                    if (k.Ramp > 0)
                    {
                        double r = Math.Atan2(k.Height, k.Ramp),
                            n = Hypot(k.Height, k.Ramp);
                        pen.Put(Part.Dressed, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r, 0, 0, Palette.White);
                        pen.Put(Part.Dressed, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r, 0, 0, Palette.Shaded);
                        pen.Box(Palette.Deck, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r);
                        pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r);
                    }
                    pen.Put(
                        Part.Dressed,
                        x,
                        k.Height / 2 - 0.08,
                        -(k.D + k.Ramp + len / 2),
                        w,
                        k.Height - 0.16,
                        len,
                        0,
                        0,
                        0,
                        Palette.Shaded
                    );
                    pen.Put(Part.Dressed, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len, 0, 0, 0, Palette.White);
                    pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len);
                    pen.Box(Palette.Deck, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len);
                }
        }

        static double Every(double from, double step) => Math.Ceiling(from / step) * step;

        void Walls(Pen pen, double a, double b, double time)
        {
            for (int k = -1; k < 2; k += 2)
            {
                double x = k * Edges.Room,
                    turn = k > 0 ? 0 : Math.PI;
                for (double d = Every(a - 2.5, 5); d < b + 2.5; d += 5)
                {
                    int n = (int)Math.Round(d / 5);
                    pen.Put(Part.Wall, x, 0, -d, 1, 1, 1, 0, turn);
                    pen.Put(Part.Cornice, x, 0, -d, 1, 1, 1, 0, turn);
                    pen.Put(Part.Pillar, x, 0, -(d + 2.5), 1, 1, 1, 0, turn);
                    var open = ground.Across(d);
                    if (open.Count > 0 && (k < 0 ? open[0].From < -Edges.Room + 0.1 : open[open.Count - 1].To > Edges.Room - 0.1))
                        pen.Put(Part.Skirting, x, 0, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 1 : 0)) % 2 == 0)
                    {
                        double flick = 1 + Math.Sin(time * 13 + n * 2.1) * 0.10 + Math.Sin(time * 21 + n) * 0.06;
                        pen.Put(Part.Torch, x - k * 0.18, 3.3, -(d + 2.5), 1, 1, 1, 0, turn);
                        pen.Put(
                            Part.Flame,
                            x - k * (0.18 + FlameOut),
                            3.3 + FlameUp,
                            -(d + 2.5),
                            1.05,
                            flick * 1.1,
                            1.05,
                            0,
                            time * 2 + n,
                            0,
                            0xffffff,
                            1
                        );
                    }
                    else if (n % 4 != 0)
                        pen.Put(Part.Banner, x, 4.7, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 3 : 0)) % 6 == 0)
                        pen.Put(Part.Beast, k * (Edges.Room + 0.42), 5.9, -d, 0.75, 0.75, 0.75, 0, k * -0.5);
                }
            }
        }

        /// <summary>The broken edges of a pit.</summary>
        void Brinks(Pen pen, double a, double b)
        {
            foreach (var p in Course.Pits)
                if (p.D < b && p.D + p.Len > a)
                {
                    double from = Edges.ToWall(p.From),
                        to = Edges.ToWall(p.To),
                        w = to - from;
                    int n = Math.Max(1, (int)Math.Round(w));
                    double one = w / n;
                    for (int i = 0; i < n; i++)
                    {
                        double x = from + (i + 0.5) * one;
                        pen.Put(Part.Lip, x, 0.02, -(p.D + p.Len), one);
                        pen.Put(Part.Lip, x, 0.02, -p.D, one, 1, 1, 0, Math.PI);
                    }
                }
        }

        /// <summary>Along the sides of a platform.</summary>
        void Trims(Pen pen, double a, double b)
        {
            foreach (var k in Course.Decks)
                if (k.D < b && k.D + k.Len > a)
                {
                    double from = k.D + k.Ramp,
                        len = k.Len - k.Ramp;
                    int n = Math.Max(1, (int)Math.Round(len));
                    double one = len / n;
                    for (int q = -1; q < 2; q += 2)
                    {
                        double edge = q < 0 ? k.From : k.To;
                        if (Edges.AtWall(edge))
                            continue;
                        for (int i = 0; i < n; i++)
                            pen.Put(Part.Lip, edge + q * 0.05, k.Height + 0.03, -(from + (i + 0.5) * one), one, 1, 1, 0, q * Quarter);
                    }
                }
        }
    }
}
