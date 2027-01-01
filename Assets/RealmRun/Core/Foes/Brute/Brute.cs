using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>Slow, heavy and always on you.</summary>
    public sealed class Brute : Relentless
    {
        public Brute(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.35, hp: 6 * hardy, guard: 17 * tough) { }

        static readonly Move[] moves =
        {
            new Move((Slam, 1.1), (Cut, 0.75)),
            new Move((Cut, 1.25), (Cut, 0.6)),
            new Move((Low, 1), (Slam, 0.95)),
            new Move((Cut, 1.05), (Low, 0.85), (Cut, 0.7)),
        };

        internal override Body Body { get; } = new BruteBody();
        internal override Voice Voice { get; } = new BruteVoice();

        internal override Move Next(GateTuning gate, Chance chance) => chance.Pick(moves);
    }
}
