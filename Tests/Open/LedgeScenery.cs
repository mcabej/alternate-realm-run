using RealmRun;

sealed class LedgeScenery : Scenery
{
    static readonly ItemLooks things = new ItemLooks(
        new BarrierLook(StoneParts.Barrier),
        new BeamLook(StoneParts.Beam, StoneParts.Post),
        new StoneSawLook(),
        new StoneSlabLook()
    );

    readonly Paving paving;

    public LedgeScenery(Course course)
        : base(course) => paving = new Paving(course, StoneParts.Ground, StoneParts.Void, StoneParts.Dressed, StoneParts.Lip);

    internal override ItemLooks Things => things;

    public override void Draw(Pen pen, double a, double b, double time)
    {
        paving.Floor(pen, a, b);
        paving.Steps(pen, a, b);
        paving.Rims(pen, a, b);
    }
}
