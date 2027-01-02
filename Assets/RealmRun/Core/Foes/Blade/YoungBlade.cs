using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>A swordsman for the first gate. One cut at a time, and a parry with what you get in after it breaks him.</summary>
    public sealed class YoungBlade : Foe
    {
        static readonly Move cut = new Move((Cut, 1));

        public YoungBlade(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.08, hp: 3 * hardy, guard: 7 * tough, temper: 5) { }

        internal override Body Body { get; } = new BladeBody();
        internal override Voice Voice { get; } = new BladeVoice();

        internal override Move Next(GateTuning gate, Chance chance) => cut;
    }
}
