using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>A brute for the first gate. He slams first, and only mixes that with cuts.</summary>
    public sealed class YoungBrute : Relentless
    {
        readonly Routine routine = new Routine(
            new Move((Slam, 1.1), (Cut, 0.85)),
            new Move((Cut, 1.1), (Cut, 0.65)),
            new Move((Cut, 1.1), (Slam, 1))
        );

        Move now;

        public YoungBrute(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.35, hp: 6 * hardy, guard: 13 * tough) { }

        internal override Body Body { get; } = new BruteBody();
        internal override Voice Voice { get; } = new BruteVoice();

        internal override Move Next(GateTuning gate, Chance chance) => now = routine.Next();

        // He does not let go of a slam once he has raised it
        internal override void StrikeBack(Attacks attacks)
        {
            if (now == null || now.Blows[0].Kind.CanParry)
                base.StrikeBack(attacks);
        }

        internal override void CutShort() => routine.Again();
    }
}
