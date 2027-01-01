using System.Collections.Generic;

namespace RealmRun
{
    static class TwinCues
    {
        public static readonly Cue Effort = new Cue("TwinEffort")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.8,
            },
            Die = new Cue("TwinDie")
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 0.3,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { Effort, Die };
    }
}
