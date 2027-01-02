using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What flies about when something happens: dust, sparks, pieces.</summary>
    sealed class Debris
    {
        readonly Luck luck;
        readonly List<Bit> bits = new List<Bit>();

        public Debris(Luck luck) => this.luck = luck;

        public void Clear() => bits.Clear();

        public void Throw(Bit bit) => bits.Add(bit);

        /// <summary>n puffs off a floor that is y high, d metres down the hall. up, back: how fast they go that way.</summary>
        public void Dust(double x, double y, double d, int n, double up = 2, double back = 0, double size = 0.13)
        {
            for (int i = 0; i < n; i++)
            {
                double w = size * (0.6 + luck.Next() * 0.8);
                Throw(
                    new Bit
                    {
                        X = x + luck.Off(0.4),
                        Y = y + 0.08,
                        Low = y + w / 2,
                        D = d + luck.Off(0.3),
                        W = w,
                        H = w,
                        L = w,
                        Color = Palette.Dust,
                        Part = Parts.Puff,
                        Vx = luck.Off(5),
                        Vy = luck.Next() * up,
                        Vd = back + luck.Off(3),
                        R = luck.Next(),
                        Vr = 5,
                        T = 0.25 + luck.Next() * 0.2,
                    }
                );
            }
        }

        /// <summary>What rolls or drags throws up one puff about so many times a second, and none while everything holds still.</summary>
        public void Trail(double x, double y, double d, double aSecond, double tick, double up, double back, double size)
        {
            if (luck.Next() < tick * aSecond)
                Dust(x, y, d, 1, up, back, size);
        }

        /// <summary>The stones that hung in the air over it are thrown aside.</summary>
        public void Scatter(double x, double d, double wide, double far, int n)
        {
            for (int i = 0; i < n; i++)
            {
                double w = 0.1 + luck.Next() * 0.22,
                    across = luck.Off(1),
                    along = luck.Off(1);
                Throw(
                    new Bit
                    {
                        X = x + across * wide,
                        Y = 0.3 + luck.Next() * 0.6,
                        Low = w / 3,
                        D = d + along * far,
                        W = w,
                        H = w * 0.7,
                        L = w,
                        Color = Eclipse.Stone,
                        Part = Parts.Rubble,
                        Vx = across * 9,
                        Vy = 1.5 + luck.Next() * 4.5,
                        Vd = along * 7,
                        R = luck.Next() * 6,
                        Vr = luck.Off(20),
                        T = 0.4 + luck.Next() * 0.35,
                    }
                );
            }
        }

        /// <summary>Dust that is driven out all round, along the floor.</summary>
        public void Blast(double x, double y, double d, int n, double fast, double size)
        {
            for (int i = 0; i < n; i++)
            {
                double round = (i + luck.Next()) / n * Math.PI * 2,
                    w = size * (0.7 + luck.Next() * 0.7);
                Throw(
                    new Bit
                    {
                        X = x + Math.Cos(round) * 0.6,
                        Y = y + 0.15,
                        Low = y + w / 2,
                        D = d + Math.Sin(round) * 0.6,
                        W = w,
                        H = w,
                        L = w,
                        Color = Palette.Dust,
                        Part = Parts.Puff,
                        Vx = Math.Cos(round) * fast,
                        Vy = luck.Next() * 2.5,
                        Vd = Math.Sin(round) * fast,
                        R = luck.Next(),
                        Vr = 4,
                        T = 0.35 + luck.Next() * 0.25,
                    }
                );
            }
        }

        /// <summary>n pieces that break off somebody and fly the way the blade went. along: how fast they are carried down the hall.</summary>
        public void Splinters(int n, Vec at, Vec way, double fast, double along, int color)
        {
            for (int i = 0; i < n; i++)
            {
                double w = 0.05 + luck.Next() * 0.12,
                    speed = fast * (0.4 + luck.Next() * 0.8);
                Throw(
                    new Bit
                    {
                        X = at.X + luck.Off(0.5),
                        Y = at.Y + luck.Off(0.7),
                        D = -at.Z,
                        W = w,
                        H = w * 0.6,
                        L = w,
                        Color = color,
                        Part = Parts.Rubble,
                        Vx = way.X * speed + luck.Off(fast * 0.7),
                        Vy = 2 + Math.Max(0, way.Y) * speed + luck.Next() * 4,
                        Vd = along + luck.Off(fast * 0.6),
                        R = luck.Next() * 6,
                        Vr = luck.Off(26),
                        T = 0.4 + luck.Next() * 0.35,
                    }
                );
            }
        }

        /// <summary>n chips off somebody who stands at this spot, d metres down the hall.</summary>
        public void Chips(int n, double x, double y, double d, int color, double up, double w = 0.16)
        {
            for (int i = 0; i < n; i++)
                Throw(
                    new Bit
                    {
                        X = x + luck.Off(0.5),
                        Y = y + 1.2 + luck.Next() * 0.5,
                        D = d - 0.3,
                        W = w,
                        H = w,
                        L = w,
                        Color = color,
                        Part = Parts.Gem,
                        Vx = luck.Off(9),
                        Vy = up * luck.Next() + 1,
                        Vd = luck.Off(6),
                        Vr = luck.Off(20),
                        T = 0.35 + luck.Next() * 0.25,
                    }
                );
        }

        public void Draw(Pen pen, Realm realm, double dt)
        {
            bits.RemoveAll(b => (b.T -= dt) <= 0);
            foreach (var b in bits)
            {
                b.X += b.Vx * dt;
                if (realm.Walled)
                    b.X = Edges.Within(b.X);
                double low =
                    Edges.Past(realm, b.X) ? Course.Bottomless
                    : b.Low != 0 ? b.Low
                    : 0.2;
                b.Vy -= 20 * dt;
                b.Y = Math.Max(low, b.Y + b.Vy * dt);
                b.D += b.Vd * dt;
                b.R += b.Vr * dt;
                pen.At(b.X, b.Y, b.D, b.R, b.R * 0.5, b.R * 0.7);
                double k = Math.Min(1, b.T * 4);
                if (b.Part == Parts.Puff)
                    pen.Put(Parts.Puff, 0, 0, 0, b.W * 4, b.H * 4, 1, 0, 0, 0, 0xd8dcec, k * 0.55);
                else
                    pen.Put(b.Part, 0, 0, 0, b.W * k * 0.8, b.H * k * 0.8, b.L * k * 0.8, 0, 0, 0, Light(b.Color), 0.4);
            }
        }

        static int Light(int color) =>
            color == Palette.Man || color == Palette.Plate ? 0xa97cff
            : color == Palette.White ? 0xc8f0ff
            : color; // what comes off the shadow folk is violet
    }
}
