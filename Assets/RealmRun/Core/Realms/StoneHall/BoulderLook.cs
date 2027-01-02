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
                pen.Flat(Parts.Strip, b.X, 0.05, from + len / 2, Boulder.Radius * 2, len, Palette.Red, 0.55);
            pen.At(b.X, b.Up, b.At, b.Rolled / Boulder.Radius);
            pen.Put(TrapParts.Boulder, 0, 0, 0);
        }

        protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Boulder b)
        {
            if (b.Rolled > 0)
                debris.Trail(b.X, 0, b.At, 50, cast.Time.Tick, 1.5, 2, 0.2);
        }

        protected override void Sprung(Debris debris, CameraWork camera, Boulder b, GameEvent e)
        {
            debris.Dust(e.X, 0, e.Z, 26, 5, -2, 0.3);
            camera.Shake(0.22);
        }
    }
}
