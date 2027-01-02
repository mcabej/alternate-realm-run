using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Your feet on the run.</summary>
    sealed class Footsteps
    {
        readonly Ears ears;
        int foot;

        public Footsteps(Ears ears) => this.ears = ears;

        /// <summary>steps: how many you have taken so far.</summary>
        public void Begin(int steps) => foot = steps;

        public void Frame(Run run, int steps)
        {
            if (steps == foot)
                return;
            foot = steps;
            ears.Say(run.Realm.Sound.Step, Clamp((run.You.Speed - 16) * 0.25, -3, 1.5), steps % 2 == 0 ? 0.5 : -0.5);
        }
    }
}
