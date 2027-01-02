using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Those who fall on the run: thrown on their backs, then they crumble into light.</summary>
    sealed class FallenMobs
    {
        sealed class Fallen
        {
            public Figure Was;
            public Vec From; // where he stood
            public bool Flew; // he comes down first, and crumbles where he lands
            public Drop Drop;
            public double X,
                D,
                Vx,
                Vd,
                T,
                All,
                Falling; // T: seconds until he is gone. Falling: seconds he was on his way down, which do not count for that
        }

        readonly Cast cast;
        readonly Debris debris;
        readonly List<Fallen> fallen = new List<Fallen>();

        public FallenMobs(Cast cast, Debris debris)
        {
            this.cast = cast;
            this.debris = debris;
        }

        public void Clear() => fallen.Clear();

        public void Seen(Run s, GameEvent e)
        {
            if (e.Kind != EventKind.Cut)
                return;
            Fell(e.Mob, (e.X - s.You.X) * 1.6 + (e.X < s.You.X ? -1.2 : 1.2), 4.5, s.You.Speed * 0.75, 0.75);
            if (e.Flag) // sparks, if you caught him mid-swing
                debris.Chips(6, e.X, e.Y, s.You.D + (e.Z - s.You.D), Palette.White, 6, 0.18);
        }

        // He goes down from however he was seen a moment ago. vx, vy, vd: which way he is thrown, and one that flies only drops
        void Fell(Mob who, double vx, double vy, double vd, double time)
        {
            var was = cast.Figures.Find(f => f.Who == who);
            if (was == null)
                return;
            var from = was.Body.Apply(0, 0, 0);
            bool flew = who.Flies > 0;
            fallen.Add(
                new Fallen
                {
                    Was = Lying(was),
                    From = from,
                    Flew = flew,
                    Drop = new Drop(from.Y, flew ? 0 : vy),
                    Vx = vx,
                    Vd = vd,
                    T = time,
                    All = time,
                }
            );
        }

        // The same Who, so he falls from however he stood
        static Figure Lying(Figure was)
        {
            var f = was.Copy();
            f.Tinted *= 0.4;
            return f;
        }

        public void Draw(Run s)
        {
            double dt = cast.Time.Tick;
            foreach (var f in fallen)
                if (f.Flew && !f.Drop.Over)
                    f.Falling += dt;
                else
                    f.T -= dt;
            fallen.RemoveAll(f => f.T <= 0);
            foreach (var f in fallen)
            {
                double x = f.X,
                    d = f.D;
                f.X += f.Vx * dt;
                f.D += f.Vd * dt;
                bool fell = !f.Drop.Over;
                f.Drop.Step(Passed(s, f, x, d), dt);
                if (f.Flew && f.Drop.Over)
                {
                    f.Vx *= Math.Exp(-7 * dt);
                    f.Vd *= Math.Exp(-7 * dt);
                    if (fell && f.Drop.Floor > Course.Bottomless)
                        debris.Dust(f.From.X + f.X, f.Drop.Height, -f.From.Z + f.D, 6);
                }
                double gone = Clamp(1.25 - f.T / f.All * 1.25, 0, 1);
                var w = f.Was;
                var tumble = w.Role.Tumble;
                var p = cast.Enter(w.Who, w.Role, Mat.Of(f.X, f.Drop.Moved, -f.D, 0, 0, 0, 1, 1, 1) * w.Body, w.Size);
                p.Follow(w);
                if (f.Flew)
                    p.Floor = f.Drop.Floor;
                p.Play(tumble.Clip, tumble.After(f.All - f.T + f.Falling), 0.1);
                p.Gone = gone;
                p.Aloft = p.Beaten = true;
            }
        }

        // The floors on his way from x, d to where he is now
        static IEnumerable<double> Passed(Run s, Fallen f, double x, double d)
        {
            double spots = Math.Max(1, Math.Ceiling(Hypot(f.X - x, f.D - d) / Drop.Apart));
            for (int n = 1; n <= spots; n++)
                yield return Under(s, f, Lerp(x, f.X, n / spots), Lerp(d, f.D, n / spots));
        }

        // How high it is under him when he has come so far. Whoever walked stays as high as he stood
        static double Under(Run s, Fallen f, double x, double d)
        {
            x += f.From.X;
            return Edges.Past(s.Realm, x) ? Course.Bottomless
                : f.Flew ? s.Course.FloorWithin(x, -f.From.Z + d)
                : f.From.Y;
        }
    }
}
