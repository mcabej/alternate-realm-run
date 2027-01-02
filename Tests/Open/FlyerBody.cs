using RealmRun;

/// <summary>The body of one you stop to fight.</summary>
sealed class FlyerBody : Body
{
    static readonly Swing swing = new Swing(Flyers.Flap, 1, 0, 0.3, 0.6, 0.8, new Vec(0, 0.5, 0.5));

    public FlyerBody(Role role)
        : base(role) { }

    public override double Tall => 1;
    public override double Middle => 0.5;
    public override Vec Shield => new Vec(0, 0.5, 0.5);
    public override Downfall Downfall { get; } =
        new Downfall
        {
            Clip = Flyers.Die,
            Drift = 4,
            Stays = 0.3,
            Fades = 0.6,
        };

    public override Swing SwingOf(BlowKind blow, int nth, bool far) => swing;

    public override void Pose(Figure f, Foe foe, Fighter stance, double time) => f.Loop(Flyers.Flap, time, 0.2);
}
