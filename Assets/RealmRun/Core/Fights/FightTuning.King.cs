using static RealmRun.BlowKind;

namespace RealmRun
{
    public sealed class KingMove
    {
        public BlowPlan[] Blows;
        public bool Far; // he jumps away, sends waves down the hall and comes back with a leap. A Cut is a white wave: parry it back at him
        public bool Flurry; // parry every cut of it and his guard breaks on the spot
    }

    /// <summary>The king's moves, stage by stage.</summary>
    public static partial class FightTuning
    {
        /// <summary>The king has three stages and goes through each list in order, so you can learn him.</summary>
        public static readonly KingMove[][] King =
        {
            new[]
            {
                new KingMove { Blows = Blows((Cut, 0.95), (Cut, 0.55)) },
                new KingMove { Blows = Blows((Low, 0.95), (Cut, 0.8)) },
                new KingMove { Blows = Blows((Cut, 0.9), (Cut, 0.5), (Cut, 0.5)) },
                new KingMove { Blows = Blows((Slam, 1), (Cut, 0.75)) },
            },
            new[]
            {
                new KingMove { Far = true, Blows = Blows((Low, 1.35), (Cut, 0.7), (Low, 0.75), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Cut, 0.85), (Cut, 0.46), (High, 0.8)) },
                new KingMove { Blows = Blows((Cut, 1.25), (Cut, 0.44), (Cut, 0.44)) },
                new KingMove { Far = true, Blows = Blows((Cut, 1.3), (High, 0.75), (Cut, 0.7), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Slam, 0.95), (Cut, 0.7), (Cut, 0.46)) },
            },
            new[]
            {
                new KingMove { Flurry = true, Blows = Blows((Cut, 1.1), (Cut, 0.46), (Cut, 0.46), (Cut, 0.46), (Cut, 0.75)) },
                new KingMove { Blows = Blows((High, 0.85), (Low, 0.75), (Cut, 0.7)) },
                new KingMove { Far = true, Blows = Blows((High, 1.3), (Cut, 0.65), (Low, 0.75), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Slam, 0.9), (Slam, 0.8), (Cut, 0.65)) },
                new KingMove { Blows = Blows((Cut, 0.8), (Cut, 0.44), (Low, 0.75), (Cut, 0.7)) },
            },
        };
    }
}
