using System;

namespace RealmRun
{
    /// <summary>How one of the crowd on the run fights. Rush: charges you. Dodge: springs out of your way, so go after him. Strike: a black swing straight ahead of him, so clip him from beside it. Duel and Block: the real fighters, see Duels.cs.</summary>
    public enum Mood
    {
        None,
        Rush,
        Dodge,
        Strike,
        Duel,
        Block,
    }

    /// <summary>One of the crowd you cut down on the run. What they all do is in Crowd.cs, and what only his kind does is in his own class.</summary>
    public abstract class Mob : Item
    {
        // Alert: he has seen you. Sprung: he has made his one dodge
        public Mood Mood;
        public bool Alert,
            Sprung;
        public double Home; // where across the hall he was put
        public double Nerve; // 0 to 1, so no two do the same thing at the same moment
        public double Raise,
            Swung; // 0 to 1, how far his weapon is up, and how far through his swing he is
        public double Leap,
            LeapX; // seconds left in the air, and how far sideways it takes him

        // The real fighters: see Duels.cs
        public bool Coming,
            Bounced,
            Past; // Coming: his blow is on its way. Bounced: he has caught your first cut. Past: he had his go and is behind you
        public double Due,
            Span,
            Close; // seconds until the blow lands, how long it takes in all, and how fast he closes in

        /// <summary>How many metres over the floor it flies, above whatever Y it is put at. 0: it walks.</summary>
        public virtual double Flies => 0;

        /// <summary>How high the floor is that it belongs to.</summary>
        internal double Level => Y - Flies;

        internal override void Placed(Chance chance) => Y += Flies;

        /// <summary>It can be where the floor is this high. One that flies only needs it to be below.</summary>
        internal bool CanBeOver(double floor) => Flies > 0 ? floor < Y : Math.Abs(floor - Y) <= 0.05;

        /// <summary>You can run into him: he is not dead, in the middle of a duel, or behind you.</summary>
        internal bool InYourWay => !Done && !Coming && Beaten <= 0 && !Past;

        // seconds until you cut him down after a parry, and taps that came too soon
        public double Beaten;
        public int Early;

        /// <summary>He has seen you and you are still ahead of him. away: metres until you reach him. soon: seconds.</summary>
        internal abstract void Come(Crowd crowd, double away, double soon, double dt);

        /// <summary>He is about to swing a black swing at you, or is at it.</summary>
        internal bool StrikesAt(Runner you) =>
            Mood == Mood.Strike && Alert && !Done && D > you.D && D - you.D < you.Speed && Math.Abs(X - you.X) < 1.6;

        /// <summary>He may be given any Mood, a duel among them, and knows what to do in it.</summary>
        internal virtual bool Moody => false;

        /// <summary>For the dev menu: he lets go of whatever he was about to do to you.</summary>
        public virtual void Calm() { }

        /// <summary>What he lets out at this moment, as he comes for you. Heard as it changes. Null if nothing.</summary>
        internal virtual Cue Cry => null;

        /// <summary>His weapon through the air. You parry by it: its peak is the moment his blow lands.</summary>
        internal virtual Cue Swish => Cues.WindLight;

        /// <summary>What you hear as he picks the line he will charge down.</summary>
        internal virtual void Aims(Ears ears) { }

        /// <summary>What you hear as he swings at you. aside: how far beside you he is.</summary>
        internal virtual void Swings(Ears ears, double aside) => ears.Say(Swish, -2, aside, -2);

        /// <summary>What you hear of him just before a blow of his lands that you can parry.</summary>
        internal virtual void Strains(Ears ears) { }

        /// <summary>What you hear as he is cut down. x: where he is across the hall.</summary>
        internal abstract void Dies(Ears ears, double x);

        /// <summary>Run close enough past him and you cut him down, unless he blocks it.</summary>
        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (InReach(run, away, gap) && !(Mood == Mood.Block && run.Duels.Clash(this)))
                run.Cutter.Cut(this);
        }

        protected bool InReach(Run run, double away, double gap) =>
            away < 1.5 && away > -0.8 && gap < run.Gear.Reach && Math.Abs(run.You.Y - Y) < 1.7;
    }
}
