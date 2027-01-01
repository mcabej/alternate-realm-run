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
            var copy = new Figure
            {
                Who = was.Who,
                Role = was.Role,
                Size = was.Size,
                Body = was.Body,
                Left = was.Left,
                Right = was.Right,
                Long = was.Long,
                Floor = was.Floor,
                Tint = was.Tint,
                Tinted = was.Tinted * 0.4,
            }; // the same Who, so he falls from however he stood
            fallen.Add(
                new Fallen
                {
                    Was = copy,
                    Vx = vx,
                    Vy = vy,
                    Vd = vd,
                    T = time,
                    All = time,
                }
            );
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
                var p = Enter(w.Who, w.Role, Mat.Of(f.X, f.Y, -f.D, 0, 0, 0, 1, 1, 1) * w.Body, w.Size);
                Play(p, Clip.Fall, 0.12 + (f.All - f.T) * 1.3, 0.1);
                p.Left = w.Left;
                p.Right = w.Right;
                p.Long = w.Long;
                p.Tint = w.Tint;
                p.Tinted = w.Tinted;
                p.Gone = gone;
                p.Floor = w.Floor;
                p.Aloft = true;
            }
        }
    }
}
