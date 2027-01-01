using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>The hall itself: floor, pits, platforms, walls, pillars and fire.</summary>
    public sealed partial class Look
    {
        // ---------- The hall ----------
        readonly List<double> joins = new List<double>();
        readonly List<(double a, double b)> open = new List<(double, double)>(),
            cut = new List<(double, double)>();

        void Spans(Run s, double d) // which parts of the floor are there, this far along
        {
            open.Clear();
            open.Add((-Room, Room));
            foreach (var p in s.Course.Pits)
                if (d > p.D && d < p.D + p.Len)
                {
                    double from = ToWall(p.From),
                        to = ToWall(p.To);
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
        }

        void Hall(Run s)
        {
            double a = s.You.D - Behind,
                b = s.You.D + ViewDistance,
                middle = -(a + b) / 2,
                all = b - a;
            joins.Clear();
            joins.Add(a);
            joins.Add(b);
            foreach (var p in s.Course.Pits)
            {
                if (p.D > a && p.D < b)
                    joins.Add(p.D);
                if (p.D + p.Len > a && p.D + p.Len < b)
                    joins.Add(p.D + p.Len);
            }
            joins.Sort();
            Pen.Home();
            Pen.Box(Palette.Abyss, 0, -7.5, middle, 26, 0.2, all);
            for (int i = 1; i < joins.Count; i++)
            {
                double p = joins[i - 1],
                    q = joins[i];
                if (q - p < 0.01)
                    continue;
                Spans(s, (p + q) / 2);
                foreach (var (m, n) in open)
                {
                    Pen.Box(Palette.Floor, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p);
                    Pen.Put(Part.Ground, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p);
                }
            }
            Pen.Put(Part.Void, 0, -5.5, middle, 26, 0.2, all);
            Dress(s, a, b);
            for (double d = Math.Ceiling(a / 5) * 5; d < b; d += 5)
            {
                Spans(s, d);
                foreach (var (m, n) in open)
                    Pen.Box(Palette.Line, (m + n) / 2, 0.005, -d, n - m, 0.02, 0.14);
                for (int k = -1; k < 2; k += 2)
                    Pen.Box(Palette.Seam, k * (Room + 0.02), 1.4, -d, 0.06, 8.6, 0.3);
            }
            for (int k = -1; k < 2; k += 2)
            {
                Pen.Box(Palette.Wall, k * (Room + 0.4), 1.4, middle, 0.8, 8.6, all);
                Pen.Box(Palette.Seam, k * (Room + 0.4), 5.75, middle, 0.95, 0.14, all);
            }
            foreach (var k in s.Course.Decks)
                if (k.D < b && k.D + k.Len > a)
                {
                    Sides(k.From, k.To, out double w, out double x);
                    double len = k.Len - k.Ramp;
                    if (k.Ramp > 0)
                    {
                        double r = Math.Atan2(k.Height, k.Ramp),
                            n = Hypot(k.Height, k.Ramp);
                        Pen.Put(Part.Dressed, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r, 0, 0, Bright);
                        Pen.Put(Part.Dressed, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r, 0, 0, Side);
                        Pen.Box(Palette.Deck, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r);
                        Pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r);
                    }
                    Pen.Put(Part.Dressed, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len, 0, 0, 0, Side);
                    Pen.Put(Part.Dressed, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len, 0, 0, 0, Bright);
                    Pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len);
                    Pen.Box(Palette.Deck, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len);
                }
        }

        // ---------- What makes it a place: walls, pillars, fire and trims ----------
        const int Bright = 0xffffff;
        internal const int Side = 0x9aa0b4;

        static double Every(double from, double step) => Math.Ceiling(from / step) * step;

        void Dress(Run s, double a, double b)
        {
            for (int k = -1; k < 2; k += 2)
            {
                double x = k * Room,
                    turn = k > 0 ? 0 : Math.PI;
                for (double d = Every(a - 2.5, 5); d < b + 2.5; d += 5)
                {
                    int n = (int)Math.Round(d / 5);
                    Pen.Put(Part.Wall, x, 0, -d, 1, 1, 1, 0, turn);
                    Pen.Put(Part.Cornice, x, 0, -d, 1, 1, 1, 0, turn);
                    Pen.Put(Part.Pillar, x, 0, -(d + 2.5), 1, 1, 1, 0, turn);
                    Spans(s, d);
                    if (open.Count > 0 && (k < 0 ? open[0].a < -Room + 0.1 : open[open.Count - 1].b > Room - 0.1))
                        Pen.Put(Part.Skirting, x, 0, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 1 : 0)) % 2 == 0)
                    {
                        double flick = 1 + Math.Sin(s.Time * 13 + n * 2.1) * 0.10 + Math.Sin(s.Time * 21 + n) * 0.06;
                        Pen.Put(Part.Torch, x - k * 0.18, 3.3, -(d + 2.5), 1, 1, 1, 0, turn);
                        Pen.Put(
                            Part.Flame,
                            x - k * (0.18 + FlameOut),
                            3.3 + FlameUp,
                            -(d + 2.5),
                            1.05,
                            flick * 1.1,
                            1.05,
                            0,
                            s.Time * 2 + n,
                            0,
                            0xffffff,
                            1
                        );
                    }
                    else if (n % 4 != 0)
                        Pen.Put(Part.Banner, x, 4.7, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 3 : 0)) % 6 == 0)
                        Pen.Put(Part.Beast, k * (Room + 0.42), 5.9, -d, 0.75, 0.75, 0.75, 0, k * -0.5);
                }
            }
            foreach (var p in s.Course.Pits)
                if (p.D < b && p.D + p.Len > a) // the broken edges of a pit
                {
                    double from = ToWall(p.From),
                        to = ToWall(p.To),
                        w = to - from;
                    int n = Math.Max(1, (int)Math.Round(w));
                    double one = w / n;
                    for (int i = 0; i < n; i++)
                    {
                        double x = from + (i + 0.5) * one;
                        Pen.Put(Part.Lip, x, 0.02, -(p.D + p.Len), one);
                        Pen.Put(Part.Lip, x, 0.02, -p.D, one, 1, 1, 0, Math.PI);
                    }
                }
            foreach (var k in s.Course.Decks)
                if (k.D < b && k.D + k.Len > a) // trims along the sides of a platform
                {
                    double from = k.D + k.Ramp,
                        len = k.Len - k.Ramp;
                    int n = Math.Max(1, (int)Math.Round(len));
                    double one = len / n;
                    for (int q = -1; q < 2; q += 2)
                    {
                        double edge = q < 0 ? k.From : k.To;
                        if (Math.Abs(edge) > HalfWidth - 0.01)
                            continue;
                        for (int i = 0; i < n; i++)
                            Pen.Put(Part.Lip, edge + q * 0.05, k.Height + 0.03, -(from + (i + 0.5) * one), one, 1, 1, 0, q * Quarter);
                    }
                }
        }

        const double FlameOut = 0.318,
            FlameUp = 0.44;

        internal void Row(Part part, double x, double w, double y, double z) // tiles side by side, stretched a little so they fill the span
        {
            int n = Math.Max(1, (int)Math.Round(w));
            double one = w / n;
            for (int i = 0; i < n; i++)
                Pen.Put(part, x - w / 2 + (i + 0.5) * one, y, z, one);
        }
    }
}
