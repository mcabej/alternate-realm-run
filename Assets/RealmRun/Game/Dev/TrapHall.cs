#if UNITY_EDITOR || REALMRUN_STAGING
using System.Linq;

namespace RealmRun
{
    /// <summary>The stone hall with nothing but its traps in it, to try them out one after another.</summary>
    sealed class TrapHall : StoneHall
    {
        readonly Kit kit;

        public TrapHall()
        {
            var whole = base.Kit;
            kit = new Kit(
                DungeonPieces.All.Concat(TrapPieces.All).ToArray(),
                whole.Garrisons,
                whole.King,
                whole.Nastiest,
                DungeonPieces.All, // the newest come first
                firstKing: whole.FirstKing
            );
        }

        public override Kit Kit => kit;
    }
}
#endif
