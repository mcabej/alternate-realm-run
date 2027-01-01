using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Those who fall on the run: thrown on their backs, then they crumble into light.</summary>
    public sealed partial class Look
    {
        // ---------- Those who fall: thrown on their backs, then they crumble into light ----------
        sealed class Fallen
        {
            public Figure Was;
            public double X,
                Y,
                D,
                Vx,
                Vy,
                Vd,
                T,
                All;
        }

        readonly List<Fallen> fallen = new List<Fallen>();

        // Whoever stood there a moment ago goes down
        void Fell(double x, double d, double vx, double vy, double vd, double time)
        {
            Figure was = null;
            double near = 1.6;
            foreach (var f in Cast)
            {
                if (f.Away || f.Gone > 0)
                    continue;
                var at = f.Body.Apply(0, 0.8, 0);
                double n = Hypot(at.X - x, at.Z + d);
                if (n < near)
                {
                    near = n;
                    was = f;
                }
            }
            if (was == null)
                return;
            fallen.Add(
                new Fallen
                {
                    Was = Lying(was),
                    Vx = vx,
                    Vy = vy,
                    Vd = vd,
                    T = time,
                    All = time,
                }
            );
        }

        // The same Who, so he falls from however he stood
        static Figure Lying(Figure was)
        {
            Figure f = was is Person ? new Person() : new Figure();
            f.Who = was.Who;
            f.Role = was.Role;
            f.Size = was.Size;
            f.Body = was.Body;
            f.Follow(was);
            f.Tinted *= 0.4;
            return f;
        }

        void DrawCrumbling(double dt)
        {
            fallen.RemoveAll(f => (f.T -= dt) <= 0);
            foreach (var f in fallen)
            {
                f.Vy -= 16 * dt;
                f.X += f.Vx * dt;
                f.Y = Math.Max(0, f.Y + f.Vy * dt);
                f.D += f.Vd * dt;
                double gone = Clamp(1.25 - f.T / f.All * 1.25, 0, 1);
                var w = f.Was;
                var tumble = w.Role.Tumble;
                var p = Enter(w.Who, w.Role, Mat.Of(f.X, f.Y, -f.D, 0, 0, 0, 1, 1, 1) * w.Body, w.Size);
                p.Follow(w);
                p.Play(tumble.Clip, tumble.After(f.All - f.T), 0.1);
                p.Gone = gone;
                p.Aloft = true;
            }
        }
    }
}
