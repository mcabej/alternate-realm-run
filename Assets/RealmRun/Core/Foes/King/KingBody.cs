using static RealmRun.Swings;

namespace RealmRun
{
    sealed class KingBody : Humanoid
    {
        public static readonly PersonRole King = new PersonRole("King", 1, Finish.Bone, new Tint(1, 0.30f, 0.16f));

        public KingBody()
            : base(King) { }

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

        // You only ever get him on his knees, and from there he goes straight over on his back
        public override Downfall Flung { get; } =
            new Downfall
            {
                Clip = Clips.Fall,
                From = 0.12,
                Ease = 0.14,
                Drift = 7,
                Up = 2.4,
                Aside = 2,
                Lands = 0.3,
                Stays = 1.9,
                Fades = 1.3,
                Heavy = true,
            };

        protected override void Broken(Person f, double since) => f.Loop(Clips.Kneel, since, 0.3);

        public override Swing SwingOf(BlowKind blow, int nth, bool far) =>
            blow == BlowKind.Low ? Kiriage
            : blow == BlowKind.High ? Spin
            : blow == BlowKind.Slam
                ? far ? Pounce
                    : Slam
            : nth % 2 == 1 ? KesaRight
            : KesaLeft;
    }
}
