using System.Collections.Generic;
using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>
    /// The king of the stone hall as you meet him on the easiest gate. He opens with cuts, and gives you less time between his attacks with
    /// every stage. Parry him and his guard falls apart. Keep hitting it while it is closed and he cuts back, and from the second stage on he
    /// spins at your head.
    /// </summary>
    public sealed class FirstKing : Boss
    {
        const double beat = 0.5; // the last stage looks wild, but every blow of it comes one of these beats after the last, or two

        static readonly Move[] first =
        {
            new Move((Cut, 0.9)),
            new Move((Cut, 0.9), (High, 0.9)),
            new Move((Cut, 0.75), (Cut, 0.46), (High, 0.8)),
        };

        static readonly BossStage[] later =
        {
            new BossStage(
                "Stage 2: he jumps away",
                new Move((Slam, 1.5)) { Far = true },
                new Move((Cut, 1.5), (Slam, 1.07)) { Far = true },
                new Move((Cut, 0.75), (Cut, 0.46), (High, 0.8))
            ),
            new BossStage(
                "Last stage: he goes wild",
                new Move((Low, 2 * beat)),
                new Move((Low, 2 * beat), (Cut, 2 * beat)),
                new Move((Cut, 2 * beat), (Cut, beat), (Cut, beat)) { Flurry = true },
                new Move((Cut, 2 * beat), (Cut, beat), (High, 2 * beat))
            ),
        };

        static readonly double[] rests = { 0.45, 0.3, 0.15 }; // seconds between his attacks, in each stage

        static readonly Move[] cutsBack =  { new Move((Cut, 0.62), (Cut, 0.5)) },
            spinsBack =  { new Move((High, 0.7)) };

        static readonly Poise fresh = new Poise
            {
                Parried = 5,
                Perfect = 7,
                Pressed = 0.5,
            },
            tired = new Poise
            {
                Parried = 13,
                Perfect = 17,
                FlurryWears = false,
                Pressed = 0.5,
            };

        public FirstKing(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.55, hp: 15 * hardy, guard: 30 * tough, first, later) { }

        public override string Name => "King";

        internal override Body Body { get; } = new KingBody();
        internal override Voice Voice { get; } = new KingVoice();
        internal override Poise Poise => Stage == 0 ? fresh : tired;
        internal override IReadOnlyList<Move> Ripostes => Stage == 0 ? cutsBack : spinsBack;

        internal override double FirstWait => 1;

        internal override double RestAfter(bool beaten, GateTuning gate, Chance chance) => rests[Stage];
    }
}
