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

    static readonly Kit whole = new StoneHall().Kit,
        kit = new Kit(
            pieces: pieces.Select(name => whole.Pieces.Single(p => p.Name == name)).ToArray(),
            garrisons: StoneGarrisons.Sparse,
            king: whole.King,
            nastiest: 3,
            opening: whole.Opening
        );

    public override Kit Kit => kit;

    protected override Course Build(Visit visit, Chance chance)
    {
        var course = base.Build(visit, chance);
        course.Asleep = true;
        foreach (var mob in course.Items.OfType<Mob>())
            mob.Mood = Mood.None;
        return course;
    }
}
