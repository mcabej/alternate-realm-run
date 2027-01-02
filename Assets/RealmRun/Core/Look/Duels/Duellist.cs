using System;

namespace RealmRun
{
    /// <summary>How one kind of real fighter on the run looks and moves. Write one for each kind, and let his ItemLook say when he is in a duel.</summary>
    abstract class Duellist
    {
        public abstract PersonRole Role { get; }
        public abstract double Size { get; }
        public abstract HeldModel Right { get; }
        public virtual HeldModel Left => null;

        /// <summary>The cut this one will come with.</summary>
        public abstract Swing SwingOf(Mob man);

        /// <summary>He flies at you with that cut, instead of running past you.</summary>
        public abstract bool Leaps(Swing swing);

        /// <summary>Metres he hops to come down on you with a cut that has no leap in its clip. 0 if he never does.</summary>
        public virtual double Hop => 0;

        /// <summary>He waits for you. If he walks, his legs have their clip already.</summary>
        public abstract void Guard(Person f, Mob man, double time);

        /// <summary>Behind two crossed blades, which is how you know he will catch your cut.</summary>
        public static void Cross(Person f, double time, double ease)
        {
            double at = 0.4 + Math.Sin(time * 3) * 0.01;
            if (f.Move != null)
                f.Above(Clips.Cross, at);
            else
                f.Play(Clips.Cross, at, ease);
        }
    }
}
