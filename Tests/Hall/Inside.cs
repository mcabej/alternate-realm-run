using System.Collections.Generic;
using RealmRun;

/// <summary>A realm with a course of its own choosing, and the rest as it is.</summary>
abstract class Inside : Realm
{
    readonly Realm realm;

    protected Inside(Realm realm) => this.realm = realm;

    public override bool LiesBehind(int tier) => realm.LiesBehind(tier);

    public override Kit Kit => realm.Kit;

    public override bool Walled => realm.Walled;

    internal override Scenery Dress(Course course) => realm.Dress(course);

    public override IReadOnlyList<Part> MadeOf => realm.MadeOf;

    public override IReadOnlyList<Creature> Cast => realm.Cast;

    public override Lighting Light(int tier) => realm.Light(tier);

    public override Soundscape Sound => realm.Sound;

    protected abstract override Course Build(Visit visit, Chance chance);
}
