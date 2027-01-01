using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A road with nothing beside it, and things that fly. Of the stone hall it takes every piece, those that need a wall as well.</summary>
sealed class Ledge : Realm
{
    static readonly FoeMaker harpy = (x, z, tough, hardy) => new Harpy(x, z, tough, hardy);

    public static readonly Piece[] Borrowed = GentlePieces.All.Concat(MiddlingPieces.All).Concat(HardPieces.All).ToArray();

    static readonly Kit kit = new Kit(
        pieces: LedgePieces.All.Concat(LedgePieces.All).Concat(Borrowed).ToArray(),
        garrisons: new[]
        {
            new Garrison(
                double.PositiveInfinity,
                new Post(new[] { harpy }, new[] { harpy, harpy, Guards.Goon }),
                new Post(new[] { Guards.Goon, harpy }, new[] { Guards.Goon, harpy, harpy })
            ),
        },
        king: (x, z, tough, hardy) => new Roc(x, z, tough, hardy),
        nastiest: 6,
        opening: GentlePieces.All.Where(p => p.Name == "chasm" || p.Name == "leap").ToArray(),
        duels: DuelPieces.All
    );

    static readonly Creature[] cast = Flyers.All.Concat(new[] { Creatures.Grunt, Creatures.Shieldman, Creatures.Lancer }).ToArray();

    readonly StoneHall hall = new StoneHall();

    public override bool LiesBehind(int tier) => false;

    public override Kit Kit => kit;

    public override bool Walled => false;

    internal override Scenery Dress(Course course) => new LedgeScenery(course);

    public override IReadOnlyList<Part> MadeOf => hall.MadeOf;

    public override IReadOnlyList<Creature> Cast => cast;

    public override Lighting Light(int tier) => hall.Light(tier);

    public override Soundscape Sound => hall.Sound;
}
