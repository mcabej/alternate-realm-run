using static RealmRun.Swings;

namespace RealmRun
{
    sealed class TwinBody : Humanoid
    {
        public TwinBody()
            : base(Roles.Twin) { }

        protected override HeldModel Right => Parts.TwinBlade;
        protected override HeldModel Left => Parts.TwinBlade;
        protected override bool Pair => true;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Rising
            : blow == BlowKind.Cut
                ? nth % 3 == 0 ? PairRight
                    : nth % 3 == 1 ? PairLeft
                    : PairThrust
            : Cross;
    }
}
