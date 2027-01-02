namespace RealmRun
{
    /// <summary>The moment two blades meet: where that is, and how well you did it.</summary>
    sealed class Clash
    {
        readonly Hits hits;

        public Clash(Hits hits) => this.hits = hits;

        /// <summary>Where the last two met.</summary>
        public Vec At { get; private set; }

        /// <summary>The side his blade came from: 1 his right, -1 his left.</summary>
        public int Hand { get; private set; } = 1;

        /// <summary>The last one was a perfect parry.</summary>
        public bool Clean { get; private set; }

        /// <summary>Seconds two blades stay locked.</summary>
        public static double HoldFor(bool clean) => clean ? 0.15 : 0.085;

        public void Seen(GameEvent e)
        {
            if (e.Kind == EventKind.Parry)
                Clean = e.Flag;
            else if (e.Kind == EventKind.Clash)
                Clean = false;
        }

        public void Meet(Vec at) => At = at;

        public void Meet(Vec at, int hand)
        {
            At = at;
            Hand = hand;
        }

        /// <summary>Steel on steel, where they met. along: how fast you run.</summary>
        public void Ring(bool good, double along) => hits.Now.Ring(this, good, along);
    }
}
