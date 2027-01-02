using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// Anything met in the hall: what blocks your way, the crowd, the fights and the gates between halls. Each kind is a class of its own, in a
    /// file of its own in this folder, and that file has all of its rules. How it is drawn is in Look/Things.
    /// </summary>
    public abstract class Item
    {
        // D: metres down the hall. X: across it. Y: how high it stands. Len: how far it reaches down the hall. Done: you are finished with it
        public double D,
            X,
            Y,
            Len;
        public bool Done;

        /// <summary>What you hear of it all the time it is near. Null if nothing.</summary>
        internal virtual Hum Hum => null;

        /// <summary>How many metres down the hall you hear it from.</summary>
        internal virtual double Heard => D;

        /// <summary>What you hear as it goes off, if it is a trap.</summary>
        internal virtual void Springs(Ears ears) { }

        /// <summary>It hangs on the wall beside the road, so it can only be where there is one.</summary>
        internal virtual bool NeedsWall => false;

        /// <summary>It is put in a hall that is the other way round.</summary>
        internal virtual void Mirror() => X = -X;

        /// <summary>It has just been put in the hall. For anything left to chance.</summary>
        internal virtual void Placed(Chance chance) { }

        /// <summary>Every tick while it is less than 60 metres ahead. away: metres until you reach it, less than 0 once you are past. gap: how far to the side of you it is.</summary>
        internal abstract void Meet(Run run, double away, double gap, double dt);

        /// <summary>Where across the hall it gets at you from, if you are at x.</summary>
        internal virtual double Strikes(double x) => X;

        /// <summary>A wall you cannot steer into.</summary>
        internal virtual bool Solid(double x, double d) => false;

        /// <summary>One of the crowd cannot step to this spot because of it. If nothing else is said, it takes up as much room as a man.</summary>
        internal virtual bool Blocks(Mob who, double x, double d) =>
            Math.Abs(Y - who.Y) < 1 && Hypot(X - x, D - d) < Math.Min(1, Hypot(X - who.X, D - who.D)); // moving apart is always fine

        /// <summary>It needs something from you between these two spots, so nobody starts a duel with you there.</summary>
        internal virtual bool Busy(Runner you, double from, double to) => D < to && D + Len > from;

        /// <summary>What you need to know about it at this moment. Null if nothing.</summary>
        internal virtual Advice Advice => null;

        /// <summary>The same, if it also depends on you: whether you are near, in front of it, or can do something about it.</summary>
        internal virtual Advice AdviceFor(Run run) => Advice;
    }
}
