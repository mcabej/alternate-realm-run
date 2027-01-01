using System;

namespace RealmRun
{
    /// <summary>A block of stone as high as a wall, some way down the hall. Go round it, and you cannot steer into its side.</summary>
    public sealed class Slab : Span
    {
        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (away < 0.2 && away > -Len && run.X > From - 0.25 && run.X < To + 0.25 && run.Y < 3)
                run.Hurt("You ran into a wall.");
        }

        internal override bool Solid(double x, double d) => d > D - 0.2 && d < D + Len && x > From - 0.35 && x < To + 0.35;

        // As it has always been, though it is wrong: to the crowd it is a man in the middle of the hall, wherever it stands
        internal override bool Blocks(Mob who, double x, double d) =>
            Math.Abs(Y - who.Y) < 1 && Maths.Hypot(X - x, D - d) < Math.Min(1, Maths.Hypot(X - who.X, D - who.D));
    }
}
