using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>A hall of stone with a wall on either side.</summary>
    public class StoneHall : Realm
    {
        static readonly Kit kit = new Kit(
            pieces: GentlePieces
                .All.Concat(MiddlingPieces.All)
                .Concat(HardPieces.All)
                .Concat(TrapPieces.All)
                .Concat(DungeonPieces.All)
                .ToArray(),
            garrisons: StoneGarrisons.All,
            king: (x, z, tough, hardy) => new King(x, z, tough, hardy),
            nastiest: 6,
            opening: new[] { "pack", "hurdles", "leap" }.Select(name => GentlePieces.All.First(p => p.Name == name)).ToArray(),
            duels: DuelPieces.All,
            firstKing: (x, z, tough, hardy) => Trials.TheKing.On ? new FirstKing(x, z, tough, hardy) : (Foe)new King(x, z, tough, hardy),
            rhythm: StoneRhythm.Road
        );

        // Without the trial
        static readonly Kit sparse = kit.HeldBy(StoneGarrisons.Sparse);

        static readonly Soundscape sound = new Soundscape(
            step: Cues.Step,
            around: "loop_hall",
            run: Songs.Run,
            king: Songs.King,
            last: Songs.Last,
            own: TrapCues.All
        );

        static readonly Creature[] cast =
        {
            Creatures.Grunt,
            Creatures.Shieldman,
            Creatures.Lancer,
            Creatures.Climber,
            Creatures.Blade,
            Creatures.Twin,
            Creatures.Brute,
            Creatures.King,
        };

        public override bool LiesBehind(int tier) => true;

        public override Kit Kit => Trials.Crowded.On ? kit : sparse;

        public override bool Walled => true;

        internal override Scenery Dress(Course course) => new StoneScenery(course);

        public override IReadOnlyList<Part> MadeOf { get; } = StoneParts.All.Concat(TrapParts.All).ToArray();

        public override IReadOnlyList<Creature> Cast => cast;

        public override Lighting Light(int tier) => StoneLights.ByTier[tier];

        public override Soundscape Sound => sound;
    }
}
