using static RealmRun.Swings;

namespace RealmRun
{
    sealed class KingBody : Humanoid
    {
        public static readonly Role King = Role.Enemy("King", 1, eyes: new Tint(1, 0.30f, 0.16f));

        public override Role Role => King;
        protected override HeldModel Right => Parts.KingSword;
        protected override bool TwoHanded => true;
        protected override bool Watchful => true;
        public override Downfall Downfall { get; } =
            new Downfall
            {
                Clip = Clips.Crumple,
                Ease = 0.25,
                Drift = 1,
                Lands = 1.5,
                Stays = 1.9,
                Fades = 1.3,
                Heavy = true,
            };

        protected override void Broken(Figure f, double since) => f.Loop(Clips.Kneel, since, 0.3);

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Kiriage
            : blow == BlowKind.High ? Spin
            : blow == BlowKind.Slam
                ? leaps ? Pounce
                    : Slam
            : nth % 2 == 1 ? KesaRight
            : KesaLeft;
    }
}
