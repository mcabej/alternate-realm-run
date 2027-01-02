using System;

namespace RealmRun
{
    /// <summary>A high bar. Slide under it.</summary>
    public sealed class Beam : Span
    {
        static readonly Advice advice = new Advice("high", "Flick down to slide", turn: 30);

        internal override Advice AdviceFor(Run run) => LiesAhead(run.You) ? advice : null;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (
                Math.Abs(away) < 0.45
                && run.You.X > From - 0.1
                && run.You.X < To + 0.1
                && run.You.Y + run.You.Height > 1.1
                && run.You.Y < 2.3
            )
                run.Health.Hurt("You hit a high bar. Flick down to slide under it.");
        }
    }
}
