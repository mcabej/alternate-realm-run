namespace RealmRun
{
    /// <summary>Somebody as he is to be seen. His model and his picture carry his name.</summary>
    public sealed class Role
    {
        static readonly Finish bone = Dress(new Tint(1.45f, 1.15f, 0.95f), 2.4f);

        public readonly string Name;

        /// <summary>How many of him are often in sight at once. They are made before the run, so that nothing stutters.</summary>
        public readonly int Many;
        public readonly Finish Finish;

        /// <summary>The colour his eyes burn in by night, if they do.</summary>
        public readonly Tint? Eyes;

        Role(string name, int many, Finish finish, Tint? eyes)
        {
            Name = name;
            Many = many;
            Finish = finish;
            Eyes = eyes;
        }

        public static Role Hero(string name) => new Role(name, 1, Dress(new Tint(0.30f, 0.78f, 1.05f), 1.3f), null);

        public static Role Enemy(string name, int many) => Enemy(name, many, new Tint(0.66f, 0.55f, 1));

        public static Role Enemy(string name, int many, Tint eyes) => new Role(name, many, bone, eyes);

        // By night he is edged in ice and everybody else in bone
        static Finish Dress(Tint edge, float lift) =>
            new Finish
            {
                Alpha = Alpha.Cuts,
                Shade = new Tint(0.96f, 0.98f, 1.08f),
                Fire = 0.45f,
                Edge = edge,
                Lift = lift,
            };

        public override string ToString() => Name;
    }
}
