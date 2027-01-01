using static RealmRun.Swings;

namespace RealmRun
{
    sealed class TwinBody : Humanoid
    {
        public override Role Role => Role.Twin;
        protected override Part Right => Part.TwinBlade;
        protected override Part Left => Part.TwinBlade;
        public override bool Pair => true;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Rising
            : blow == BlowKind.Cut
                ? nth % 3 == 0 ? PairRight
                    : nth % 3 == 1 ? PairLeft
                    : PairThrust
            : Cross;
    }
}
