namespace RealmRun
{
    /// <summary>A recorded movement.</summary>
    public sealed class Clip
    {
        /// <summary>What it is called in the file it comes from.</summary>
        public readonly string Take;

        /// <summary>In seconds.</summary>
        public readonly double Length;

        public Clip(string take, double length)
        {
            Take = take;
            Length = length;
        }

        public override string ToString() => Take;
    }
}
