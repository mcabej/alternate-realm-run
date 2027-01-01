namespace RealmRun
{
    /// <summary>A hole in the floor.</summary>
    public struct Pit
    {
        public double D,
            From,
            To,
            Len;
    }

    /// <summary>A raised floor, with a ramp up to it unless Ramp is 0.</summary>
    public struct Deck
    {
        public double D,
            From,
            To,
            Len,
            Height,
            Ramp;
    }
}
