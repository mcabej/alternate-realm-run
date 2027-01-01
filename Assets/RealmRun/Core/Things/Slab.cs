namespace RealmRun
{
    /// <summary>A block of stone as high as a wall, some way down the hall. Go round it, and you cannot steer into its side.</summary>
    public sealed class Slab : Span
    {
        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (away < 0.2 && away > -Len && run.You.X > From - 0.25 && run.You.X < To + 0.25 && run.You.Y < 3)
                run.Health.Hurt("You ran into a wall.");
        }

        internal override bool Solid(double x, double d) => d > D - 0.2 && d < D + Len && x > From - 0.35 && x < To + 0.35;
    }
}
