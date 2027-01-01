using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>A hall of stone with a wall on either side.</summary>
    public class StoneHall : Realm
    {
        static readonly Kit kit = new Kit(
            pieces: GentlePieces.All.Concat(MiddlingPieces.All).Concat(HardPieces.All).ToArray(),
            garrisons: StoneGarrisons.All,
            king: (x, z, tough, hardy) => new King(x, z, tough, hardy),
            nastiest: 6,
            opening: new[] { "pack", "hurdles", "leap" }.Select(name => GentlePieces.All.First(p => p.Name == name)).ToArray(),
            duels: DuelPieces.All
        );

        public override Kit Kit => kit;

        internal override Scenery Dress(Course course) => new StoneScenery(course);

        public override IReadOnlyList<Part> MadeOf => StoneParts.All;

        public override Lighting Light(int tier) => StoneLights.ByTier[tier];
    }
}
