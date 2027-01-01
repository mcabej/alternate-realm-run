using System;
using RealmRun;

/// <summary>A flying king. He presses you, and now and then he goes far away and comes down on you.</summary>
sealed class Roc : Boss
{
    static readonly Move[] moves =
    {
        new Move((BlowKind.Cut, 0.9), (BlowKind.Cut, 0.6)),
        new Move((BlowKind.Low, 1.3), (BlowKind.Slam, 1.1)) { Far = true },
    };

    public Roc(double x, double z, double tough, double hardy = 1)
        : base(x, z, size: 1.5, hp: 8 * hardy, guard: 12 * tough, moves, Array.Empty<BossStage>(), flies: 1) { }

    public override string Name => "Roc";

    internal override Body Body { get; } = new FlyerBody(Flyers.Roc);
    internal override Voice Voice { get; } = new GoonVoice();
}
