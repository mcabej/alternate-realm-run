using System;

namespace RealmRun
{
    /// <summary>A boulder, and the lane it comes down.</summary>
    sealed class BoulderLook : ItemLook<Boulder>
    {
        protected override void Draw(Cast cast, Pen pen, Run s, Boulder b)
        {
            if (!b.Loose)
                return;
            pen.Home();
            double from = Math.Max(s.You.D - 1, b.D),
                len = b.At - from;
            if (len > 0)
                Eclipse.Lift(pen, Swath.Floor(b.X, 0, from, Boulder.Radius * 2, len), 0.6, s.Time); // it shakes the floor loose
            pen.At(b.X, b.Up, b.At, b.Rolled / Boulder.Radius);
            pen.Put(TrapParts.Boulder, 0, 0, 0);
        }

        protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Boulder b)
        {
            if (b.Rolled > 0)
                debris.Trail(b.X, 0, b.At, aSecond: 50, tick: cast.Time.Tick, up: 1.5, back: 2, size: 0.2);
        }

        protected override void Sprung(Debris debris, CameraWork camera, Boulder b, GameEvent e)
        {
            debris.Dust(e.X, 0, e.Z, 26, 5, -2, 0.3);
            camera.Shake(0.22);
        }
    }
}
