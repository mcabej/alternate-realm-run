using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>One cut at a time, and nothing to stop yours.</summary>
    public sealed class Goon : Foe
    {
        public Goon(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 0.95, hp: 2 * hardy, guard: 0 * tough, temper: 5) { }

        static readonly Move[] moves = { new Move((Cut, 1.15)) };

        internal override Body Body { get; } = new GoonBody();
        internal override Voice Voice { get; } = new GoonVoice();

        public override bool Frail => true;

        internal override Move Next(GateTuning gate, Chance chance) => chance.Pick(moves);
    }
}
