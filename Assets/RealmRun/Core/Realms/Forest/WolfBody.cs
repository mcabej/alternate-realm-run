namespace RealmRun
{
    /// <summary>What a wolf looks like, and its clips.</summary>
    static class WolfBody
    {
        const string file = "Models/Wolf";

        /// <summary>Ready to spring, and watching.</summary>
        public static readonly Clip Stalk = new Clip("idle-alert", 1.958, file),
            Run = new Clip("run", 0.542, file),
            Jump = new Clip("jump", 2.125, file),
            Die = new Clip("death", 1.417, file);

        /// <summary>Metres to one round of Run, the way its paws go over the ground.</summary>
        public const double Stride = 4.1;

        /// <summary>Seconds into Jump: its paws leave the ground, and its jaws come down on somebody.</summary>
        public const double Off = 0.37,
            Bite = 1.08;

        // Fur has a pale colour of its own, so it needs less light to stand out, and the moon only frosts it
        static readonly Finish fur = Finish.Alive(new Tint(0.50f, 0.68f, 0.80f), 1.9f);

        public static readonly BeastRole Wolf = new BeastRole(
            "Wolf",
            many: 4,
            Skeleton.Fox,
            fur,
            eyes: new Tint(1, 0.62f, 0.14f),
            eye: new Vec(0.115, 1.375, 1.235),
            tumble: new Tumble(Die, from: 0.25, pace: 1.6)
        );

        public static readonly Creature Creature = new Creature(Wolf, new WolfLook(), WolfCues.All);
    }
}
