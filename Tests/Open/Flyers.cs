using RealmRun;

/// <summary>What the flyers look like: nothing in particular, since nobody ever sees them.</summary>
static class Flyers
{
    public static readonly Clip Flap = new Clip("flap", 1, "none"),
        Die = new Clip("die", 1, "none");

    static BeastRole Role(string name) =>
        new BeastRole(name, 1, Skeleton.Fox, Finish.Alive(new Tint(1, 1, 1), 1), null, default, new Tumble(Die, from: 0, pace: 1));

    public static readonly BeastRole Gull = Role("Gull"),
        Jay = Role("Jay"),
        Harpy = Role("Harpy"),
        Roc = Role("Roc");

    public static readonly Creature[] All =
    {
        new Creature(Gull, new GullLook()),
        new Creature(Jay, new JayLook()),
        new Creature(Harpy),
        new Creature(Roc),
    };
}
