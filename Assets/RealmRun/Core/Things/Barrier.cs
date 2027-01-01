using System;

namespace RealmRun
{
    /// <summary>A low bar. Jump it.</summary>
    public sealed class Barrier : Span
    {
        static readonly Advice advice = new Advice("low", "Flick up to jump", turn: 20);

        internal override Advice AdviceFor(Run run) => LiesAhead(run.You) ? advice : null;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (Math.Abs(away) < 0.45 && run.You.X > From - 0.2 && run.You.X < To + 0.2 && run.You.Y < 0.7)
                run.Health.Hurt("You hit a low bar. Flick up to jump it.");
        }
    }
}
