using System;

namespace RealmRun
{
    /// <summary>He walks behind a shield. Slide under it or jump on it. A hammer goes straight through.</summary>
    public sealed class Shieldman : Mob
    {
        static readonly Advice advice = new Advice("shield", "Shield: slide under it, or jump on it", turn: 40);

        internal override Advice AdviceFor(Run run) =>
            run.You.Nears(D) && Math.Abs(X - run.You.X) < 1.6 && !run.Gear.Smashes ? advice : null;

        internal override void Come(Crowd crowd, double away, double soon, double dt)
        {
            if (away > 3)
                crowd.Shift(this, 0, -1.5 * dt);
        }

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (away > 1.4 || away < -0.6)
                return;
            double up = run.You.Y - Y;
            if (Math.Abs(up) > 2.2)
                return;
            if (gap < 1.15 && (run.Gear.Smashes || run.You.SlideLeft > 0 && up < 0.8 || up > 0.75 && run.You.UpSpeed < 0))
            {
                run.Cutter.Cut(this);
                if (up > 0.75)
                    run.You.Bounce();
            }
            else if (gap < 0.85 && away < 0.7 && up < 1.3 && run.Health.Hurt("You ran into a shield. Slide under it or jump on it."))
                Done = true;
        }

        internal override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.CutPlate, 0, x, ears.Heft);
            ears.Say(Cues.Bones, 0, x, delay: 0.03);
        }

        internal override bool Busy(Runner you, double from, double to) => base.Busy(you, from, to) && Math.Abs(X - you.X) < 1.8;
    }
}
