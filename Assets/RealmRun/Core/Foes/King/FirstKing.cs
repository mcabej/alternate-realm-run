using System.Collections.Generic;
using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>
    /// The king of the stone hall as you meet him on the easiest gate. Each stage begins with its one new blow alone, and mixes it with what you
    /// know after that. Answer him and his guard falls apart. Keep hitting it while it is closed and he spins at your head.
    /// </summary>
    public sealed class FirstKing : Boss
    {
        static readonly Move[] first =
        {
            new Move((Cut, 0.75), (Cut, 0.46)),
            new Move((High, 0.85)),
            new Move((Cut, 0.75), (Cut, 0.46), (High, 0.8)),
        };

        static readonly BossStage[] later =
        {
            new BossStage(
                "Stage 2: he jumps away",
                new Move((Slam, 1.05)) { Far = true },
                new Move((Cut, 0.75), (Cut, 0.46), (High, 0.8)),
                new Move((Cut, 1.3), (Cut, 0.46), (Slam, 1.05)) { Far = true },
                new Move((High, 0.8), (Cut, 0.55), (Cut, 0.46))
            ),
            new BossStage(
                "Last stage: he goes wild",
                new Move((Low, 0.85)),
                new Move((Cut, 0.9), (Cut, 0.45), (Cut, 0.45), (Cut, 0.45), (Cut, 0.45)) { Flurry = true },
                new Move((Cut, 0.75), (Cut, 0.45), (Low, 0.9)),
                new Move((Cut, 0.75), (Cut, 0.45), (High, 0.9))
            ),
        };

        static readonly Move[] ripostes = { new Move((High, 0.7)) };

        public FirstKing(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.55, hp: 15 * hardy, guard: 23 * tough, first, later) { }

        public override string Name => "King";

        internal override Body Body { get; } = new KingBody();
        internal override Voice Voice { get; } = new KingVoice();
        internal override Poise Poise { get; } =
            new Poise
            {
                Parried = 7,
                Perfect = 10,
                Pressed = 0.6,
                AngerPressed = 0.5,
                AngerLate = 2,
            };
        internal override IReadOnlyList<Move> Ripostes => ripostes;

        // Always the same, so that his blows keep one beat
        internal override double RestAfter(bool beaten, GateTuning gate, Chance chance) => 0.1;
    }
}
