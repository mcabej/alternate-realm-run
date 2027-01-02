namespace RealmRun
{
    /// <summary>A part of somebody that has a colour of its own.</summary>
    public sealed class Dye
    {
        /// <summary>The save keeps this, so never change it.</summary>
        public readonly string Id;
        public readonly string Name;

        /// <summary>What you can pick from, as 0xRRGGBB.</summary>
        public readonly int[] Colours;

        internal Dye(string id, string name, int[] colours)
        {
            Id = id;
            Name = name;
            Colours = colours;
        }

        public override string ToString() => Id;
    }
}
