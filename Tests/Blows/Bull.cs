using RealmRun;

/// <summary>A king who charges and cuts, by turns.</summary>
sealed class Bull : Relentless
{
    static readonly BlowKind charge = new Charge();
    static readonly Move[] moves =
    {
        new Move((charge, 1.2), (BlowKind.Cut, 0.8)),
        new Move((BlowKind.Low, 1.2), (charge, 0.9), (charge, 0.9)),
        new Move((charge, 1.3)) { Far = true },
    };
    int step;

    public Bull()
        : base(0, 3.3, size: 1.2, hp: 12, guard: 14) { }

    public override string Name => "Bull";
    internal override Body Body { get; } = new BruteBody();
    internal override Voice Voice { get; } = new BruteVoice();

    internal override Move Next(GateTuning gate, Chance chance) => moves[step++ % moves.Length];

    internal override void Step(Fight fight, Runner you, double dt)
    {
        if (fight.IsAway(this))
            Footwork.LeapIn(this, fight, you, dt);
        else
            base.Step(fight, you, dt);
    }
}
