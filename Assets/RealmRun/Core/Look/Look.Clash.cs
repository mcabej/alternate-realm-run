using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The moment two blades meet, and the warnings before a blow.</summary>
    public sealed partial class Look
    {
        // ---------- The moment two blades meet ----------
        double sparkAlong; // how fast it goes down the hall, to keep up with you on the run

        internal void Ring(bool good, double along)
        {
            sparkOn = true;
            sparkAge = 0;
            sparkBig = good;
            sparkAt = clashAt;
            sparkAlong = along;
            punch = Math.Max(punch, good ? 0.2 : 0.12);
            Shake(good ? 0.16 : 0.08);
            for (int i = 0; i < (good ? 18 : 9); i++)
            {
                double w = 0.06 + random() * 0.07;
                bits.Add(
                    new Bit
                    {
                        X = clashAt.X,
                        Y = clashAt.Y,
                        D = -clashAt.Z,
                        W = w,
                        H = w,
                        L = w * 2.5,
                        Color = good && i % 2 == 0 ? Palette.Gold : Palette.White,
                        Part = Parts.Gem,
                        Vx = Off(9) - clashHand * 2,
                        Vy = 1.5 + random() * 5,
                        Vd = along * 0.8 + Off(7),
                        Vr = Off(24),
                        T = 0.25 + random() * 0.25,
                    }
                );
            }
        }

        void DrawSpark(double dt, double live)
        {
            if (!sparkOn)
                return;
            double t = sparkAge / (sparkBig ? 0.3 : 0.2);
            sparkAge += dt;
            if (t >= 1)
            {
                sparkOn = false;
                return;
            }
            sparkAt.Z -= sparkAlong * live;
            Pen.Home();
            double r = (sparkBig ? 2.9 : 1.8) * (0.7 + 0.3 * t);
            Pen.Put(Parts.Burst, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.1, r, r, 1, 0, 0, sparkAt.X, sparkBig ? 0xffd24a : 0xbfe8ff, t);
            if (t < 0.4)
            {
                double g = (sparkBig ? 1.9 : 1.2) * (1 - t * 2);
                Pen.Put(Parts.Glint, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.14, g, g, 1, 0, 0, 0.5, 0xffffff, 1);
            }
        }

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15;
            Pen.Put(Parts.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1));
        }

        /// <summary>Metres in front of you that a wave still is, this many seconds before it lands.</summary>
        internal static double WaveAt(double left) => Lerp(0.75, AwayAt - 1, left / WaveTime);

        /// <summary>A wave on its way down the hall, once it has left his hands. height: metres off the floor.</summary>
        internal void Wave(double height, double d, double left, int color)
        {
            if (left < WaveTime)
                Pen.Put(Parts.Wave, 0, height, -(d + WaveAt(left)), Edges.Room * 2, 1, 1, 0, 0, 0, color, 1);
        }

        // Everything he sends down the hall in this attack
        void DrawComing(Attack a, double d)
        {
            double left = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                if (j > a.Index)
                    left += a.Blows[j].After;
                // you have sent that one back
                if (j == a.Index && a.Parried)
                    continue;
                a.Blows[j].Kind.Look.Come(this, a, d, left);
            }
        }

        void Ring(int color, double x, double y, double d, double r, double t) =>
            Pen.Put(Parts.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);

        // The beat: a ring closing on him. Flick when it meets the inner one
        void DrawBeat(Run s, Combo c, double x, double y, double d)
        {
            Ring(Palette.White, x, y, d, 0.85, 0.07);
            if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat)
                Ring(
                    Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : 0x39c6ff,
                    x,
                    y,
                    d,
                    0.85 + Math.Max(0, BeatTime - c.Time) * 2.6,
                    0.09
                );
        }
    }
}
