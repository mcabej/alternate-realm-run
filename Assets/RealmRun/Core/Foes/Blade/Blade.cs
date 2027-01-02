using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>A swordsman: a cut or two, and a high black one to end on.</summary>
    public sealed class Blade : Foe
    {
        public Blade(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.08, hp: 3 * hardy, guard: 13 * tough, temper: 5) { }

        static readonly Move[] moves = { new Move((Cut, 1)), new Move((Cut, 1), (Cut, 0.62)), new Move((Cut, 1), (High, 0.95)) };

        // On the easiest gate: no black ones
        static readonly Move[] easy = { moves[0], moves[1] };

        internal override Body Body { get; } = new BladeBody();
        internal override Voice Voice { get; } = new BladeVoice();

        internal override Move Next(GateTuning gate, Chance chance) => chance.Pick(gate.Level < 1.5 ? easy : moves);
    }
}
