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

        void Ring(bool good, double along)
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
                        Part = Part.Gem,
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
            Pen.Put(Part.Burst, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.1, r, r, 1, 0, 0, sparkAt.X, sparkBig ? 0xffd24a : 0xbfe8ff, t);
            if (t < 0.4)
            {
                double g = (sparkBig ? 1.9 : 1.2) * (1 - t * 2);
                Pen.Put(Part.Glint, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.14, g, g, 1, 0, 0, 0.5, 0xffffff, 1);
            }
        }

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15;
            Pen.Put(Part.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1));
            Pen.Box(Palette.Abyss, x, y, -d, w + 0.06, h + 0.06, 0.02);
            if (part > 0)
                Pen.Box(color, x - w * (1 - part) / 2, y, -d + 0.03, w * part, h, 0.02);
        }

        // Red blows show where they will pass, pale first and then red
        static double HeightOf(BlowKind k) =>
            k == BlowKind.Low ? 0.28
            : k == BlowKind.Cut ? 1.05
            : 1.62;

        void DrawWaves(Attack a, double d)
        {
            double t = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var w = a.Blows[j];
                if (j > a.Index)
                    t += w.After;
                // you have sent that one back
                if (j == a.Index && a.Parried)
                    continue;
                if (w.Kind == BlowKind.Slam)
                {
                    if (t < 1.25)
                    {
                        double g = Clamp(1 - t / 1.25, 0, 1);
                        Flat(Part.Strip, a.Aim, 0.05, d + 0.9, 2.1, 3.4, Palette.Pale, 0.7);
                        Flat(Part.Strip, a.Aim, 0.065, d + 0.9, 2.1 * g, 3.4 * g, Palette.Red);
                        Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.9), 2.1, 0.03, 3.4);
                        Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 0.9), 2.1 * g, 0.03, 3.4 * g);
                    }
                }
                else if (t < WaveTime)
                {
                    double z = Lerp(0.75, AwayAt - 1, t / WaveTime);
                    Pen.Put(
                        Part.Wave,
                        0,
                        HeightOf(w.Kind),
                        -(d + z),
                        Edges.Room * 2,
                        1.0,
                        1,
                        0,
                        0,
                        0,
                        w.Kind == BlowKind.Cut ? 0xe6f4ff : 0xff2a1c,
                        1
                    );
                    if (w.Kind == BlowKind.Low)
                        Flat(Part.Wave, 0, 0.04, d + z, Edges.Room * 2, 1.2, 0xff5a4a, 0.5);
                    Pen.Box(
                        w.Kind == BlowKind.Cut ? Palette.White : Palette.Red,
                        0,
                        HeightOf(w.Kind),
                        -(d + z),
                        Edges.Room * 2,
                        0.34,
                        0.24
                    );
                    if (w.Kind == BlowKind.Low)
                        Pen.Box(Palette.Pale, 0, 0.02, -(d + z), Edges.Room * 2, 0.02, 0.7);
                }
            }
        }

        void DrawWarning(Attack a, Blow b, double d, bool on, double go)
        {
            if (b.Kind == BlowKind.Slam)
            {
                double g = Clamp(a.Time / b.After, 0, 1);
                Flat(Part.Strip, a.Aim, 0.05, d + 0.4, 1.9, 3.6, Palette.Pale, 0.7);
                if (g > 0.01)
                    Flat(Part.Strip, a.Aim, 0.065, d + 2.2 - 1.8 * g, 1.9, 3.6 * g, Palette.Red);
                Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.4), 1.9, 0.03, 3.6);
                Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 2.2 - 1.8 * g), 1.9, 0.03, 3.6 * g);
                return;
            }
            double w = Edges.Room * 2 * (on ? Clamp(go * 1.5 + 0.15, 0, 1) : 1);
            Pen.Put(
                Part.Wave,
                on ? -Edges.Room + w / 2 : 0,
                HeightOf(b.Kind),
                -(d + 0.75),
                w,
                on ? 1.1 : 0.34,
                1,
                0,
                0,
                0,
                on ? 0xff2a1c : 0xff8a7c,
                on ? 1 : 0.55
            );
            Pen.Box(on ? Palette.Red : Palette.Pale, on ? -Edges.Room + w / 2 : 0, HeightOf(b.Kind), -(d + 0.75), w, on ? 0.3 : 0.07, 0.1);
        }

        void Ring(int color, double x, double y, double d, double r, double t) =>
            Pen.Put(Part.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);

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
            Square(Palette.White, x, y, d, 0.85, 0.07);
            if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat)
                Square(
                    Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : Palette.Hero,
                    x,
                    y,
                    d,
                    0.85 + Math.Max(0, BeatTime - c.Time) * 2.6,
                    0.09
                );
        }

        void Square(int color, double x, double y, double d, double r, double t)
        {
            for (int q = -1; q < 2; q += 2)
            {
                Pen.Box(color, x + q * r, y, -d + 0.75, t, r * 2 + t, 0.04);
                Pen.Box(color, x, y + q * r, -d + 0.75, r * 2 + t, t, 0.04);
            }
        }
    }
}
