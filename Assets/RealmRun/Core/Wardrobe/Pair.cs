namespace RealmRun
{
    /// <summary>Two parts that share a colour until somebody wants one for each, such as his eyes.</summary>
    public sealed class Pair
    {
        public readonly Dye One,
            Other;

        internal Pair(Dye one, Dye other)
        {
            One = one;
            Other = other;
        }

        public bool Has(Dye dye) => dye == One || dye == Other;
    }
}
