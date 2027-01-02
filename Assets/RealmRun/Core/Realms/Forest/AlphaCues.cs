using System.Collections.Generic;

namespace RealmRun
{
    static class AlphaCues
    {
        public static readonly Cue Swing = new Cue("WindAlpha")
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.30,
                Gap = 0,
            },
            Effort = new Cue("AlphaEffort")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.9,
                Bend = 0.5,
            },
            Hurt = new Cue("AlphaHurt")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.6,
                Bend = 0.5,
            },
            Roar = new Cue("AlphaRoar")
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 2,
                Bend = 0.3,
                Duck = -8,
                DuckTime = 1.6,
            },
            Growl = new Cue("AlphaGrowl")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 6,
                Bend = 0.4,
            },
            Die = new Cue("AlphaDie")
            {
                Bus = Bus.Voices,
                Takes = 1,
                Bend = 0,
                Duck = -14,
                DuckTime = 2.5,
            },
            Land = new Cue("AlphaLand")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Volume = -1,
                Gap = 0.3,
                Duck = -10,
                DuckTime = 0.8,
            },
            Step = new Cue("AlphaStep")
            {
                Bus = Bus.Blows,
                Takes = 4,
                Gap = 0.1,
                Bend = 1,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { Swing, Effort, Hurt, Roar, Growl, Die, Land, Step };
    }
}
