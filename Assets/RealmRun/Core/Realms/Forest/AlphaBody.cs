using static RealmRun.AlphaClips;

namespace RealmRun
{
    /// <summary>What the alpha looks like, what he bites and claws with, and which of his clips he does the rest with.</summary>
    sealed class AlphaBody : FourLegged
    {
        static readonly Vec jaws = new Vec(0, 1.3, 0.95);

        static readonly Swing bites = new Swing(Bite, 1, 0, 0.125, 0.36, 0.44, jaws),
            bitesBack = new Swing(BiteMirrored, -1, 0, 0.125, 0.36, 0.44, jaws),
            rushes = new Swing(Sneak, 1, 0, 0.25, 0.58, 0.67, new Vec(0, 0.25, 0.8)) { Reach = 1 },
            rears = new Swing(Jump, 1, 0.2, 0.47, 0.40, 0.33, new Vec(0, 0.85, 0.5)), // up on his hind legs, and back down with his claws
            pounces = new Swing(Jump, 1, 0, 0.33, 1.33, 1.42, new Vec(0, 0.15, 0.7)) { Springs = true, Reach = 0.7 },
            howls = new Swing(Howl, 1, 0.1, 0.354, 0.708, 0.95, new Vec(0, 0.7, 0.6));

        static readonly BeastRole role = new BeastRole(
            "Alpha",
            many: 1,
            Skeleton.Fox,
            Finish.Alive(new Tint(0.50f, 0.68f, 0.80f), 1.9f),
            eyes: new Tint(1, 0.62f, 0.14f),
            eye: new Vec(0.126, 1.394, 0.82),
            tumble: new Tumble(Death, from: 0.1, pace: 1)
        );

        public static readonly Creature Creature = new Creature(role, cues: AlphaCues.All);

        public AlphaBody()
            : base(role) { }

        public override double Tall => 1.85;
        public override double Middle => 0.85;
        public override Vec Shield => new Vec(0, 1, 1);

        public override double Locks(double size) => 0.9 * size;

        public override Downfall Downfall { get; } =
            new Downfall
            {
                Clip = Death,
                Pace = 0.8,
                Ease = 0.15,
                Drift = 1,
                Lands = 1.05,
                Stays = 1.9,
                Fades = 1.3,
                Heavy = true,
            };

        protected override Clip Waits => Howl;
        protected override Clip Stalks => IdleAlert;
        protected override Gait Walks { get; } = new Gait(Walk, stride: 1.25);
        protected override Gait Trots { get; } = new Gait(Trot, stride: 1.05);
        protected override Clip Hangs => Fall;
        protected override double Tips => 1;
        protected override Stretch Blocks { get; } = new Stretch(Bite, 0.2, 0.3, 0.5); // your blade between his teeth
        protected override Stretch Flinches { get; } = new Stretch(Bite, 0.04, Bite.Length, 0.5);
        protected override Stretch Recoils { get; } = new Stretch(Bite, 0.36, 0.1, 2.2); // his bite, knocked back up
        protected override Stretch Tumbles { get; } = new Stretch(Death, 0.17, Death.Length, 0.6);
        protected override Sway Reels { get; } = new Sway(Howl, 0.33, 0.05, 3); // he sits, and his head hangs
        protected override Sway Stumbles { get; } = new Sway(Jump, 0.24, 0.03, 4); // down on his elbows

        public override Swing SwingOf(BlowKind blow, int nth, bool far) =>
            blow == BlowKind.Slam ? pounces
            : far ? howls
            : blow == BlowKind.Low ? rushes
            : blow == BlowKind.High ? rears
            : nth % 2 == 1 ? bitesBack
            : bites;
    }
}
