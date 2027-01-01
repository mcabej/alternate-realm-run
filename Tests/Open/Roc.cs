using RealmRun;

/// <summary>A flying king. He presses you, and now and then he goes far away and comes down on you.</summary>
sealed class Roc : Relentless
{
    static readonly Move[] moves =
    {
        new Move((BlowKind.Cut, 0.9), (BlowKind.Cut, 0.6)),
        new Move((BlowKind.Low, 1.3), (BlowKind.Slam, 1.1)) { Far = true },
    };
    int step;

    public Roc(double x, double z, double tough, double hardy = 1)
        : base(x, z, size: 1.5, hp: 8 * hardy, guard: 12 * tough, flies: 1) { }

    public override string Name => "Roc";

    internal override Body Body { get; } = new FlyerBody(Flyers.Roc);
    internal override Voice Voice { get; } = new GoonVoice();

    internal override Move Next(GateTuning gate, Chance chance) => moves[step++ % moves.Length];

    internal override void Step(Fight fight, Runner you, double dt)
    {
        if (fight.IsAway(this))
            Footwork.LeapIn(this, fight, you, dt);
        else
            base.Step(fight, you, dt);
    }
}
