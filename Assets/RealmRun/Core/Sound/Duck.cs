using System;

namespace RealmRun
{
    /// <summary>How far whatever matters less drops under a loud moment. It comes back by itself.</summary>
    sealed class Duck
    {
        double time = 1;

        /// <summary>In decibels: 0, or less than that.</summary>
        public double Now { get; private set; }

        public void Under(Cue cue)
        {
            if (cue.Duck >= Now)
                return;
            Now = cue.Duck;
            time = cue.DuckTime;
        }

        public void Pass(double dt)
        {
            Now *= Math.Exp(-dt * 2.3 / time);
            if (Now > -0.05)
                Now = 0;
        }
    }
}
