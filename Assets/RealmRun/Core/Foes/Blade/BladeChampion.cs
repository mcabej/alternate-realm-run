using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>The first who stands up to you on the easiest gate. Besides cuts he only swings at your head, and he starts with that.</summary>
    public sealed class BladeChampion : Champion
    {
        static readonly Move[] first =
        {
            new Move((High, 1.05), (Cut, 0.85)),
            new Move((Cut, 0.95), (Cut, 0.6)),
            new Move((Cut, 0.95), (High, 0.9)),
        };

        static readonly BossStage[] later =
        {
            new BossStage(
                "Now he means it",
                new Move((Cut, 0.85), (Cut, 0.5), (High, 0.85)),
                new Move((High, 0.9), (Cut, 0.75)),
                new Move((Cut, 0.85), (Cut, 0.5))
            ),
        };

        public BladeChampion(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.2, hp: 6 * hardy, guard: 12 * tough, first, later) { }

        public override string Name => "Swordsman";

        internal override Body Body { get; } = new BladeBody();
        internal override Voice Voice { get; } = new BladeVoice();
    }
}
