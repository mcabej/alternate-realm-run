using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>A red blow right across the hall. It shows where it will pass, pale first and then red.</summary>
    sealed class SweepLook : BlowLook
    {
        readonly double height;
        readonly bool glows;

        /// <summary>height: metres off the floor. glows: it is low enough to light up the floor.</summary>
        public SweepLook(double height, bool glows)
        {
            this.height = height;
            this.glows = glows;
        }

        public override void Warn(Look look, Attack a, double d, double go)
        {
            bool on = go > 0;
            double w = Edges.Room * 2 * (on ? Clamp(go * 1.5 + 0.15, 0, 1) : 1);
            look.Pen.Put(
                Parts.Wave,
                on ? -Edges.Room + w / 2 : 0,
                height,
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
        }

        public override void Come(Look look, Attack a, double d, double left)
        {
            look.Wave(height, d, left, 0xff2a1c);
            if (glows && left < WaveTime)
                look.Flat(Parts.Wave, 0, 0.04, d + Look.WaveAt(left), Edges.Room * 2, 1.2, 0xff5a4a, 0.5);
        }
    }
}
