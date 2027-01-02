namespace RealmRun
{
    /// <summary>How fast somebody is thrown, in metres a second: across the hall, off the floor and down the hall.</summary>
    readonly struct Throw
    {
        public readonly double Across,
            Up,
            Along;

        public Throw(double across, double up, double along)
        {
            Across = across;
            Up = up;
            Along = along;
        }
    }
}
