using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What is drawn around a foe to tell you something about him: when to tap, how he holds up. Places are in metres across the hall, up, and down it.</summary>
    sealed class FoeMarks
    {
        const double glint = 1.1;

        readonly Pen pen;

        public FoeMarks(Pen pen) => this.pen = pen;

        /// <summary>His blade flashes: tap now. tip: the point of it.</summary>
        public void Flash(Vec tip)
        {
            pen.Home();
            pen.Put(Parts.Glint, tip.X, tip.Y, tip.Z + 0.12, glint, glint, 1, 0, 0, 0, 0xffffff, 1);
        }

        /// <summary>What is left of his guard and of him. One with more stages than one has bigger bars, and his health is in as many pieces.</summary>
        public void Bars(Foe e, double x, double top, double d)
        {
            pen.Home();
            bool big = e.Stages > 1;
            double wide = big ? 1.7 : 1.15;
            Bar(Palette.Gold, x, top, d, wide, 0.13, e.Guard / e.MaxGuard);
            double piece = wide / e.Stages,
                left = e.Hp / e.MaxHp * e.Stages;
            for (int i = 0; i < e.Stages; i++)
                Bar(
                    Palette.Red,
                    x + (i - (e.Stages - 1) / 2.0) * piece,
                    top - (big ? 0.22 : 0.19),
                    d,
                    piece - (big ? 0.08 : 0),
                    big ? 0.12 : 0.07,
                    left - i
                );
        }

        void Bar(int color, double x, double y, double d, double w, double h, double part) =>
            pen.Put(Parts.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1));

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
