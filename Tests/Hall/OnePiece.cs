using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A realm with one of its pieces in it and nothing else.</summary>
sealed class OnePiece : Realm
{
    public const double Start = 40;
    readonly Realm realm;
    readonly Piece piece;
    readonly bool mirrored;

    public OnePiece(Realm realm, Piece piece, bool mirrored)
    {
        this.realm = realm;
        this.piece = piece;
        this.mirrored = mirrored;
    }

    public override Kit Kit => realm.Kit;

    internal override Scenery Dress(Course course) => realm.Dress(course);

    public override IReadOnlyList<Part> MadeOf => realm.MadeOf;

    public override Lighting Light(int tier) => realm.Light(tier);

    public override Soundscape Sound => realm.Sound;

    protected override Course Build(Visit visit, Chance chance)
    {
        bool duel = Kit.Duels.Contains(piece);
        double size = duel ? CourseBuilder.DuelSize(visit.Gate) : 1;
        var course = new Course { End = Start + piece.Length * size };
        var tempers = new Tempers(chance.Copy());
        piece.Make(new Layer(course, chance, mirrored, Start, size));
        foreach (var mob in course.Items.OfType<Mob>())
            tempers.Give(mob, visit.Gate.Level + 1, duel);
        return course;
    }
}
