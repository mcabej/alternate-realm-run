using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>Two blades for the first gate. He sweeps at your feet first, and only mixes that with cuts.</summary>
    public sealed class YoungTwin : Foe
    {
        readonly Routine routine = new Routine(
            new Move((Low, 1.1), (Cut, 0.8)),
            new Move((Cut, 0.95), (Cut, 0.5)),
            new Move((Cut, 0.95), (Low, 0.9))
        );

        public YoungTwin(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.02, hp: 3 * hardy, guard: 10 * tough, temper: 5) { }

        internal override Body Body { get; } = new TwinBody();
        internal override Voice Voice { get; } = new TwinVoice();

        internal override Move Next(GateTuning gate, Chance chance) => routine.Next();
    }
}
