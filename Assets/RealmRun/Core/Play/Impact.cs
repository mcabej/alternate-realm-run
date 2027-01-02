using System;

namespace RealmRun
{
    /// <summary>The few combat moments that earn a physical tap. Ordered by priority so a stronger moment wins if two land in one frame; keep in step with Web.jslib.</summary>
    public enum Feel
    {
        Parry,
        Clash,
        PerfectParry,
        Break,
        Hurt,
        Boss,
    }

    /// <summary>How hard it all lands: the slow motion as the last one falls, the red flash, the tap in your hand, and the breath before the end screen.</summary>
    sealed class Impact
    {
        const double Flash = 0.35; // seconds
        bool heavy; // Trials.HeavyHits
        double slow,
            slowed = 0.25, // how fast time goes in it
            red,
            breath;

        /// <summary>1 just after a hit, fading to 0.</summary>
        public double RedFlash { get; private set; }

        /// <summary>Another run begins.</summary>
        public void Begin()
        {
            heavy = Trials.HeavyHits.On;
            slow = 0;
            slowed = 0.25;
        }

        /// <summary>Takes in everything that has just happened in this run. Gives back what to feel of it, or nothing.</summary>
        public Feel? Land(Run run)
        {
            Feel? felt = null;
            void Want(Feel f)
            {
                if (felt == null || f > felt.Value)
                    felt = f;
            }
            if (heavy)
                Weigh(run);
            foreach (var e in run.Moment.Events)
                switch (e.Kind)
                {
                    case EventKind.Parry:
                        Want(e.Flag ? Feel.PerfectParry : Feel.Parry);
                        break;
                    case EventKind.Clash:
                        Want(Feel.Clash);
                        break;
                    case EventKind.Break:
                        Want(Feel.Break);
                        break;
                    case EventKind.Hurt:
                        Want(Feel.Hurt);
                        red = Flash;
                        break;
                    case EventKind.Stage:
                        Want(Feel.Boss);
                        break;
                    case EventKind.Kill when e.Foe == run.Fight?.Boss:
                        Want(Feel.Boss);
                        if (!heavy)
                            slow = 0.9;
                        break;
                    case EventKind.Kill when !heavy && run.Fight != null && run.Fight.Done != 0:
                        slow = 0.4;
                        break;
                    case EventKind.Lose:
                        breath = 0.45;
                        break;
                    case EventKind.Win:
                        breath = 1.2;
                        break;
                }
            return felt;
        }

        void Weigh(Run run)
        {
            Weights.Hold(run);
            foreach (var e in run.Moment.Events)
                if (Weights.Of(run, e) is Weight { Slow: > 0 } weight)
                {
                    slow = weight.Slow;
                    slowed = weight.Pace;
                }
        }

        /// <summary>How fast time should go for this next frame of a run.</summary>
        public double PaceOf(Run run, double dt)
        {
            if (heavy && run.Moment.Freeze > 0) // first everything stops, and then it goes on slowly
                return 1;
            double pace = slow > 0 ? slowed : 1;
            slow -= dt;
            return pace;
        }

        /// <summary>Time passes after the end of a run. True at the moment you have taken it in.</summary>
        public bool SinksIn(double dt) => breath > 0 && (breath -= dt) <= 0;

        public void Fade(double dt)
        {
            red = Math.Max(0, red - dt);
            RedFlash = red / Flash;
        }
    }
}
