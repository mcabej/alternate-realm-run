using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>An old wood by night, and the wolves in it.</summary>
    public sealed class Forest : Realm
    {
        static readonly Kit kit = new Kit(
            pieces: ForestPieces.All,
            garrisons: ForestGarrisons.All,
            king: (x, z, tough, hardy) => new King(x, z, tough, hardy),
            nastiest: 6
        );

        static readonly Soundscape sound = new Soundscape(
            step: Cues.Step,
            around: "loop_forest",
            own: WolfCues.All.Concat(BruteCues.All).Concat(TwinCues.All).Concat(KingCues.All).ToArray(),
            run: Songs.Run,
            king: Songs.King,
            last: Songs.Last
        );

        static readonly Role[] cast =
        {
            WolfBody.Wolf,
            Roles.Grunt,
            Roles.Shieldman,
            Roles.Climber,
            Roles.Blade,
            Roles.Twin,
            BruteBody.Brute,
            KingBody.King,
        };

        public override bool LiesBehind(int tier) => false; // still rough: only the dev menu leads here

        public override Kit Kit => kit;

        internal override Scenery Dress(Course course) => new ForestScenery(course);

        public override IReadOnlyList<Part> MadeOf => ForestParts.All;

        public override IReadOnlyList<Role> Cast => cast;

        public override Lighting Light(int tier) => ForestLights.Behind(tier);

        public override Soundscape Sound => sound;
    }
}
