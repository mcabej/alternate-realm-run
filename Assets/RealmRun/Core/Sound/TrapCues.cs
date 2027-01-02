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
            },
            DartsFly = new Cue("DartsFly")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.2,
            },
            FireBlows = new Cue("FireBlows")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.2, // a row with a gap in the middle is two that go off at once
                Duck = -3,
                DuckTime = 0.4,
            },
            GateDrop = new Cue("GateDrop")
            {
                Bus = Bus.Threats,
                Takes = 2,
                Gap = 0.2,
            },
            GateShut = new Cue("GateShut")
            {
                Bus = Bus.Threats,
                Takes = 2,
                Gap = 0.2,
                Duck = -5,
                DuckTime = 0.5,
            },
            FloorFalls = new Cue("FloorFalls")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Gap = 0.2,
                Duck = -4,
                DuckTime = 0.5,
            };

        public static readonly IReadOnlyList<Cue> All = new[]
        {
            BoulderLand,
            BallSwing,
            RamStrike,
            SpikesUp,
            DartsFly,
            FireBlows,
            GateDrop,
            GateShut,
            FloorFalls,
        };
    }
}
