using System.Linq;
using RealmRun;

/// <summary>The stone hall as the prototype had it: no duels, and a crowd that stands still. Everything else is compared with that.</summary>
sealed class PrototypeHall : Realm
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

    static readonly Kit kit = new Kit
    {
        Pieces = pieces.Select(name => StoneHall.Kit.Pieces.Single(p => p.Name == name)).ToArray(),
        Opening = StoneHall.Kit.Opening,
        Garrisons = StoneHall.Kit.Garrisons,
        King = StoneHall.Kit.King,
        Nastiest = 3,
        Asleep = true,
    };

    public override Course Lay(Visit visit, Chance chance) => new CourseBuilder(kit, visit, chance).Build();
}
