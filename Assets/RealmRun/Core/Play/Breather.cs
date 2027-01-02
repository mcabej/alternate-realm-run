namespace RealmRun
{
    /// <summary>
    /// The moment after a run is over in which the screen does not listen yet, so that a thumb that was still fighting chooses nothing. It is
    /// over once that thumb has rested. Somebody who keeps on tapping all the same wants to go on.
    /// </summary>
    sealed class Breather
    {
        const double Least = 1, // seconds since the last blow, so a parry already on its way does not count
            Rest = 0.45, // and since a finger came down: slower than anybody hammers away
            Most = 2;
        double since,
            still;

        public bool Over { get; private set; }

        /// <summary>A finger came down.</summary>
        public void Touch() => still = 0;

        /// <summary>Time passes since the run was over.</summary>
        public void Pass(double dt)
        {
            since += dt;
            still += dt;
            Over |= since >= Least && still >= Rest || since >= Most;
        }
    }
}
