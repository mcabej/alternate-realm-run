using System;

namespace RealmRun
{
    /// <summary>A boulder, and the lane it comes down.</summary>
    sealed class BoulderLook : ItemLook<Boulder>
    {
        protected override void Draw(Look look, Pen pen, Run s, Boulder b)
        {
            if (!b.Loose)
                return;
            pen.Home();
            double from = Math.Max(s.You.D - 1, b.D),
                len = b.At - from;
            if (len > 0)
                Eclipse.Lift(look, Swath.Floor(b.X, 0, from, Boulder.Radius * 2, len), 0.6, s.Time); // it shakes the floor loose
            pen.At(b.X, b.Up, b.At, b.Rolled / Boulder.Radius);
            pen.Put(TrapParts.Boulder, 0, 0, 0);
            if (b.Rolled > 0 && look.Often(50))
                look.Dust(b.X, 0, b.At, 1, 1.5, 2, 0.2);
        }

        internal override void Sprung(Look look, GameEvent e)
        {
            look.Dust(e.X, 0, e.Z, 26, 5, -2, 0.3);
            look.Shake(0.22);
        }
    }
}
