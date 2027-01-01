using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>Who leads the pack, and the king of the forest. He bites, goes for your legs, rears up over you, and comes down on you out of the air.</summary>
    public sealed class AlphaWolf : Boss
    {
        static readonly Move[][] moves =
        {
            new[]
            {
                new Move((Cut, 0.95), (Cut, 0.5)),
                new Move((Low, 0.95), (Cut, 0.75)),
                new Move((High, 1), (Cut, 0.75)),
                new Move((Slam, 1.05), (Cut, 0.75), (Cut, 0.5)),
            },
            new[]
            {
                new Move((Slam, 1.4), (Slam, 1.15), (Slam, 1.15)) { Far = true },
                new Move((Cut, 0.85), (Cut, 0.46), (Low, 0.8)),
                new Move((High, 0.95), (Low, 0.8), (Cut, 0.7)),
                new Move((Cut, 1.35), (Low, 0.75), (Cut, 0.7), (Slam, 1.1)) { Far = true },
                new Move((Slam, 0.95), (Cut, 0.7), (Cut, 0.46)),
            },
            new[]
            {
                new Move((Cut, 1.1), (Cut, 0.44), (Cut, 0.44), (Cut, 0.8), (Cut, 0.44), (Cut, 0.44)) { Flurry = true },
                new Move((Slam, 0.9), (Slam, 0.85), (Cut, 0.65)),
                new Move((High, 1.3), (Low, 0.75), (Slam, 1.1), (Slam, 1.12)) { Far = true },
                new Move((Low, 0.85), (High, 0.8), (Cut, 0.7), (Cut, 0.44)),
            },
        };

        public AlphaWolf(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 2, hp: 18 * hardy, guard: 23 * tough, moves) { }

        public override string Name => "Alpha";
        public override string StageWords => LastStage ? "Last stage: blood frenzy" : "Stage 2: he hunts you";

        internal override Body Body { get; } = new AlphaBody();
        internal override Voice Voice { get; } = new AlphaVoice();
    }
}
