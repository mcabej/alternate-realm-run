using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>Two blades, and the quickest cuts of them all.</summary>
    public sealed class Twin : Foe
    {
        public Twin(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.02, hp: 3 * hardy, guard: 14 * tough, temper: 5) { }

        static readonly Move[] moves =
        {
            new Move((Cut, 0.9), (Cut, 0.44), (Cut, 0.44)),
            new Move((Cut, 0.9), (Cut, 0.44), (Low, 0.95)),
            new Move((Cut, 0.9), (Cut, 0.44)),
        };

        internal override Body Body { get; } = new TwinBody();
        internal override Voice Voice { get; } = new TwinVoice();

        internal override Move Next(GateTuning gate, Chance chance) => chance.Pick(moves);
    }
}
