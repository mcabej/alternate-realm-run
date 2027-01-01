using System.Linq;

namespace RealmRun
{
    /// <summary>A hall of stone with a wall on either side.</summary>
    public sealed class StoneHall : Realm
    {
        public static readonly Kit Kit = new Kit
        {
            Pieces = GentlePieces.All.Concat(MiddlingPieces.All).Concat(HardPieces.All).ToArray(),
            Opening = new[] { "pack", "hurdles", "leap" }.Select(name => GentlePieces.All.First(p => p.Name == name)).ToArray(),
            Duels = DuelPieces.All,
            Garrisons = StoneGarrisons.All,
            King = FoeKind.King,
            Nastiest = 6,
        };

        public override Course Lay(Visit visit, Chance chance) => new CourseBuilder(Kit, visit, chance).Build();
    }
}
