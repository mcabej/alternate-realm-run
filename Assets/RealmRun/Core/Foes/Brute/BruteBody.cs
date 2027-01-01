using static RealmRun.Swings;

namespace RealmRun
{
    sealed class BruteBody : Humanoid
    {
        public override Role Role => Role.Brute;
        protected override Part Right => Part.Greatsword;
        protected override bool TwoHanded => true;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Kiriage
            : blow == BlowKind.Slam ? Slam
            : nth % 2 == 1 ? KesaRight
            : KesaLeft;
    }
}
