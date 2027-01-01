namespace RealmRun
{
    /// <summary>Somebody as he is to be seen. His model and his picture carry his name.</summary>
    public abstract class Role
    {
        public readonly string Name;

        /// <summary>How many of him are often in sight at once. They are made before the run, so that nothing stutters.</summary>
        public readonly int Many;
        public readonly Finish Finish;

        /// <summary>The colour his eyes burn in by night, if they do.</summary>
        public readonly Tint? Eyes;

        protected Role(string name, int many, Finish finish, Tint? eyes)
        {
            Name = name;
            Many = many;
            Finish = finish;
            Eyes = eyes;
        }

        /// <summary>How he goes down when he is cut on the run.</summary>
        internal abstract Tumble Tumble { get; }

        public override string ToString() => Name;
    }
}
