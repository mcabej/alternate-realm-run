using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>A swordsman for the first gate. He only cuts, and one parry and what you get in after it are enough to break him.</summary>
    public sealed class YoungBlade : Foe
    {
        readonly Routine routine = new Routine(new Move((Cut, 1)));

        public YoungBlade(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.08, hp: 3 * hardy, guard: 9 * tough, temper: 5) { }

        internal override Body Body { get; } = new BladeBody();
        internal override Voice Voice { get; } = new BladeVoice();

        internal override Move Next(GateTuning gate, Chance chance) => routine.Next();
    }
}
