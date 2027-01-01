using RealmRun;

/// <summary>A flying one to stop for. She takes turns with the others.</summary>
sealed class Harpy : Foe
{
    static readonly Move[] moves = { new Move((BlowKind.Cut, 1.1)), new Move((BlowKind.High, 1), (BlowKind.Cut, 0.8)) };

    public Harpy(double x, double z, double tough, double hardy = 1)
        : base(x, z, size: 1, hp: 3 * hardy, guard: 4 * tough, temper: 4, flies: 1.2) { }

    internal override Body Body { get; } = new FlyerBody(Flyers.Harpy);
    internal override Voice Voice { get; } = new GoonVoice();

    internal override Move Next(GateTuning gate, Chance chance) => chance.Pick(moves);
}
