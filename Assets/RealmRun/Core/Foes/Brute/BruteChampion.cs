using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>The last who stands between you and the king on the easiest gate. He slams first, and later goes for your legs as well.</summary>
    public sealed class BruteChampion : Champion
    {
        static readonly Move[] first =
        {
            new Move((Slam, 1.05), (Cut, 0.8)),
            new Move((Cut, 0.95), (Cut, 0.6)),
            new Move((Cut, 0.95), (Slam, 0.95)),
        };

        static readonly BossStage[] later =
        {
            new BossStage(
                "Now he is angry",
                new Move((Low, 1), (Cut, 0.8)),
                new Move((Cut, 0.85), (Cut, 0.5), (Slam, 0.95)),
                new Move((Low, 0.95), (Cut, 0.75), (Cut, 0.5))
            ),
        };

        public BruteChampion(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.45, hp: 6 * hardy, guard: 20 * tough, first, later) { }

        public override string Name => "Brute";

        internal override Body Body { get; } = new BruteBody();
        internal override Voice Voice { get; } = new BruteVoice();

        // He does not let go of a slam once he has raised it
        internal override void StrikeBack(Attacks attacks)
        {
            if (attacks.Coming(this) != Slam)
                base.StrikeBack(attacks);
        }
    }
}
