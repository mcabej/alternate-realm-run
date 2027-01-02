using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Straight down. The stones lift off the floor where it will land, and higher the sooner it does.</summary>
    sealed class SlamLook : BlowLook
    {
        const double Wide = 1.9;

        public override double Stays => 0.34;

        public override void Warn(Pen pen, Attack a, double d, double go)
        {
            var foe = a.Foe;
            Gather(
                pen,
                Swath.Floor(a.Aim, 0, d - 1.4, Wide, 3.6),
                new Vec(foe.X, foe.Y + 2.5 * foe.Size, -(d + foe.Z)),
                a.Time / a.Now.After,
                a.Time
            );
        }

        public override void Come(Pen pen, Attack a, double d, double left)
        {
            if (left < 1.25)
                Gather(pen, Swath.Floor(a.Aim, 0, d - 0.8, Wide + 0.2, 3.4), new Vec(a.Aim, 3.4, -(d + 2)), 1 - left / 1.25, -left);
        }

        static void Gather(Pen pen, Swath way, Vec mouth, double part, double time)
        {
            part = Clamp(part, 0, 1);
            Eclipse.Lift(pen, way, part, time);
            Eclipse.DrawInto(pen, way, mouth, 26, time, Math.Min(1, part * 3));
        }

        public override void Land(Debris debris, CameraWork camera, double x, double d, bool leapt)
        {
            camera.Shake(leapt ? 0.32 : 0.2);
            debris.Scatter(x, d + 0.4, Wide, 3.2, leapt ? 30 : 22);
            if (leapt)
                debris.Dust(x, 0, d + 1.6, 18, 4, 0, 0.2);
            else
                debris.Dust(x, 0, d + 0.7, 10, 3, 0, 0.16);
        }
    }
}
