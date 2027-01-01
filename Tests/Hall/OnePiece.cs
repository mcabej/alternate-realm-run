using System.Linq;
using RealmRun;

/// <summary>A realm of one piece and nothing else.</summary>
sealed class OnePiece : Realm
{
    public const double Start = 40;
    readonly Piece piece;
    readonly bool mirrored;

    public OnePiece(Piece piece, bool mirrored)
    {
        this.piece = piece;
        this.mirrored = mirrored;
    }

    public override Course Lay(Visit visit, Chance chance)
    {
        bool duel = StoneHall.Kit.Duels.Contains(piece);
        double size = duel ? CourseBuilder.DuelSize(visit.Gate) : 1;
        var course = new Course { End = Start + piece.Length * size };
        var tempers = new Tempers(chance.Copy());
        piece.Make(new Layer(course, chance, mirrored, Start, size));
        foreach (var mob in course.Items.OfType<Mob>())
            tempers.Give(mob, visit.Gate.Level + 1, duel);
        course.Sort();
        return course;
    }
}
