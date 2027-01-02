using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What a thing on the course sounds like for as long as it is near.</summary>
    sealed class Hum
    {
        public readonly Loop Loop;
        readonly double ahead,
            behind;

        /// <summary>ahead, behind: from how many metres you hear it, before you reach it and once you are past.</summary>
        public Hum(Loop loop, double ahead, double behind)
        {
            Loop = loop;
            this.ahead = ahead;
            this.behind = behind;
        }

        /// <summary>0 to 1. away: metres until you reach it, less than 0 once you are past.</summary>
        public double Loudness(double away)
        {
            double near = Clamp(1 - Math.Abs(away) / (away > 0 ? ahead : behind), 0, 1);
            return near * near;
        }
    }
}
