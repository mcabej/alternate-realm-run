using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Where the camera is this frame, in the same space as the Pen. Back points from the scene to the camera.</summary>
    public struct Shot
    {
        public Vec Position,
            Right,
            Up,
            Back;
        public double Fov;
    }

    /// <summary>
    /// Turns a Run into models, figures and a camera. Nothing in the rules knows about it. This file puts a frame together, and the Look
    /// files beside it each do one part. The hall's grey boxes from the prototype are still laid out, but only as unseen stand-ins.
    /// Prototype/parity compares the rules and the words, not the drawing.
    /// </summary>
    public sealed partial class Look
    {
        public const double ViewDistance = 78,
            FogStart = 38;
        const double Behind = 9;

        public readonly Pen Pen = new Pen();
        public Shot Shot;
        public double Aspect = 0.5;
        readonly Func<double> random; // cosmetic only, so it never touches the run's own chance

        public Look(Func<double> random = null)
        {
            this.random = random ?? new Random().NextDouble;
        }

        sealed class Bit
        {
            public double X,
                Y,
                D,
                W,
                H,
                L,
                Vx,
                Vy,
                Vd,
                R,
                Vr,
                T,
                Low;
            public int Color;
            public Part Part;
        }

        List<Bit> bits = new List<Bit>();

        /// <summary>Steps taken, two to each whole number, so a foot lands at every half.</summary>
        public double Steps => phase;
        double phase,
            hook,
            shake,
            lift,
            wide,
            near,
            orbit,
            punch,
            tilt,
            dipped,
            aside,
            away,
            look,
            tick,
            beat; // beat: seconds in this frame. tick: the same, but nothing while a blow lands and everyone holds still
        Vec hookAt,
            sparkAt;
        bool sparkOn,
            sparkBig;
        double sparkAge;

        public void Clear()
        {
            bits.Clear();
            fallen.Clear();
            hook = shake = lift = near = orbit = punch = tilt = aside = away = look = 0;
            sparkOn = false;
            me = null;
            stances.Clear();
            crowd.Clear();
        }

        // The rules let his middle reach HalfWidth. The walls stand further out, so all of him fits. Anything that reaches HalfWidth is drawn up to the wall
        const double Spare = 0.7;
        public const double Room = HalfWidth + Spare;

        internal static double ToWall(double x) => Math.Abs(x) > HalfWidth - 0.01 ? Math.Sign(x) * Room : x;

        internal static void Sides(double from, double to, out double w, out double x)
        {
            double m = ToWall(from),
                n = ToWall(to);
            w = n - m;
            x = (m + n) / 2;
        }

        // ---------- One frame ----------
        /// <summary>pace: how fast the game is going, so the bodies slow down along with the rules.</summary>
        public void Draw(Run s, double dt, double pace = 1)
        {
            Pen.Clear();
            Pen.Plain = true;
            used = 0;
            Cast.Clear();
            beat = dt * pace;
            double live = tick = s.Moment.Freeze > 0 && s.Active ? 0 : beat; // the bodies hold still for the moment a blow lands
            hook = Math.Max(0, hook - dt);
            punch = Math.Max(0, punch - dt);
            shake = Math.Max(0, shake - dt);
            Hall(s);
            for (int n = s.Course.First; n < s.Course.Items.Count; n++)
            {
                var i = s.Course.Items[n];
                if (i.D - s.You.D > ViewDistance)
                    break;
                if (!i.Done && i.D + i.Len > s.You.D - Behind)
                    Thing(s, i);
            }
            if (s.Fight != null)
            {
                Pen.Home();
                Circle(s, s.You.D, s.Fight.Foes.Exists(q => q.Kind == FoeKind.King));
                Pen.Box(Palette.Line, 0, 0.012, -(s.You.D + 1.6), Room * 2, 0.02, 8);
                foreach (var e in s.Fight.Foes)
                    DrawFoe(s, s.Fight, e, s.You.D);
            }
            DrawTheFallen();
            DrawSpark(dt, live);
            DrawHero(s, live);
            DrawCrumbling(live);
            bits.RemoveAll(b => (b.T -= live) <= 0);
            foreach (var b in bits)
            {
                b.X = Clamp(b.X + b.Vx * live, -Room + 0.3, Room - 0.3);
                b.Vy -= 20 * live;
                b.Y = Math.Max(b.Low != 0 ? b.Low : 0.2, b.Y + b.Vy * live);
                b.D += b.Vd * live;
                b.R += b.Vr * live;
                Pen.At(b.X, b.Y, b.D, b.R, b.R * 0.5, b.R * 0.7);
                double k = Math.Min(1, b.T * 4);
                Pen.Box(b.Color, 0, 0, 0, b.W * k, b.H * k, b.L * k);
                if (b.Part == Part.Puff)
                    Pen.Put(Part.Puff, 0, 0, 0, b.W * 4, b.H * 4, 1, 0, 0, 0, 0xd8dcec, k * 0.55);
                else if (b.Part != Part.None)
                    Pen.Put(b.Part, 0, 0, 0, b.W * k * 0.8, b.H * k * 0.8, b.L * k * 0.8, 0, 0, 0, Light(b.Color), 0.4);
            }
            MoveCamera(s, dt);
        }

        static int Light(int color) =>
            color == Palette.Man || color == Palette.Plate ? 0xa97cff
            : color == Palette.White ? 0xc8f0ff
            : color; // what comes off the shadow folk is violet
    }
}
