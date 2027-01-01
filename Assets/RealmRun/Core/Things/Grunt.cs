using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Most of the crowd. His Mood says how he fights.</summary>
    public sealed class Grunt : Mob
    {
        internal override void Come(Crowd crowd, double away, double soon, double dt)
        {
            if (Mood == Mood.Strike)
            {
                if (away < crowd.You.Speed * SwingTime * 0.6 && Swung == 0)
                    Swung = 0.01;
                return;
            }
            if (Mood == Mood.Dodge)
            {
                if (soon > 0.95)
                    crowd.Shift(this, 0, -2 * dt);
                else if (soon < 0.7 && !Sprung && Math.Abs(X - crowd.You.X) < crowd.Reach + 0.2)
                    Spring(crowd);
                return;
            }
            if (soon < 1.5) // straight at you, but he only comes so far across. The last step is a leap with his weapon coming down
            {
                double across = Clamp(crowd.You.X - X, -2.4 * dt, 2.4 * dt);
                if (Math.Abs(X + across - Home) > 1.1)
                    across = 0;
                crowd.Shift(this, across, -(4.5 + Nerve * 2.5) * dt);
            }
            if (Swung == 0 && away < (crowd.You.Speed + 6) * SwingTime)
            {
                Swung = 0.01;
                Leap = SpringTime;
            }
        }

        public override void Calm()
        {
            if (Beaten > 0)
                Done = true;
            Mood = Mood.None;
            Coming = false;
        }

        void Spring(Crowd crowd)
        {
            Sprung = true;
            int side = X >= crowd.You.X ? 1 : -1;
            const double far = 1.7;
            for (int n = 0; n < 2; n++, side = -side)
                if (crowd.Clear(this, X + side * far, D) && crowd.Clear(this, X + side * far / 2, D))
                {
                    Leap = SpringTime;
                    LeapX = side * far;
                    return;
                }
        }

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (InSwing(run, away, gap))
            {
                if (away < 1.1 && run.Health.Hurt("You ran straight into a red swing. Pass beside him and you cut him."))
                    Done = true;
            }
            else if (InReach(run, away, gap) && !(Mood == Mood.Block && run.Duels.Clash(this)))
                run.Cutter.Cut(this);
        }

        // Straight in front of him is where his red swing lands. Over it or beside it he is yours
        bool InSwing(Run run, double away, double gap) => Mood == Mood.Strike && gap < StrikeWide && run.You.Y - Y < 1.2 && away > -0.3;

        internal override void Strains(Ears ears)
        {
            if (ears.Chance(0.2))
                ears.Say(Cues.GruntEffort, 0, X);
        }

        // Several a second when it goes well, so only some of them cry out
        internal override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.Cut, 0, x, ears.Heft);
            if (ears.Chance(0.55))
                ears.Say(Cues.GruntDie, 0, x, delay: 0.02);
        }

        internal override bool Busy(Runner you, double from, double to) =>
            base.Busy(you, from, to) && Mood == Mood.Strike && Math.Abs(X - you.X) < 2.4;
    }
}
