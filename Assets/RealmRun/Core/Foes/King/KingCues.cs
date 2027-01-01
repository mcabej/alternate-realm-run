using System.Collections.Generic;

namespace RealmRun
{
    static class KingCues
    {
        public static readonly Cue Swing = new Cue("WindKing")
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.30,
                Gap = 0,
            },
            Effort = new Cue("KingEffort")
            {
                Bus = Bus.Voices,
                Takes = 5,
                Gap = 1.2,
                Bend = 0.4,
            },
            Hurt = new Cue("KingHurt")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.8,
                Bend = 0.4,
            },
            Roar = new Cue("KingRoar")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 2,
                Bend = 0.3,
                Duck = -8,
                DuckTime = 1.6,
            },
            Breath = new Cue("KingBreath")
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 7,
                Bend = 0.4,
            },
            Die = new Cue("KingDie")
            {
                Bus = Bus.Voices,
                Takes = 1,
                Bend = 0,
                Duck = -14,
                DuckTime = 2.5,
            },
            Land = new Cue("KingLand")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Volume = -1,
                Gap = 0.3,
                Duck = -10,
                DuckTime = 0.8,
            },
            Comes = new Cue("KingComes")
            {
                Bus = Bus.Blows,
                Takes = 1,
                Bend = 0,
                Duck = -12,
                DuckTime = 1.2,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { Swing, Effort, Hurt, Roar, Breath, Die, Land, Comes };
    }
}
