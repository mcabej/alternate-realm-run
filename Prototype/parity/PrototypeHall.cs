using System.Linq;
using RealmRun;

/// <summary>The stone hall as the prototype had it: no duels, and a crowd that stands still. Everything else is compared with that.</summary>
sealed class PrototypeHall : StoneHall
{
    static readonly string[] pieces =
    {
        "pack",
        "shieldWall",
        "leap",
        "chasm",
        "fork",
        "deck",
        "hurdles",
        "lancers",
        "ledge",
        "saws",
        "islands",
        "crowd",
        "corridor",
        "highRoad",
        "gauntlet",
        "bigChasm",
        "sawDeck",
        "zigzag",
        "twinSaws",
        "rhythm",
        "volley",
        "stepping",
        "grinder",
        "longDrop",
        "storm",
    };

    static readonly Kit kit = new Kit(
        pieces: pieces.Select(name => StoneHall.Kit.Pieces.Single(p => p.Name == name)).ToArray(),
        garrisons: StoneHall.Kit.Garrisons,
        king: StoneHall.Kit.King,
        nastiest: 3,
        opening: StoneHall.Kit.Opening
    );

    protected override Course Build(Visit visit, Chance chance)
    {
        var course = new CourseBuilder(kit, visit, chance).Build();
        course.Asleep = true;
        foreach (var mob in course.Items.OfType<Mob>())
            mob.Mood = Mood.None;
        return course;
    }
}
