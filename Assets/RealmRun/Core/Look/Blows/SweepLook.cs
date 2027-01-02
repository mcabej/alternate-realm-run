using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>A blow right across the hall that you cannot parry. First it drinks the light at the height it will pass at, and then it tears through there.</summary>
    sealed class SweepLook : BlowLook
    {
        readonly double height;

        /// <summary>height: metres off the floor.</summary>
        public SweepLook(double height) => this.height = height;

        public override void Warn(Pen pen, Attack a, double d, double go)
        {
            double wind = Clamp(a.Time / 0.25, 0, 1);
            var foe = a.Foe;
            Eclipse.DrawInto(pen, Swath.Level(height, d + 0.75), new Vec(foe.X, foe.Y + height, -(d + foe.Z - 0.4)), 46, a.Time, wind);
            if (go <= 0)
                return;
            double w = Edges.Room * 2 * Clamp(go * 1.5 + 0.15, 0, 1);
            pen.Put(Parts.Rend, -Edges.Room + w / 2, height, -(d + 0.75), w, 1.1, 1, 0, 0, 0, Palette.Corona, 1);
        }

        public override void Come(Pen pen, Attack a, double d, double left)
        {
            if (left >= WaveTime)
                return;
            pen.Put(Parts.Rend, 0, height, -(d + WaveAt(left)), Edges.Room * 2, 1.2, 1, 0, 0, 0, Palette.Corona, 1);
        }
    }
}
