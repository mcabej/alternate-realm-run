using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Your feet on the run.</summary>
    sealed class Footsteps
    {
        readonly Ears ears;
        int foot;

        public Footsteps(Ears ears) => this.ears = ears;

        /// <summary>steps: how many pairs of them you have taken so far.</summary>
        public void Begin(double steps) => foot = Foot(steps);

        public void Frame(Run run, double steps)
        {
            int now = Foot(steps);
            if (now == foot)
                return;
            foot = now;
            ears.Say(run.Realm.Sound.Step, Clamp((run.You.Speed - 16) * 0.25, -3, 1.5), now % 2 == 0 ? 0.5 : -0.5);
        }

        static int Foot(double steps) => (int)Math.Floor(steps * 2);
    }
}
