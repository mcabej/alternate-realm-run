using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What is drawn around a foe to tell you something about him: whom you aim at, whose blow comes, how he holds up. Places are in metres across the hall, up, and down it.</summary>
    sealed class FoeMarks
    {
        const double glint = 1.1;

        readonly Pen pen;

        public FoeMarks(Pen pen) => this.pen = pen;

        /// <summary>The mark on the floor that a fight is fought on.</summary>
        public void Circle(double d, bool boss)
        {
            pen.Home();
            pen.Flat(Parts.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
        }

        /// <summary>Your next cut is for him.</summary>
        public void Aimed(double x, double d, double size)
        {
            pen.Home();
            pen.Flat(Parts.Reticle, x, 0.05, d, 1.7 * size, 1.7 * size, Palette.White);
        }

        /// <summary>His blade flashes: tap now. tip: the point of it.</summary>
        public void Flash(Vec tip)
        {
            pen.Home();
            pen.Put(Parts.Glint, tip.X, tip.Y, tip.Z + 0.12, glint, glint, 1, 0, 0, 0, 0xffffff, 1);
        }

        /// <summary>He cuts in from the side: a mark over his head, and a line from him to you.</summary>
        public void CutsIn(Runner you, Foe e, double x, double top, double d)
        {
            pen.Home();
            pen.Put(Parts.Alert, x, top + 0.28, -d, 0.8, 0.8, 1, 0, 0, 0, 0xffffff, 1);
            pen.Put(
                Parts.Strip,
                (e.X + you.X) / 2,
                0.05,
                -(you.D + e.Z / 2),
                0.42,
                Hypot(you.X - e.X, e.Z),
                1,
                -Math.PI / 2,
                Math.Atan2(you.X - e.X, e.Z),
                0,
                0xffffff,
                0.55
            );
        }

        /// <summary>What is left of his guard and of him.</summary>
        public void Bars(Foe e, double x, double top, double d)
        {
            pen.Home();
            Bar(Palette.Gold, x, top, d, 0.13, e.Guard / e.MaxGuard);
            Bar(Palette.Red, x, top - 0.19, d, 0.07, e.Hp / e.MaxHp);
        }

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15;
            pen.Put(Parts.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1));
        }

        /// <summary>The beat of a combo: a ring closing on him. Flick when it meets the inner one. slack: seconds you may be off.</summary>
        public void Beat(Combo c, double slack, double x, double y, double d)
        {
            pen.Home();
            Ring(Palette.White, x, y, d, 0.85, 0.07);
            if (c.Keys != "" && c.Time < BeatTime + slack)
                Ring(
                    Math.Abs(c.Time - BeatTime) <= slack ? Palette.Gold : 0x39c6ff,
                    x,
                    y,
                    d,
                    0.85 + Math.Max(0, BeatTime - c.Time) * 2.6,
                    0.09
                );
        }

        void Ring(int color, double x, double y, double d, double r, double t) =>
            pen.Put(Parts.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);
    }
}
