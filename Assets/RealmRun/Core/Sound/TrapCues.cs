using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the traps sound like as they go off.</summary>
    static class TrapCues
    {
        public static readonly Cue BoulderLand = new Cue("BoulderLand")
            {
                Bus = Bus.Threats,
                Takes = 2,
                Gap = 0.2,
                Duck = -4,
                DuckTime = 0.5,
            },
            BallSwing = new Cue("BallSwing")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.2,
            },
            RamStrike = new Cue("RamStrike")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.1,
                Duck = -3,
                DuckTime = 0.3,
            },
            SpikesUp = new Cue("SpikesUp")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.1,
                Duck = -3,
                DuckTime = 0.3,
            };

        public static readonly IReadOnlyList<Cue> All = new[] { BoulderLand, BallSwing, RamStrike, SpikesUp };
    }
}
