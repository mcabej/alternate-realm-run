namespace RealmRun
{
    /// <summary>How thick a part of a body is next to how it was made: across, from front to back, and lengthwise.</summary>
    public readonly struct Girths
    {
        public readonly double Across,
            Deep,
            Along;

        public Girths(double across, double deep, double along = 1)
        {
            Across = across;
            Deep = deep;
            Along = along;
        }

        public Girths(double all)
            : this(all, all, all) { }
    }
}
