using System.Collections.Generic;

namespace RealmRun
{
    static class WolfCues
    {
        public static readonly Cue Snarl = new Cue("WolfSnarl")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.12,
                Bend = 1,
            },
            Bark = new Cue("WolfBark")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.12,
                Bend = 1,
            },
            Die = new Cue("WolfDie")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.15,
                Bend = 1,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { Snarl, Bark, Die };
    }
}
