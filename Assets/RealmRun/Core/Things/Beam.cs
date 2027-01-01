using System;

namespace RealmRun
{
    /// <summary>A high bar. Slide under it.</summary>
    public sealed class Beam : Span
    {
        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (Math.Abs(away) < 0.45 && run.X > From - 0.1 && run.X < To + 0.1 && run.Y + run.Height > 1.1 && run.Y < 2.3)
                run.Hurt("You hit a high bar. Flick down to slide under it.");
        }
    }
}
