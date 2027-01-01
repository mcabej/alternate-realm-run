using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The camera: high behind him on the run, down behind his shoulder in a fight.</summary>
    public sealed partial class Look
    {
        // ---------- The camera: high behind him on the run, down behind his shoulder in a fight ----------
        void MoveCamera(Run s, double dt)
        {
            lift += (Math.Max(0, s.You.Y) * 0.45 - lift) * Math.Min(1, dt * 6);
            double fast = s.Mode == Mode.Run ? Clamp((s.You.Speed - 14) / 16, 0, 1) : 0;
            wide += (fast - wide) * Math.Min(1, dt * 3);
            near += ((s.Fight != null || s.Mode == Mode.Win ? 1 : 0) - near) * Math.Min(1, dt * 5);
            double jitter = shake * 0.6,
                side = s.You.X * 0.7,
                push = punch * 3;
            var c = s.Fight?.Combo;
            look = Ease(look, c != null ? c.Foe.X * 0.6 : s.You.X * 0.2, 11, dt);
            orbit +=
                (
                    (
                        c != null
                            ? c.Foe.X + s.You.X > 0.5
                                ? -2.3
                                : 2.3
                            : 0.3
                    ) - orbit
                ) * Math.Min(1, dt * 7);
            double jx = Off(jitter),
                jy = Off(jitter);
            var eye = new Vec(
                Lerp(side, s.You.X * 0.25 + orbit, near) + jx,
                Lerp(6.9 + lift, 4.2 - push * 0.4, near) + jy,
                -(s.You.D - Lerp(7, 5.3 - push, near))
            );
            var at = new Vec(Lerp(side * 1.05, look, near), Lerp(0.6 + lift * 0.8, 0.8, near), -(s.You.D + Lerp(6.6, 2.2, near)));
            Shot.Position = eye;
            Shot.Back = (eye - at).Normal;
            Shot.Right = Vec.Cross(new Vec(0, 1, 0), Shot.Back).Normal;
            Shot.Up = Vec.Cross(Shot.Back, Shot.Right);
            Shot.Fov = Lerp(70 + wide * 12, 63, near);
            if (me != null)
            {
                double sink =
                    (me.Land > 0 ? Math.Sin(me.Land / 0.2 * Math.PI) * me.Hard * 0.3 : 0)
                    + (s.You.SlideLeft > 0 && s.Mode == Mode.Run ? 0.55 : 0);
                dipped = Ease(dipped, sink, 16, dt);
                tilt = Ease(tilt, Clamp(me.Vx * -0.0045, -0.06, 0.06), 9, dt);
                Shot.Position.Y -= dipped;
                Shot.Fov += dipped * 5;
                double cos = Math.Cos(tilt),
                    sin = Math.Sin(tilt);
                var right = Shot.Right;
                Shot.Right = right * cos + Shot.Up * sin;
                Shot.Up = Shot.Up * cos - right * sin;
            }
            KeepIn(s, dt);
        }

        // Nobody leaves the picture. Moves the camera sideways and back by the least that fits everyone
        double lowest,
            highest,
            tightest;

        void Fit(double x, double y, double d, double edge) // edge: how close to the side of the screen it may get
        {
            var v = new Vec(x, y, -d) - Shot.Position;
            double across = Vec.Dot(v, Shot.Right),
                w = -Vec.Dot(v, Shot.Back) * edge * Math.Tan(Shot.Fov * Math.PI / 360) * Aspect;
            lowest = Math.Max(lowest, across - w);
            highest = Math.Min(highest, across + w);
            tightest = Math.Min(tightest, edge);
        }

        void FitHero(Run s)
        {
            lowest = -1e9;
            highest = 1e9;
            tightest = 1;
            double x = s.You.X + (me != null ? me.Ox : 0),
                d = s.You.D + (me != null ? me.Oz : 0);
            for (int q = -1; q < 2; q += 2)
            {
                Fit(x + q * 0.65, s.You.Y + 0.1, d, 0.88);
                Fit(x + q * 0.65, s.You.Y + 1.8, d, 0.88);
            }
        }

        double Squeeze(out double back)
        {
            double t = Math.Tan(Shot.Fov * Math.PI / 360) * Aspect;
            back = Math.Max(0, (lowest - highest) / (2 * tightest * t));
            return Clamp(0, lowest - tightest * t * back, highest + tightest * t * back);
        }

        void KeepIn(Run s, double dt)
        {
            double x = 0,
                back = 0;
            var f = s.Fight;
            if (f != null)
            {
                FitHero(s);
                foreach (var e in f.Foes)
                    if (!e.Dead && e.Z < 6 && (f.Combo == null || f.Combo.Foe == e))
                        Fit(e.X, 1, s.You.D + e.Z, 0.86);
                x = Squeeze(out back);
            }
            aside = Ease(aside, x, 9, dt);
            away = Ease(away, back, 6, dt);
            Shot.Position += Shot.Right * aside;
            Shot.Position += Shot.Back * away;
            FitHero(s);
            Shot.Position += Shot.Right * Squeeze(out _); // this one is exact: you are never cut off, even mid-move
        }
    }
}
