using RealmRun;

/// <summary>One of a flock. In front of you it goes far away and sends you waves, and from the side it joins in with a blow up close.</summary>
sealed class Skua : Foe
{
    static readonly Move waves = new Move((BlowKind.Cut, 1.3), (BlowKind.Cut, 0.9)) { Far = true };

    /// <summary>beside: what it does from the side.</summary>
    public Skua(double x, double z, BlowKind beside)
        : base(x, z, size: 1, hp: 1e6, guard: 1e6, temper: 1e6, flies: 1.2) => FromTheSide = new Move((beside, 1.3));

    internal override Body Body { get; } = new FlyerBody(Flyers.Harpy);
    internal override Voice Voice { get; } = new GoonVoice();
    internal override Move FromTheSide { get; }

    internal override Move Next(GateTuning gate, Chance chance) => waves;

    internal override void Step(Fight fight, Runner you, double dt)
    {
        if (fight.IsAway(this))
            Footwork.LeapIn(this, fight, you, dt);
        else
            base.Step(fight, you, dt);
    }
}
