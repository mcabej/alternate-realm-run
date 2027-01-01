using System.Collections.Generic;
using System.Linq;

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
        readonly IReadOnlyList<Foe> felled;

        public Report(Run run, IReadOnlyList<Foe> felled, bool first)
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
            this.felled = felled.ToList();
        }

        /// <summary>How many of that kind fell in the fights.</summary>
        public int Felled<T>()
            where T : Foe => felled.OfType<T>().Count();
    }
}
