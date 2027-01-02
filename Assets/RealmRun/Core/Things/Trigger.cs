using System;

namespace RealmRun
{
    /// <summary>What sets off a trap as you come near. It warns you, strikes, stays out for a while and draws back. It does so once.</summary>
    sealed class Trigger
    {
        const double Strike = 0.07,
            Back = 0.8; // seconds it takes to come out and to go in again

        readonly double early,
            warning,
            stays;
        double since = -1; // seconds since it went off, or less than 0

        /// <summary>early: how many seconds before you reach it it strikes. warning: how many before that you can see it coming. stays: how long it is out.</summary>
        public Trigger(double early, double warning, double stays)
        {
            this.early = early;
            this.warning = warning;
            this.stays = stays;
        }

        /// <summary>0 to 1, how close it is to striking.</summary>
        public double Warning => since < 0 ? 0 : Math.Min(1, since / warning);

        /// <summary>It is about to strike and has not yet.</summary>
        public bool Warns => since >= 0 && since < warning;

        /// <summary>Seconds since it struck, or less than 0.</summary>
        public double Struck => since < warning ? -1 : since - warning;

        /// <summary>0 to 1, how far it is out.</summary>
        public double Out =>
            since < warning ? 0
            : since < warning + Strike ? (since - warning) / Strike
            : since < warning + Strike + stays ? 1
            : Math.Max(0, 1 - (since - warning - Strike - stays) / Back);

        /// <summary>How far it is to be seen. It creeps out as far as peep for a warning, strikes from there to whole, and goes all the way in again.</summary>
        public double Shows(double peep, double whole) => Math.Max(since < warning + Strike ? Warning * peep : 0, Out * whole);

        /// <summary>It is out far enough to hurt.</summary>
        public bool Deadly => Out > 0.5;

        /// <summary>A tick passes. soon: seconds until you reach it. True at the moment it strikes.</summary>
        public bool Pass(double soon, double dt)
        {
            if (since < 0)
            {
                if (soon < early + warning)
                    since = 0;
                return false;
            }
            bool waited = since < warning;
            since += dt;
            return waited && since >= warning;
        }
    }
}
