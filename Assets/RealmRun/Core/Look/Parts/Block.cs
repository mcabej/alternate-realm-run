namespace RealmRun
{
    /// <summary>A plain block, cut to size. Its picture follows the ground, so it never stretches.</summary>
    public sealed class Block : Part
    {
        public readonly string Picture;
        public readonly float Across;

        /// <param name="picture">One from Resources/Textures that repeats.</param>
        /// <param name="across">How many metres the picture covers before it repeats.</param>
        public Block(string name, string picture, float across)
            : base(name)
        {
            Picture = picture;
            Across = across;
        }
    }
}
