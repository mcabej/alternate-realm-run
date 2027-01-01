using System.Collections.Generic;

namespace RealmRun
{
    static class BruteCues
    {
        public static readonly Cue Effort = new Cue("BruteEffort")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 1.1,
            },
            Hurt = new Cue("BruteHurt")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.4,
            },
            Die = new Cue("BruteDie")
            {
                Bus = Bus.Voices,
                Takes = 1,
                Duck = -8,
                DuckTime = 1,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { Effort, Hurt, Die };
    }
}
