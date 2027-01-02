using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>An old wood by night, and the wolves in it.</summary>
    public sealed class Forest : Realm
    {
        static readonly Kit kit = new Kit(
            pieces: ForestPieces.All,
            garrisons: ForestGarrisons.All,
            king: (x, z, tough, hardy) => new AlphaWolf(x, z, tough, hardy),
            nastiest: 6
        );

        static readonly Soundscape sound = new Soundscape(
            step: Cues.Step,
            around: "loop_forest",
            run: Songs.Run,
            king: Songs.King,
            last: Songs.Last
        );

        static readonly Creature[] cast =
        {
            WolfBody.Creature,
            Creatures.Grunt,
            Creatures.Shieldman,
            Creatures.Climber,
            Creatures.Blade,
            Creatures.Twin,
            Creatures.Brute,
            AlphaBody.Creature,
        };

        public override bool LiesBehind(int tier) => false; // still rough: only the dev menu leads here

        public override Kit Kit => kit;

        public override bool Walled => true;

        internal override Scenery Dress(Course course) => new ForestScenery(course);

        public override IReadOnlyList<Part> MadeOf => ForestParts.All;

        public override IReadOnlyList<Creature> Cast => cast;

        public override Lighting Light(int tier) => ForestLights.Behind(tier);

        public override Soundscape Sound => sound;
    }
}
