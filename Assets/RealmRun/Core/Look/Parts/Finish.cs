namespace RealmRun
{
    /// <summary>What the alpha of a picture says, in the order of _Alpha in Figure.shader.</summary>
    public enum Alpha
    {
        Cuts,
        Glows,
        Nothing,
    }

    /// <summary>How a surface takes the light.</summary>
    public sealed class Finish
    {
        static readonly Tint dusk = new Tint(0.60f, 0.64f, 0.84f);

        public static readonly Finish Stone = new Finish
            {
                Rim = 0.35f,
                Shade = dusk,
                Fire = 1,
            },
            Brick = new Finish
            {
                Alpha = Alpha.Nothing,
                Rim = 0,
                Shade = dusk,
                Fire = 1,
            },
            Trim = new Finish
            {
                Alpha = Alpha.Nothing,
                Rim = 0.2f,
                Shade = dusk,
                Fire = 1,
            },
            Steel = new Finish { Edge = new Tint(0.55f, 0.66f, 0.80f), Lift = 2 },
            Charged = new Finish { Shade = new Tint(0.8f, 1.7f, 2.3f) };

        /// <summary>What is in your way.</summary>
        public static readonly Finish Threat = new Finish
        {
            Rim = 0.35f,
            Shade = dusk,
            Fire = 1,
            Edge = new Tint(0.75f, 0.20f, 0.14f, 0.6f),
            Lift = 2.2f,
            Beacon = 0.9f,
        };

        /// <summary>The same, with a picture that has no alpha to cut by.</summary>
        public static readonly Finish Blunt = new Finish
        {
            Alpha = Alpha.Nothing,
            Rim = Threat.Rim,
            Shade = dusk,
            Fire = 1,
            Edge = Threat.Edge,
            Lift = Threat.Lift,
            Beacon = Threat.Beacon,
        };

        /// <summary>Where the floor stops.</summary>
        public static readonly Finish Brink = new Finish
        {
            Alpha = Alpha.Nothing,
            Rim = 0.2f,
            Shade = dusk,
            Fire = 1,
            Edge = new Tint(0.16f, 0.26f, 0.38f, 0),
            Lift = 2,
        };

        /// <summary>The top of a plain block.</summary>
        public static readonly Finish Flat = new Finish
        {
            Alpha = Alpha.Cuts,
            Rim = 0,
            Shade = dusk,
            Fire = 1,
        };

        /// <summary>It glows by itself.</summary>
        public static readonly Finish Spark = new Finish { Rim = 0 };

        /// <summary>By night the hero is edged in ice, and everybody else in bone.</summary>
        public static readonly Finish Ice = Alive(new Tint(0.30f, 0.78f, 1.05f), 1.3f),
            Bone = Alive(new Tint(1.45f, 1.15f, 0.95f), 2.4f);

        /// <summary>Fur has a pale colour of its own, so it needs less light to stand out, and the moon only frosts it.</summary>
        public static readonly Finish Fur = Alive(new Tint(0.50f, 0.68f, 0.80f), 1.9f);

        static Finish Alive(Tint edge, float lift) =>
            new Finish
            {
                Alpha = Alpha.Cuts,
                Shade = new Tint(0.96f, 0.98f, 1.08f),
                Fire = 0.45f,
                Edge = edge,
                Lift = lift,
            };

        public Alpha Alpha = Alpha.Glows;

        /// <summary>Multiplies its own colours.</summary>
        public Tint Shade = new Tint(1, 1, 1);

        /// <summary>Rim: how much its outline shines. Fire: how much the torches light it.</summary>
        public float Rim = 1,
            Fire = 0.5f;

        /// <summary>By night: the light along its edges, and in the alpha how much the mist spares it.</summary>
        public Tint Edge;

        /// <summary>By night. Lift: how much brighter than the place round it. Beacon: how much it smoulders where the dark would hide it.</summary>
        public float Lift = 1,
            Beacon;
    }
}
