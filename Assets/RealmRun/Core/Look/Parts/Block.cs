namespace RealmRun
{
    /// <summary>A plain block, cut to size. Its picture follows the ground, so it never stretches.</summary>
    public sealed class Block : Part
    {
        public readonly string Picture;
        public readonly float Across;

        /// <param name="tile">A picture from Resources/Textures/Tiles.</param>
        /// <param name="across">How many metres the picture covers before it repeats.</param>
        public Block(string name, string tile, float across)
            : base(name)
        {
            Picture = "Tiles/" + tile;
            Across = across;
        }
    }
}
