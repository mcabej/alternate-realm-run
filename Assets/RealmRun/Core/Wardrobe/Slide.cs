namespace RealmRun
{
    /// <summary>Something about somebody that goes from one end to the other, such as how tall he is. 0 is the middle, and it goes from -100 to 100.</summary>
    public sealed class Slide
    {
        public const int Most = 100;

        /// <summary>The save keeps this, so never change it.</summary>
        public readonly string Id;

        /// <summary>What it is called, and what stands at either end of it.</summary>
        public readonly string Name,
            Low,
            High;

        internal Slide(string id, string name, string low, string high)
        {
            Id = id;
            Name = name;
            Low = low;
            High = high;
        }

        public override string ToString() => Id;
    }
}
