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

        /// <summary>Metres from the top to the bottom of the picture of his face.</summary>
        public readonly double Face;

        protected Role(string name, int many, Finish finish, Tint? eyes, double face)
        {
            Name = name;
            Many = many;
            Finish = finish;
            Eyes = eyes;
            Face = face;
        }

        /// <summary>What the bone of his head is called in his model.</summary>
        public abstract string Head { get; }

        /// <summary>The middle of that picture, from where the bone of his head is.</summary>
        public abstract Vec FaceAt(Vec head);

        /// <summary>How he goes down when he is cut on the run.</summary>
        internal abstract Tumble Tumble { get; }

        public override string ToString() => Name;
    }
}
