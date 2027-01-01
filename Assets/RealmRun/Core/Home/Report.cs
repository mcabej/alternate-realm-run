namespace RealmRun
{
    /// <summary>What happened at one gate, for anything at home that cares. Made once for every gate, won or lost. A gate you went deeper into gets its own.</summary>
    public sealed class Report
    {
        public readonly int Gate,
            Depth,
            Cuts,
            Crowd,
            Hits,
            Blows,
            Answered,
            Combos,
            Pay,
            Xp; // Crowd: how many there were to cut. Pay: what it was worth before any going deeper. Nothing if you fell

        // First: that king had never fallen before
        public readonly Weapon Weapon;
        public readonly bool Won,
            First;
        readonly int[] felled;

        public Report(Run run, int[] felled, bool first)
        {
            Gate = run.Tier;
            Depth = run.Depth;
            Cuts = run.Tally.Cuts;
            Crowd = run.Course.Crowd;
            Hits = run.Tally.Hits;
            Blows = run.Tally.Blows;
            Answered = run.Tally.Answered;
            Combos = run.Tally.Combos;
            Weapon = run.Gear.Weapon;
            Xp = run.Xp;
            Won = run.Mode == Mode.Win;
            Pay = Won ? run.BasePay : 0;
            First = Won && first;
            this.felled = (int[])felled.Clone();
        }

        /// <summary>How many of those fell in the fights, the king among them.</summary>
        public int Felled(FoeKind kind) => felled[(int)kind];
    }
}
