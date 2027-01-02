#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    /// <summary>The stone hall with nothing but its traps in it, to try them out one after another.</summary>
    sealed class TrapHall : StoneHall
    {
        readonly Kit kit;

        public TrapHall()
        {
            var whole = base.Kit;
            kit = new Kit(TrapPieces.All, whole.Garrisons, whole.King, whole.Nastiest, TrapPieces.All, firstKing: whole.FirstKing);
        }

        public override Kit Kit => kit;
    }
}
#endif
