using static RealmRun.Swings;

namespace RealmRun
{
    sealed class BruteBody : Humanoid
    {
        public static readonly PersonRole Brute = new PersonRole("Brute", 2);

        public BruteBody()
            : base(Brute) { }

        protected override HeldModel Right => Parts.Greatsword;
        protected override bool TwoHanded => true;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Kiriage
            : blow == BlowKind.Slam ? Slam
            : nth % 2 == 1 ? KesaRight
            : KesaLeft;
    }
}
