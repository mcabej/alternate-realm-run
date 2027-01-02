using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The camera: high behind you on the run, down behind your shoulder in a fight. It feels what happens, and nobody leaves the picture.</summary>
    sealed class CameraWork
    {
        readonly Luck luck;
        Shot shot;
        double shake,
            punch, // seconds left of each
            lift,
            wide,
            near,
            orbit,
            look,
            tilt,
            dipped,
            aside,
            away;

        public CameraWork(Luck luck) => this.luck = luck;

        public Knock Knock { get; } = new Knock();

        public Shot Shot => shot;

        /// <summary>How wide the screen is for its height.</summary>
        public double Aspect { get; set; } = 0.5;

        public void Clear()
        {
            shake = punch = lift = near = orbit = look = tilt = aside = away = 0;
            Knock.Clear();
        }

        /// <summary>It shakes for at least this long.</summary>
        public void Shake(double seconds) => shake = Math.Max(shake, seconds);

        /// <summary>In a fight it goes in close for at least this long.</summary>
        public void Punch(double seconds) => punch = Math.Max(punch, seconds);

        public void Seen(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Fight when e.Number > 5:
                    shake = 0.2;
                    punch = 0.2;
                    break;
                case EventKind.Hurt:
                    shake = 0.35;
                    break;
                case EventKind.Hit when e.Flag:
                    Punch(0.06);
                    break;
                case EventKind.Slash:
                    punch = 0.1;
                    break;
                case EventKind.Clash:
                    punch = 0.16;
                    Shake(0.18);
                    break;
                case EventKind.Stage:
                    shake = 0.4;
                    punch = 0.15;
                    break;
                case EventKind.Break:
                    punch = 0.2;
                    break;
                case EventKind.Combo when e.Combo != null:
                    Shake(0.18);
                    break;
                case EventKind.Kill when e.Foe.Body.Downfall.Heavy:
                    Shake(0.3);
                    break;
            }
        }

        /// <summary>A new frame: what shook it before this one dies down.</summary>
        public void Settle(double dt)
        {
            punch = Math.Max(0, punch - dt);
            shake = Math.Max(0, shake - dt);
        }

        /// <summary>Goes where it should be by now.</summary>
        public void Follow(Run s, HeroLook hero, double dt)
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
            double jx = luck.Off(jitter),
                jy = luck.Off(jitter);
            var eye = new Vec(
                Lerp(side, s.You.X * 0.25 + orbit, near) + jx,
                Lerp(6.9 + lift, 4.2 - push * 0.4, near) + jy,
                -(s.You.D - Lerp(7, 5.3 - push, near))
            );
            var at = new Vec(Lerp(side * 1.05, look, near), Lerp(0.6 + lift * 0.8, 0.8, near), -(s.You.D + Lerp(6.6, 2.2, near)));
            shot.Position = eye;
            shot.Back = (eye - at).Normal;
            shot.Right = Vec.Cross(new Vec(0, 1, 0), shot.Back).Normal;
            shot.Up = Vec.Cross(shot.Back, shot.Right);
            shot.Fov = Lerp(70 + wide * 12, 63, near);
            dipped = Ease(dipped, hero.Dip + (s.You.SlideLeft > 0 && s.Mode == Mode.Run ? 0.55 : 0), 16, dt);
            tilt = Ease(tilt, Clamp(hero.Drift * -0.0045, -0.06, 0.06), 9, dt);
            shot.Position.Y -= dipped;
            shot.Fov += dipped * 5 - Knock.Zoom;
            double cos = Math.Cos(tilt + Knock.Roll),
                sin = Math.Sin(tilt + Knock.Roll);
            var right = shot.Right;
            shot.Right = right * cos + shot.Up * sin;
            shot.Up = shot.Up * cos - right * sin;
            KeepIn(s, hero, dt);
        }

        // Nobody leaves the picture. Moves the camera sideways and back by the least that fits everyone
        double lowest,
            highest,
            tightest;

        void Fit(double x, double y, double d, double edge) // edge: how close to the side of the screen it may get
        {
            var v = new Vec(x, y, -d) - shot.Position;
            double across = Vec.Dot(v, shot.Right),
                w = -Vec.Dot(v, shot.Back) * edge * Math.Tan(shot.Fov * Math.PI / 360) * Aspect;
            lowest = Math.Max(lowest, across - w);
            highest = Math.Min(highest, across + w);
            tightest = Math.Min(tightest, edge);
        }

        void FitHero(Run s, HeroLook hero)
        {
            lowest = -1e9;
            highest = 1e9;
            tightest = 1;
            var (x, d) = hero.Place(s);
            for (int q = -1; q < 2; q += 2)
            {
                Fit(x + q * 0.65, s.You.Y + 0.1, d, 0.88);
                Fit(x + q * 0.65, s.You.Y + 1.8, d, 0.88);
            }
        }

        double Squeeze(out double back)
        {
            double t = Math.Tan(shot.Fov * Math.PI / 360) * Aspect;
            back = Math.Max(0, (lowest - highest) / (2 * tightest * t));
            return Clamp(0, lowest - tightest * t * back, highest + tightest * t * back);
        }

        void KeepIn(Run s, HeroLook hero, double dt)
        {
            double x = 0,
                back = 0;
            var f = s.Fight;
            if (f != null)
            {
                FitHero(s, hero);
                foreach (var e in f.Foes)
                    if (!e.Dead && e.Z < 6 && (f.Combo == null || f.Combo.Foe == e))
                        Fit(e.X, 1, s.You.D + e.Z, 0.86);
                x = Squeeze(out back);
            }
            aside = Ease(aside, x, 9, dt);
            away = Ease(away, back, 6, dt);
            shot.Position += shot.Right * aside;
            shot.Position += shot.Back * away;
            shot.Position += shot.Right * Knock.Side;
            shot.Position += shot.Up * Knock.Up;
            FitHero(s, hero);
            shot.Position += shot.Right * Squeeze(out _); // this one is exact: you are never cut off, even mid-move
        }
    }
}
