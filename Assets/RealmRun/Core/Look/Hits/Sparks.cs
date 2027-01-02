using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Threads of light that fly off a blade. The faster one goes, the longer it is.</summary>
    sealed class Sparks
    {
        const int Most = 90; // a phone draws them all at once
        const double Pull = 15,
            Creep = 0.07; // how fast they go while everything holds still

        sealed class Spark
        {
            public Vec At,
                Flies; // metres a second
            public double Along, // how fast it is carried down the hall with you
                Low, // the floor it bounces off
                Left,
                Lasts,
                Wide;
            public int Color;
        }

        readonly Luck luck;
        readonly List<Spark> sparks = new List<Spark>();

        public Sparks(Luck luck) => this.luck = luck;

        public void Clear() => sparks.Clear();

        /// <summary>way: where they go, of length 1. wide: 0 all of them go there, 1 they go everywhere. along: how fast you run.</summary>
        public void Throw(int many, Vec at, Vec way, double fast, double wide, double along, double floor, int color)
        {
            for (int i = 0; i < many; i++)
            {
                var to = way * (1 - wide * 0.6) + new Vec(luck.Off(2), luck.Off(1.6) + 0.35, luck.Off(1.6)) * wide;
                double lasts = 0.2 + luck.Next() * 0.32;
                sparks.Add(
                    new Spark
                    {
                        At = at + to * (fast * luck.Next() * 0.05), // the first of them are on their way before you see it
                        Flies = to * (fast * (0.35 + luck.Next() * 0.9)),
                        Along = along,
                        Low = floor + 0.04,
                        Left = lasts,
                        Lasts = lasts,
                        Wide = 0.1 + luck.Next() * 0.12,
                        Color = color,
                    }
                );
            }
            if (sparks.Count > Most)
                sparks.RemoveRange(0, sparks.Count - Most);
        }

        public void Draw(Pen pen, FrameTime time)
        {
            double dt = time.Tick > 0 ? time.Tick : time.Real * Creep;
            sparks.RemoveAll(o => (o.Left -= dt) <= 0);
            foreach (var o in sparks)
            {
                o.Flies *= Math.Exp(-2.6 * dt);
                o.Flies.Y -= Pull * dt;
                o.At += o.Flies * dt;
                o.At.Z -= o.Along * dt;
                if (o.At.Y < o.Low && o.Flies.Y < 0)
                {
                    o.At.Y = o.Low;
                    o.Flies.Y *= -0.4;
                }
                pen.Needle(o.At - o.Flies * 0.06, o.At, o.Wide, o.Color, Math.Min(1, o.Left / o.Lasts * 1.8));
            }
        }
    }
}
