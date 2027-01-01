using RealmRun;

/// <summary>The same realm and the same courses, with a wall on either side.</summary>
sealed class WalledIn : Inside
{
    readonly Realm open;

    public WalledIn(Realm open)
        : base(open) => this.open = open;

    public override bool Walled => true;

    protected override Course Build(Visit visit, Chance chance) => open.Lay(visit, chance);
}
